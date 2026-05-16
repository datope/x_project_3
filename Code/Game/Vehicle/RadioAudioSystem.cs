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
	[Property, Range( 1, 10 )] public int MaxSimultaneousStreams { get; set; } = 2;

	/// <summary> Keep a paused stream alive briefly so play/stop spam doesn't recreate the decoder every click. </summary>
	[Property, Range( 0f, 30f )] public float StoppedStreamKeepAliveSeconds { get; set; } = 8f;

	/// <summary> Wait for track/seek spam to settle, then recreate only the latest requested stream. </summary>
	[Property, Range( 0f, 2f )] public float RecreateDebounceSeconds { get; set; } = 0.35f;

	/// <summary> Minimum time between expensive MusicPlayer.PlayUrl calls per radio. </summary>
	[Property, Range( 0f, 5f )] public float RecreateCooldownSeconds { get; set; } = 0.75f;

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
		public int StreamGeneration = int.MinValue;
		public string PendingUrl;
		public int PendingGeneration = int.MinValue;
		public float PendingSince;
		public float LastRecreateAt = -999f;
		public float StoppedSince;
		public bool HasStoppedSince;
		public BaseChair DriverSeat;
	}

	private readonly Dictionary<VehicleRadio, ActiveStream> _active = new();
	private Mixer _radioMixer;
	private readonly List<(VehicleRadio radio, float loudness)> _candidates = new();
	private readonly Dictionary<VehicleRadio, float> _loudnessMap = new();
	private readonly List<VehicleRadio> _cachedAllRadios = new();
	private readonly List<VehicleRadio> _toRemove = new();
	private RealTimeSince _sinceRadioScan;
	private VehicleRadio _localPlayerRadio;
	private RealTimeSince _sinceLocalRadioScan;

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
		RefreshLocalPlayerRadio();

		// Пересканировать все VehicleRadio в сцене раз в 0.5с, а не каждый кадр
		if ( _sinceRadioScan > 0.5f )
		{
			_sinceRadioScan = 0;
			_cachedAllRadios.Clear();
			_cachedAllRadios.AddRange( Scene.GetAllComponents<VehicleRadio>() );
		}

		// 1. Build sorted candidate list (loudness descending), skip own car
		_candidates.Clear();
		foreach ( var radio in _cachedAllRadios )
		{
			if ( !radio.IsValid() ) continue;
			if ( !radio.IsPlaying || string.IsNullOrEmpty( radio.StreamUrl ) ) continue;

			var dist = camPos.Distance( radio.WorldPosition );
			var normalized = dist / VehicleRadio.AudioMaxDistance;
			if ( normalized >= 1f ) continue;

			var falloff = VehicleRadio.AudioFalloff.Evaluate( normalized );
			var loudness = ( radio.Volume / 100f ) * falloff;
			_candidates.Add( (radio, loudness) );
		}

		_candidates.Sort( ( a, b ) => b.loudness.CompareTo( a.loudness ) );

		// 2. Evict entries that are no longer valid or have stayed stopped long enough
		_toRemove.Clear();
		foreach ( var kv in _active )
		{
			var r = kv.Key;
			var stream = kv.Value;

			if ( !r.IsValid() || string.IsNullOrEmpty( r.StreamUrl ) )
			{
				_toRemove.Add( r );
				continue;
			}

			if ( !r.IsPlaying )
			{
				if ( !stream.HasStoppedSince )
				{
					stream.StoppedSince = Time.Now;
					stream.HasStoppedSince = true;
				}

				if ( Time.Now - stream.StoppedSince >= StoppedStreamKeepAliveSeconds )
					_toRemove.Add( r );

				continue;
			}

			stream.HasStoppedSince = false;
		}
		foreach ( var r in _toRemove )
			EvictRadio( r );

		// 3. Build current-loudness lookup (including active radios not in candidate list → loudness 0)
		_loudnessMap.Clear();
		foreach ( var (radio, loudness) in _candidates )
			_loudnessMap[radio] = loudness;

		// 4. Try to add candidates that aren't active yet
		foreach ( var (radio, loudness) in _candidates )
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
			var quietest = FindQuietestActive( _loudnessMap );
			if ( quietest == null ) break;

			var quietestLoudness = _loudnessMap.TryGetValue( quietest, out var ql ) ? ql : 0f;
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
		var stream = new ActiveStream
		{
			DriverSeat = radio.Components.Get<BaseChair>( FindMode.EverythingInSelfAndDescendants )
		};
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
		if ( string.IsNullOrEmpty( radio.StreamUrl ) )
			return;

		var gen = radio.StreamGeneration;

		if ( stream.Player == null )
		{
			if ( radio.IsPlaying )
				RecreatePlayer( radio, stream, radio.StreamUrl, gen );
		}
		else if ( stream.PlayingUrl != radio.StreamUrl || stream.StreamGeneration != gen )
		{
			QueueRecreate( stream, radio.StreamUrl, gen );
			TryApplyQueuedRecreate( radio, stream );
		}

		if ( stream.Player == null ) return;

		if ( !radio.IsPlaying )
		{
			stream.Player.Paused = true;
			stream.Player.Volume = 0f;
			return;
		}

		stream.Player.Paused = false;
		stream.Player.Position    = stream.DriverSeat.IsValid() ? stream.DriverSeat.WorldPosition : radio.WorldPosition;
		stream.Player.ListenLocal = false;
		stream.Player.TargetMixer = null;
		stream.Player.Distance    = VehicleRadio.AudioMaxDistance;
		stream.Player.Falloff     = VehicleRadio.AudioFalloff;
		
		var radioVol = _radioMixer != null ? _radioMixer.Volume : 1f;
		
		bool isMyCar = radio.GameObject.Network.Owner == Connection.Local;
		bool shouldMute3D = _localPlayerRadio.IsValid() && _localPlayerRadio == radio && isMyCar;
		
		stream.Player.Volume      = shouldMute3D ? 0f : ( radio.Volume / 100f ) * radio.ExteriorVolumeMultiplier * 0.2f * radioVol;
	}

	private void RefreshLocalPlayerRadio()
	{
		if ( _sinceLocalRadioScan <= 0.25f )
			return;

		_sinceLocalRadioScan = 0;
		_localPlayerRadio = null;

		var localPlayer = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !localPlayer.IsValid() )
			return;

		var chair = Scene.GetAll<BaseChair>().FirstOrDefault( x =>
			x is not SurfaceSitChair
			&& x.IsOccupied
			&& x.GetOccupant() == localPlayer );
		if ( !chair.IsValid() )
			return;

		_localPlayerRadio = chair.GameObject.Components.GetInAncestorsOrSelf<VehicleRadio>();
	}

	private void QueueRecreate( ActiveStream stream, string url, int generation )
	{
		if ( stream.PendingUrl == url && stream.PendingGeneration == generation )
			return;

		stream.PendingUrl = url;
		stream.PendingGeneration = generation;
		stream.PendingSince = Time.Now;
	}

	private void TryApplyQueuedRecreate( VehicleRadio radio, ActiveStream stream )
	{
		if ( string.IsNullOrEmpty( stream.PendingUrl ) )
			return;
		if ( !radio.IsPlaying )
			return;
		if ( Time.Now - stream.PendingSince < RecreateDebounceSeconds )
			return;
		if ( Time.Now - stream.LastRecreateAt < RecreateCooldownSeconds )
			return;

		RecreatePlayer( radio, stream, stream.PendingUrl, stream.PendingGeneration );
		stream.PendingUrl = null;
		stream.PendingGeneration = int.MinValue;
	}

	private void RecreatePlayer( VehicleRadio radio, ActiveStream stream, string url, int generation )
	{
		stream.Player?.Stop();
		stream.Player?.Dispose();
		stream.Player = MusicPlayer.PlayUrl( url );
		stream.PlayingUrl = url;
		stream.StreamGeneration = generation;
		stream.LastRecreateAt = Time.Now;
		RadioLog( $"[RAS] MusicPlayer (re)created for {radio.GameObject.Name} | url={url.Substring(0, Math.Min(50, url.Length))}..." );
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
