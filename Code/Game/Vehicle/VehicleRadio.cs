using Sandbox;
using Sandbox.Audio;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Sandbox.Driving;

/// <summary>
/// 3D Радио для машины. Скачивает прямую HLS-ссылку (m3u8) через наш f4menu-web API и играет её через MusicPlayer.
/// </summary>
[Title( "Vehicle Radio" )]
[Category( "Vehicle" )]
[Icon( "radio" )]
public sealed class VehicleRadio : Component, IGameObjectNetworkEvents
{
	[Sync, Change( nameof(OnStreamUrlChanged) )] public string StreamUrl { get; set; }
	[Sync] public string CurrentPlaylistUrl { get; set; }
	[Sync, Change( nameof(OnPlayStateChanged) )] public bool IsPlaying { get; set; }
	[Sync] public float Volume { get; set; } = 100f;
	[Sync, Change( nameof(OnSeekTimeChanged) )] public float SeekTime { get; set; }

	private void OnSeekTimeChanged( float oldTime, float newTime )
	{
		// Игнорируем мелкие рассинхроны, реагируем только на явную ручную перемотку
		if ( System.Math.Abs(newTime - oldTime) < 2f ) return;

		if ( _musicPlayer != null && !string.IsNullOrWhiteSpace(CurrentPlaylistUrl) )
		{
			Log.Info( $"[VehicleRadio] Manual seek to {newTime}s. Restarting stream via proxy..." );
			RestartPlayer();
			
			var baseUrl = "https://f4menu-web-production.up.railway.app";
			if ( !string.IsNullOrEmpty(StreamUrl) && StreamUrl.Contains("/api/sc-stream-proxy") )
			{
				baseUrl = StreamUrl.Substring(0, StreamUrl.IndexOf("/api/sc-stream-proxy"));
			}

			LoadSoundCloudUrl( CurrentPlaylistUrl, baseUrl, newTime );
		}
	}

	private MusicPlayer _musicPlayer;
	private string _currentPlayingUrl;
	private static Mixer _radioMixer;
	
	// Храним оригинальную ссылку на SoundCloud, чтобы не перезапускать просто так
	private string _lastScUrl;

	protected override void OnStart()
	{
		_radioMixer ??= Mixer.FindMixerByName( "Radio" ) ?? Mixer.Default;

		// Make sure the radio object is networked
		if ( !GameObject.Network.Active && !Scene.IsEditor )
		{
			GameObject.NetworkSpawn();
		}
	}

	public void OnNetworkSpawn( Connection channel )
	{
		// When a new client connects, make sure they get the current radio state
	}

	public void OnNetworkDestroy()
	{
		_musicPlayer?.Stop();
		_musicPlayer?.Dispose();
	}

	private void OnStreamUrlChanged( string oldUrl, string newUrl )
	{
		RestartPlayer();
	}

	private void OnPlayStateChanged( bool oldState, bool newState )
	{
		RestartPlayer();
	}

	private void RestartPlayer()
	{
		_musicPlayer?.Stop();
		_musicPlayer?.Dispose();
		_musicPlayer = null;
		_currentPlayingUrl = null;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless ) return;

		bool shouldPlay = IsPlaying && !string.IsNullOrWhiteSpace( StreamUrl );
		
		// Если игрок далеко, не качаем аудиопоток
		bool inRange = false;
		if ( Scene.Camera.IsValid() )
		{
			inRange = Scene.Camera.WorldPosition.DistanceSquared( WorldPosition ) < 1500000;
		}

		if ( shouldPlay && inRange )
		{
			if ( _musicPlayer == null || _currentPlayingUrl != StreamUrl )
			{
				_musicPlayer?.Stop();
				_musicPlayer?.Dispose();
				_musicPlayer = MusicPlayer.PlayUrl( StreamUrl );
				if ( _musicPlayer != null )
				{
					_musicPlayer.Distance = 1500;
					_musicPlayer.Falloff = new Curve( new System.Collections.Generic.List<Curve.Frame>
					{
						new( 0f, 1f ),    // Возле самой машины (0 м) громкость 100%
						new( 0.025f, 0.5f ), // В радиусе ~1 метров громкость падает до 50%
						new( 0.1f, 0.1f ),  // В радиусе ~4 метров звук падает до 10% (быстрое затухание)
						new( 0.2f, 0.02f ),  // В радиусе ~8 метров звук падает до 2%
						new( 1f, 0f ),    // На максимальной дистанции (38 метров) - полная тишина
					} );
					_currentPlayingUrl = StreamUrl;
					// SeekTime игнорируем, т.к. прокси сам отдаст поток с нужного времени (EXT-X-START)
				}
			}
		}
		else
		{
			if ( _musicPlayer != null )
			{
				_musicPlayer?.Stop();
				_musicPlayer?.Dispose();
				_musicPlayer = null;
				_currentPlayingUrl = null;
			}
		}

		if ( _musicPlayer != null )
		{
			_radioMixer ??= Mixer.FindMixerByName( "Radio" ) ?? Mixer.Default;

			// Для всех звук идет из машины (3D)
			var driverSeat = Components.Get<BaseChair>( FindMode.EverythingInSelfAndDescendants );
			_musicPlayer.Position = driverSeat.IsValid() ? driverSeat.WorldPosition : WorldPosition;
			_musicPlayer.ListenLocal = false;
			_musicPlayer.TargetMixer = _radioMixer;
			_musicPlayer.Volume = (Volume / 100f) * 10f;
		}
	}

	protected override void OnDestroy()
	{
		_musicPlayer?.Stop();
		_musicPlayer?.Dispose();
		_musicPlayer = null;
	}

	/// <summary>
	/// When the driver changes, we update the network owner of the radio so that [Rpc.Owner] calls work correctly.
	/// </summary>
	public void SetOwner( Connection newOwner )
	{
		if ( GameObject.Network.Owner != newOwner )
		{
			GameObject.Network.AssignOwnership( newOwner );
			Log.Info( $"[VehicleRadio] Changed owner to {newOwner}" );
		}
	}

	// Unused fields from previous seek logic (can be removed later)
	// private float _expectedTime;
	// private TimeSince _timeSinceUpdate;
	// private TimeSince _lastSeekTime;

	[Rpc.Broadcast]
	public void SyncFromWeb( string scUrl, bool isPlaying, float time, float volume, string backendApiBase )
	{
		if ( GameObject.Network.Owner != Connection.Local ) return;
		if ( string.IsNullOrWhiteSpace( scUrl ) ) return;

		IsPlaying = isPlaying;
		Volume = volume;

		bool urlChanged = _lastScUrl != scUrl;

		if ( urlChanged )
		{
			Log.Info( $"[VehicleRadio] Playlist changed to {scUrl}" );
			_lastScUrl = scUrl;
			CurrentPlaylistUrl = scUrl;
			SeekTime = time;
			LoadSoundCloudUrl( scUrl, backendApiBase, time, false );
		}
		else
		{
			// Seek or play/pause
			SeekTime = time;
		}
	}

	[Rpc.Broadcast]
	public void LoadSoundCloudUrl( string scUrl, string backendApiBase = "https://f4menu-web-production.up.railway.app", float startTime = 0f, bool isPlaylistChange = true )
	{
		if ( GameObject.Network.Owner != Connection.Local ) return;

		if ( string.IsNullOrWhiteSpace( scUrl ) )
		{
			StreamUrl = "";
			IsPlaying = false;
			_lastScUrl = "";
			if ( isPlaylistChange ) CurrentPlaylistUrl = "";
			return;
		}

		_lastScUrl = scUrl;
		if ( isPlaylistChange ) CurrentPlaylistUrl = scUrl;
		
		// Направляем плеер прямо в наш бэкенд прокси. Там m3u8 получит #EXT-X-START если startTime > 0.
		StreamUrl = $"{backendApiBase}/api/sc-stream-proxy?url={System.Uri.EscapeDataString( scUrl )}&start={startTime}";
		IsPlaying = true;
	}
	
	[Rpc.Broadcast]
	public void SetPlaying( bool play )
	{
		if ( GameObject.Network.Owner != Connection.Local ) return;
		IsPlaying = play;
	}

	[Rpc.Broadcast]
	public void SetVolume( float vol )
	{
		if ( GameObject.Network.Owner != Connection.Local ) return;
		Volume = System.Math.Clamp( vol, 0f, 100f );
	}
}
