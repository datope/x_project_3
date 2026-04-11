using Sandbox;
using Sandbox.Audio;
using Sandbox.Driving;
using System.Linq;

namespace Sandbox.Driving;

/// <summary>
/// Global component (lives in system.scene) that manages the single MusicPlayer used for
/// 3D vehicle radio audio. Each frame it picks the VehicleRadio with the highest apparent
/// loudness (volume × falloff) and streams that car's audio. This avoids the MusicPlayer
/// singleton limitation where only one stream can play at a time.
/// </summary>
[Title( "Radio Audio System" )]
[Category( "Vehicle" )]
[Icon( "spatial_audio_on" )]
public sealed class RadioAudioSystem : Component
{
	/// <summary>
	/// How much louder a candidate radio must be vs the current one to trigger a switch.
	/// Prevents rapid oscillation when two cars have similar apparent loudness.
	/// 1.25 = must be 25% louder to switch.
	/// </summary>
	[Property, Range( 1f, 3f )] public float SwitchThreshold { get; set; } = 1.25f;

	private MusicPlayer _musicPlayer;
	private VehicleRadio _currentRadio;
	private string _currentPlayingUrl;
	private Mixer _radioMixer;

	private static void RadioLog( string msg )
	{
		if ( Sandbox.UI.VehicleMusicPanel.IsScDebug ) Log.Info( $"[SC RadioSys] {msg}" );
	}

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless ) return;

		_radioMixer ??= Mixer.FindMixerByName( "Radio" ) ?? Mixer.Default;

		TickSelectRadio();
		TickPlayer();
	}

	/// <summary>
	/// Iterates all active VehicleRadio components and picks the one with the highest
	/// apparent loudness: (Volume / 100) × falloffCurve(normalizedDistance).
	/// </summary>
	private void TickSelectRadio()
	{
		if ( !Scene.Camera.IsValid() ) return;

		var camPos = Scene.Camera.WorldPosition;

		VehicleRadio best = null;
		float bestLoudness = 0f;
		float currentLoudness = 0f;

		foreach ( var radio in Scene.GetAllComponents<VehicleRadio>() )
		{
			if ( !radio.IsValid() ) continue;
			if ( !radio.IsPlaying || string.IsNullOrEmpty( radio.StreamUrl ) ) continue;

			// Local player hears their own car via the 2D WebPanel — skip it here
			if ( radio.IsLocalPlayerInside() ) continue;

			var dist = camPos.Distance( radio.WorldPosition );
			var normalized = dist / VehicleRadio.AudioMaxDistance;
			if ( normalized >= 1f ) continue;

			var falloff = VehicleRadio.AudioFalloff.Evaluate( normalized );
			var loudness = ( radio.Volume / 100f ) * falloff;

			if ( loudness > bestLoudness )
			{
				bestLoudness = loudness;
				best = radio;
			}

			if ( radio == _currentRadio )
				currentLoudness = loudness;
		}

		if ( best == _currentRadio ) return;

		// Hysteresis: only switch if the new candidate is significantly louder
		if ( _currentRadio.IsValid() && best != null && bestLoudness < currentLoudness * SwitchThreshold )
			return;

		if ( best != _currentRadio )
		{
			RadioLog( $"Switch: {_currentRadio?.GameObject?.Name ?? "none"} → {best?.GameObject?.Name ?? "none"} (loudness {bestLoudness:F3})" );
			SwitchTo( best );
		}
	}

	private void SwitchTo( VehicleRadio radio )
	{
		_musicPlayer?.Stop();
		_musicPlayer?.Dispose();
		_musicPlayer = null;
		_currentPlayingUrl = null;
		_currentRadio = radio;
	}

	private void TickPlayer()
	{
		// If current radio went away or stopped, clear
		if ( _currentRadio.IsValid() && ( !_currentRadio.IsPlaying || string.IsNullOrEmpty( _currentRadio.StreamUrl ) ) )
			SwitchTo( null );

		if ( !_currentRadio.IsValid() )
		{
			if ( _musicPlayer != null )
			{
				_musicPlayer.Stop();
				_musicPlayer.Dispose();
				_musicPlayer = null;
				_currentPlayingUrl = null;
			}
			return;
		}

		// (Re)create MusicPlayer if needed or if stream URL changed
		if ( _musicPlayer == null || _currentPlayingUrl != _currentRadio.StreamUrl )
		{
			_musicPlayer?.Stop();
			_musicPlayer?.Dispose();
			_musicPlayer = MusicPlayer.PlayUrl( _currentRadio.StreamUrl );
			_currentPlayingUrl = _currentRadio.StreamUrl;
		}

		if ( _musicPlayer == null ) return;

		// Update position, volume, and audio settings every frame
		var driverSeat = _currentRadio.Components.Get<BaseChair>( FindMode.EverythingInSelfAndDescendants );
		_musicPlayer.Position   = driverSeat.IsValid() ? driverSeat.WorldPosition : _currentRadio.WorldPosition;
		_musicPlayer.ListenLocal = false;
		_musicPlayer.TargetMixer = _radioMixer;
		_musicPlayer.Distance   = VehicleRadio.AudioMaxDistance;
		_musicPlayer.Falloff    = VehicleRadio.AudioFalloff;
		_musicPlayer.Volume     = ( _currentRadio.Volume / 100f ) * 0.2f;
	}

	protected override void OnDestroy()
	{
		_musicPlayer?.Stop();
		_musicPlayer?.Dispose();
		_musicPlayer = null;
	}
}
