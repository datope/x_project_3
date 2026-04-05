using Sandbox.Audio;

namespace Sandbox.Driving;

public sealed partial class Car : IRadioListener
{
	private static Mixer RadioMixer = Mixer.FindMixerByName( "Radio" );
	private MusicPlayer MusicPlayer;
	[Sync] public RadioEntry CurrentRadio { get; private set; }
	[Sync] public float RadioVolume { get; private set; } = 100;
	private RadioEntry _lastRadio;

	private void SetRadio( string url )
	{
		if ( Application.IsHeadless )
			return;
		MusicPlayer?.Stop();
		MusicPlayer?.Dispose();
		MusicPlayer = MusicPlayer.PlayUrl( url );
		MusicPlayer.Distance = 750;
		MusicPlayer.Falloff = new Curve( new List<Curve.Frame>
			{
				new(0f, 1),
				new(1f, 0f, MathF.PI, -MathF.PI),
			} );
		MusicPlayer.Volume = 1;
	}

	private bool CanDownloadRadio()
	{
		var cam = Scene.Camera;
		if ( !cam.IsValid() )
			return false;

		if ( CurrentRadio is null )
			return false;

		if ( _lastRadio is not null && _lastRadio.url == CurrentRadio.url )
			return false;

		return cam.WorldPosition.DistanceSquared( WorldPosition ) < 1000000;
	}

	private void UpdateRadio()
	{
		if ( Application.IsHeadless )
			return;

		if ( CanDownloadRadio() )
		{
			SetRadio( CurrentRadio.url );
			_lastRadio = CurrentRadio;
		}

		if ( MusicPlayer is not null )
		{
			RadioMixer ??= Mixer.FindMixerByName( "Radio" );
			if ( Player.Local.CurrentVehicle == this )
			{
				MusicPlayer.Position = Scene.Camera.WorldPosition;
				MusicPlayer.TargetMixer = RadioMixer;
				MusicPlayer.Volume = RadioVolume / 100;
			}
			else
			{
				MusicPlayer.Position = WorldPosition;
				MusicPlayer.TargetMixer = Mixer.Default;
				MusicPlayer.Volume = RadioVolume / 100 * RadioMixer.Volume;

				if ( Scene.Camera.WorldPosition.DistanceSquared( WorldPosition ) > 1000000 )
				{

					MusicPlayer?.Stop();
					MusicPlayer?.Dispose();
					MusicPlayer = null;
				}
			}

		}

	}
	void IRadioListener.OnChange( RadioEntry radio )
	{
		if ( CurrentRadio == radio )
			return;
		CurrentRadio = radio;
	}
	void IRadioListener.OnVolumeChange( float volume )
	{
		RadioVolume = volume;
	}
}
