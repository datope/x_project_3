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
public sealed class VehicleRadio : Component
{
	[Sync, Change( nameof(OnStreamUrlChanged) )] public string StreamUrl { get; set; }
	[Sync] public string CurrentPlaylistUrl { get; set; }
	[Sync, Change( nameof(OnPlayStateChanged) )] public bool IsPlaying { get; set; }
	[Sync] public float Volume { get; set; } = 100f;
	[Sync, Change( nameof(OnSeekTimeChanged) )] public float SeekTime { get; set; }

	private void OnSeekTimeChanged( float oldTime, float newTime )
	{
		if ( _musicPlayer != null )
		{
			_musicPlayer.Seek( newTime );
		}
	}

	private MusicPlayer _musicPlayer;
	private string _currentPlayingUrl;
	private static Mixer _radioMixer;
	
	// Храним оригинальную ссылку на SoundCloud, чтобы не запрашивать API дважды для одной и той же ссылки
	private string _lastScUrl;

	protected override void OnStart()
	{
		_radioMixer ??= Mixer.FindMixerByName( "Radio" ) ?? Mixer.Default;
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
					if ( SeekTime > 0 )
					{
						_musicPlayer.Seek( SeekTime );
					}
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

	public bool IsLocalPlayerInside()
	{
		var localPlayer = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !localPlayer.IsValid() ) return false;

		var chair = Scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == localPlayer );
		if ( !chair.IsValid() ) return false;

		return chair.GameObject.IsDescendant( GameObject );
	}

	/// <summary>
	/// Returns true if the RPC caller is currently sitting in this vehicle (or we fallback to Network.Owner).
	/// </summary>
	private bool IsCallerAuthorized()
	{
		if ( Rpc.Caller == null ) return true; // Host / local call

		// Check if the caller is sitting in this vehicle's chairs
		var allChairs = Components.GetAll<BaseChair>( FindMode.EverythingInSelfAndDescendants );
		foreach ( var chair in allChairs )
		{
			if ( !chair.IsOccupied ) continue;
			var occupant = chair.GetOccupant();
			if ( occupant.IsValid() && occupant.Network.Owner == Rpc.Caller )
			{
				return true;
			}
		}

		// Fallback: If no one is sitting, or we couldn't find them, check if they own the car object
		return GameObject.Network.Owner == Rpc.Caller;
	}

	private float _expectedTime;
	private TimeSince _timeSinceUpdate;
	private TimeSince _lastSeekTime;

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SyncFromWeb( string scUrl, bool isPlaying, float time, float volume, string backendApiBase )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( scUrl ) ) return;

		IsPlaying = isPlaying;
		Volume = volume;

		if ( _lastScUrl != scUrl )
		{
			// Трек сменился! Загружаем новый стрим и запоминаем время.
			SeekTime = time;
			LoadSoundCloudUrl( scUrl, backendApiBase );
		}
		else
		{
			// React-плеер посылает SyncFromWeb только при реальных изменениях или перемотках
			SeekTime = time;
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public async void LoadSoundCloudUrl( string scUrl, string backendApiBase = "https://f4menu-web-production.up.railway.app" )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( scUrl ) )
		{
			StreamUrl = "";
			IsPlaying = false;
			_lastScUrl = "";
			return;
		}

		if ( _lastScUrl == scUrl )
		{
			IsPlaying = true;
			return;
		}

		_lastScUrl = scUrl;
		CurrentPlaylistUrl = scUrl;
		
		try
		{
			// Обращаемся к нашему f4menu-web API для извлечения m3u8 потока
			var requestUrl = $"{backendApiBase}/api/sc-stream?url={System.Uri.EscapeDataString( scUrl )}";
			var response = await Http.RequestAsync( requestUrl, "GET" );
			
			if ( (int)response.StatusCode == 200 )
			{
				var content = await response.Content.ReadAsStringAsync();
				var result = System.Text.Json.JsonSerializer.Deserialize<ScStreamResponse>( content );
				
				if ( !string.IsNullOrWhiteSpace( result?.StreamUrl ) )
				{
					StreamUrl = result.StreamUrl;
					IsPlaying = true;
					Log.Info( $"[VehicleRadio] Successfully resolved stream: {StreamUrl}" );
				}
			}
			else
			{
				Log.Error( $"[VehicleRadio] Failed to resolve SoundCloud stream. Status: {response.StatusCode}" );
			}
		}
		catch ( System.Exception ex )
		{
			Log.Error( $"[VehicleRadio] Error fetching HLS stream: {ex.Message}" );
		}
	}
	
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SetPlaying( bool play )
	{
		if ( !IsCallerAuthorized() ) return;
		IsPlaying = play;
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SetVolume( float vol )
	{
		if ( !IsCallerAuthorized() ) return;
		Volume = System.Math.Clamp( vol, 0f, 100f );
	}

	private class ScStreamResponse
	{
		[JsonPropertyName("streamUrl")]
		public string StreamUrl { get; set; }
		[JsonPropertyName("error")]
		public string Error { get; set; }
	}
}
