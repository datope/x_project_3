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

	private MusicPlayer _musicPlayer;
	private string _currentPlayingUrl;
	private static Mixer _radioMixer;
	
	// Храним оригинальную ссылку на SoundCloud, чтобы не перезапускать просто так
	private string _lastScUrl;
	private string _pendingScUrl;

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
			
			if ( IsLocalPlayerInside() )
			{
				_musicPlayer.Volume = 0f;
			}
			else
			{
				_musicPlayer.Volume = (Volume / 100f) * 10f;
			}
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

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SyncFromWeb( string scUrl, bool isPlaying, float time, float volume, string backendApiBase, string playlistUrl = "" )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( scUrl ) ) return;

		IsPlaying = isPlaying;
		Volume = volume;

		if ( !string.IsNullOrWhiteSpace( playlistUrl ) )
		{
			CurrentPlaylistUrl = playlistUrl;
		}

		if ( _lastScUrl != scUrl )
		{
			// Трек сменился! Запрашиваем новый прямой стрим
			_lastScUrl = scUrl;
			var fetchUrl = string.IsNullOrWhiteSpace( playlistUrl ) ? scUrl : playlistUrl;
			LoadSoundCloudUrl( fetchUrl, backendApiBase );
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
			_pendingScUrl = "";
			return;
		}

		_pendingScUrl = scUrl;
		
		try
		{
			var requestUrl = $"{backendApiBase}/api/sc-stream?url={System.Uri.EscapeDataString( scUrl )}";
			var response = await Http.RequestAsync( requestUrl, "GET" );
			
			// Prevent race conditions: check if another track was requested while we were waiting
			if ( _pendingScUrl != scUrl ) return;

			if ( (int)response.StatusCode == 200 )
			{
				var content = await response.Content.ReadAsStringAsync();
				var result = System.Text.Json.JsonSerializer.Deserialize<ScStreamResponse>( content );
				
				if ( !string.IsNullOrWhiteSpace( result?.StreamUrl ) )
				{
					StreamUrl = result.StreamUrl;
					IsPlaying = true;
				}
			}
		}
		catch { }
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
