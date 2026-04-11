using Sandbox;
using Sandbox.Audio;
using Sandbox.Driving;
using System.Collections.Generic;
using System.Linq;

namespace Sandbox.Driving;

/// <summary>
/// Global component (lives in system.scene) that manages up to <see cref="MaxSimultaneousStreams"/>
/// concurrent MusicPlayers for 3D vehicle radio audio.
/// Each frame the top-N loudest nearby VehicleRadios are picked and each gets its own MusicPlayer.
/// Hysteresis on eviction prevents the N-th / (N+1)-th slot from flickering.
/// </summary>
[Title( "Radio Audio System" )]
[Category( "Vehicle" )]
[Icon( "spatial_audio_on" )]
public sealed class RadioAudioSystem : Component
{
	/// <summary> Maximum number of simultaneous 3D streams. </summary>
	[Property, Range( 1, 10 )] public int MaxSimultaneousStreams { get; set; } = 5;

	/// <summary>
	/// A candidate outside the active set must be this many times louder than the quietest
	/// active stream before it can evict it. Prevents the N-th / (N+1)-th slot from flickering.
	/// 1.3 = must be 30% louder to displace an active stream.
	/// </summary>
	[Property, Range( 1f, 3f )] public float EvictionThreshold { get; set; } = 1.3f;

	private sealed class ActiveStream
	{
		public MusicPlayer Player;
		public string PlayingUrl;
		/// <summary> Whether the initial seek after PlayUrl was successfully applied. </summary>
		public bool SeekApplied;
		/// <summary> Game-time deadline for seek retries (give up after this). </summary>
		public float SeekRetryUntil;
	}

	private readonly Dictionary<VehicleRadio, ActiveStream> _active = new();
	private Mixer _radioMixer;

	private static void RadioLog( string msg )
	{
		if ( Sandbox.UI.VehicleMusicPanel.IsScDebug ) Log.Info( $"[SC RadioSys] {msg}" );
	}

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless ) return;

		_radioMixer ??= Mixer.FindMixerByName( "Radio" ) ?? Mixer.Default;

		TickStreams();
	}

	private void TickStreams()
	{
		if ( !Scene.Camera.IsValid() ) return;

		var camPos = Scene.Camera.WorldPosition;

		// 1. Build sorted candidate list (loudness descending), skip own car
		var candidates = new List<(VehicleRadio radio, float loudness)>();
		foreach ( var radio in Scene.GetAllComponents<VehicleRadio>() )
		{
			if ( !radio.IsValid() ) continue;
			if ( !radio.IsPlaying || string.IsNullOrEmpty( radio.StreamUrl ) ) continue;

			var dist = camPos.Distance( radio.WorldPosition );
			var normalized = dist / VehicleRadio.AudioMaxDistance;
			if ( normalized >= 1f ) continue;

			var falloff = VehicleRadio.AudioFalloff.Evaluate( normalized );
			var loudness = ( radio.Volume / 100f ) * falloff;
			candidates.Add( (radio, loudness) );
		}

		candidates.Sort( ( a, b ) => b.loudness.CompareTo( a.loudness ) );

		// 2. Evict entries that are no longer valid / stopped playing
		var toRemove = new List<VehicleRadio>();
		foreach ( var kv in _active )
		{
			var r = kv.Key;
			if ( !r.IsValid() || !r.IsPlaying || string.IsNullOrEmpty( r.StreamUrl ) )
				toRemove.Add( r );
		}
		foreach ( var r in toRemove )
			EvictRadio( r );

		// 3. Build current-loudness lookup (including active radios not in candidate list → loudness 0)
		var loudnessMap = new Dictionary<VehicleRadio, float>( candidates.Count );
		foreach ( var (radio, loudness) in candidates )
			loudnessMap[radio] = loudness;

		// 4. Try to add candidates that aren't active yet
		foreach ( var (radio, loudness) in candidates )
		{
			if ( _active.ContainsKey( radio ) ) continue;

			if ( _active.Count < MaxSimultaneousStreams )
			{
				// Free slot available
				RadioLog( $"Add {radio.GameObject.Name} ({loudness:F3})" );
				AddRadio( radio );
				continue;
			}

			// All slots full — evict the quietest active stream only if this candidate
			// is significantly louder (hysteresis: prevents slot N↔N+1 flicker).
			var quietest = FindQuietestActive( loudnessMap );
			if ( quietest == null ) break;

			var quietestLoudness = loudnessMap.TryGetValue( quietest, out var ql ) ? ql : 0f;
			if ( loudness > quietestLoudness * EvictionThreshold )
			{
				RadioLog( $"Evict {quietest.GameObject.Name} ({quietestLoudness:F3}) → {radio.GameObject.Name} ({loudness:F3})" );
				EvictRadio( quietest );
				AddRadio( radio );
				// One eviction per frame max to keep transitions smooth
				break;
			}

			// This candidate can't displace anyone, and since list is sorted descending,
			// no lower candidate will be louder either.
			break;
		}

		// 5. Update every active player each frame (position, volume, URL change)
		foreach ( var kv in _active )
			UpdatePlayer( kv.Key, kv.Value );
	}

	private VehicleRadio FindQuietestActive( Dictionary<VehicleRadio, float> loudnessMap )
	{
		VehicleRadio quietest = null;
		var quietestLoudness = float.MaxValue;

		foreach ( var kv in _active )
		{
			var l = loudnessMap.TryGetValue( kv.Key, out var v ) ? v : 0f;
			if ( l < quietestLoudness )
			{
				quietestLoudness = l;
				quietest = kv.Key;
			}
		}

		return quietest;
	}

	private void AddRadio( VehicleRadio radio )
	{
		var stream = new ActiveStream();
		_active[radio] = stream;
	}

	private void EvictRadio( VehicleRadio radio )
	{
		if ( !_active.TryGetValue( radio, out var stream ) ) return;
		stream.Player?.Stop();
		stream.Player?.Dispose();
		_active.Remove( radio );
	}

	private void UpdatePlayer( VehicleRadio radio, ActiveStream stream )
	{
		// (Re)create MusicPlayer if URL changed or not yet created
		if ( stream.Player == null || stream.PlayingUrl != radio.StreamUrl )
		{
			stream.Player?.Stop();
			stream.Player?.Dispose();
			stream.Player = MusicPlayer.PlayUrl( radio.StreamUrl );
			stream.PlayingUrl = radio.StreamUrl;
			stream.SeekApplied = false;
			stream.SeekRetryUntil = Time.Now + 3f;
			RadioLog( $"[RAS] MusicPlayer (re)created for {radio.GameObject.Name} | url={radio.StreamUrl}" );
		}

		if ( stream.Player == null ) return;

		// Apply seek with time compensation (accounts for HTTP fetch latency)
		if ( radio.SeekPending )
		{
			var elapsed = Time.Now - radio.SeekReceivedAt;
			var seekTo = radio.SeekTarget + elapsed;
			RadioLog( $"[RAS] SeekPending on {radio.GameObject.Name}: target={radio.SeekTarget:F2}s, elapsed={elapsed:F2}s → seekTo={seekTo:F2}s" );
			try 
			{ 
				stream.Player.Seek( seekTo ); 
				RadioLog( $"[RAS] stream.Player.Seek() called." );
			} 
			catch ( Exception e ) 
			{ 
				RadioLog( $"[RAS] stream.Player.Seek() EXCEPTION: {e.Message}" ); 
			}
			stream.SeekApplied = false;
			stream.SeekRetryUntil = Time.Now + 3f;
			radio.ClearSeekPending();
		}

		// Retry seek until PlaybackTime confirms it worked (or deadline passes)
		if ( !stream.SeekApplied )
		{
			if ( Time.Now < stream.SeekRetryUntil )
			{
				if ( stream.Player.PlaybackTime >= 0.5f )
				{
					RadioLog( $"[RAS] Seek verified for {radio.GameObject.Name}. PlaybackTime={stream.Player.PlaybackTime:F2}s. Stopping retries." );
					stream.SeekApplied = true;
				}
				else
				{
					var elapsed = Time.Now - radio.SeekReceivedAt;
					var seekTo = radio.SeekTarget + elapsed;
					try 
					{ 
						stream.Player.Seek( seekTo ); 
						// To avoid spamming log every frame, only log randomly ~1/60 frames
						if ( Random.Shared.Next( 60 ) == 0 )
						{
							RadioLog( $"[RAS] Retry Seek() to {seekTo:F2}s... PlaybackTime={stream.Player.PlaybackTime:F2}s" );
						}
					} 
					catch { }
				}
			}
			else
			{
				RadioLog( $"[RAS] Seek retry timeout for {radio.GameObject.Name}. Final PlaybackTime={stream.Player.PlaybackTime:F2}s" );
				stream.SeekApplied = true;
			}
		}

		var driverSeat = radio.Components.Get<BaseChair>( FindMode.EverythingInSelfAndDescendants );
		stream.Player.Position    = driverSeat.IsValid() ? driverSeat.WorldPosition : radio.WorldPosition;
		stream.Player.ListenLocal = false;
		stream.Player.TargetMixer = _radioMixer;
		stream.Player.Distance    = VehicleRadio.AudioMaxDistance;
		stream.Player.Falloff     = VehicleRadio.AudioFalloff;
		stream.Player.Volume      = radio.IsLocalPlayerInside() ? 0f : ( radio.Volume / 100f ) * 0.2f;
	}

	protected override void OnDestroy()
	{
		foreach ( var kv in _active )
		{
			kv.Value.Player?.Stop();
			kv.Value.Player?.Dispose();
		}
		_active.Clear();
	}
}
