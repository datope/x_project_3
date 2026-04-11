using Sandbox;
using Sandbox.Audio;
using System;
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
				_musicPlayer.Volume = (Volume / 100f) * 0.2f;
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

	private string _lastKnownTrackUrl;
	private string _pendingFetchUrl;

	private static void RadioLog( string msg )
	{
		if ( Sandbox.UI.VehicleMusicPanel.IsScDebug ) Log.Info( $"[SC Radio] {msg}" );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void OnTrackChanged( string trackUrl, string playlistUrl, string backendApiBase )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( trackUrl ) ) return;

		if ( !string.IsNullOrWhiteSpace( playlistUrl ) )
			CurrentPlaylistUrl = playlistUrl;

		if ( _lastKnownTrackUrl == trackUrl )
		{
			RadioLog( $"OnTrackChanged: тот же трек, пропускаю | {trackUrl}" );
			return;
		}

		RadioLog( $"OnTrackChanged: новый трек | 2D: {trackUrl}" );
		_lastKnownTrackUrl = trackUrl;

		FetchAndPlayStream( trackUrl, playlistUrl, backendApiBase );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void OnStateChanged( bool isPlaying, float volume )
	{
		if ( !IsCallerAuthorized() ) return;
		RadioLog( $"OnStateChanged: 3D → {(isPlaying ? "playing" : "paused")} vol={volume:F0} | stream={(string.IsNullOrEmpty(StreamUrl) ? "нет" : "есть")}" );
		IsPlaying = isPlaying;
		Volume = System.Math.Clamp( volume, 0f, 100f );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void OnSeekChanged( int positionMs, string backendApiBase )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( _lastKnownTrackUrl ) )
		{
			RadioLog( "OnSeekChanged: нет текущего трека, игнорирую" );
			return;
		}

		var seekSec = positionMs / 1000.0;
		RadioLog( $"OnSeekChanged: 2D @ {seekSec:F1}s → перезапускаю 3D поток с {seekSec:F1}s" );
		FetchAndPlayStream( _lastKnownTrackUrl, null, backendApiBase, seekSec );
	}

	private async void FetchAndPlayStream( string trackUrl, string playlistUrl, string backendApiBase, double seekSec = 0.0 )
	{
		if ( string.IsNullOrWhiteSpace( trackUrl ) ) return;

		_pendingFetchUrl = trackUrl;
		var seekLabel = seekSec > 0.0 ? $" seekSec={seekSec:F1}" : "";
		RadioLog( $"FetchAndPlayStream: GET /api/sc-stream | track={trackUrl}{seekLabel}" );
		try
		{
			var requestUrl = $"{backendApiBase}/api/sc-stream?url={System.Uri.EscapeDataString( trackUrl )}";
			if ( seekSec > 0.0 )
				requestUrl += $"&seekSec={seekSec:F1}";

			var response = await Http.RequestAsync( requestUrl, "GET" );

			if ( _pendingFetchUrl != trackUrl )
			{
				RadioLog( "FetchAndPlayStream: гонка — ответ устарел, сбрасываю" );
				return;
			}

			if ( (int)response.StatusCode == 200 )
			{
				var content = await response.Content.ReadAsStringAsync();
				var result = System.Text.Json.JsonSerializer.Deserialize<ScStreamResponse>( content );
				if ( !string.IsNullOrWhiteSpace( result?.StreamUrl ) )
				{
					var shortUrl = result.StreamUrl.Length > 80 ? result.StreamUrl[..80] + "…" : result.StreamUrl;
					RadioLog( $"FetchAndPlayStream: ОК → 3D m3u8: {shortUrl}" );
					StreamUrl = result.StreamUrl;
					IsPlaying = true;
				}
				else
				{
					RadioLog( "FetchAndPlayStream: ответ пустой streamUrl" );
				}
			}
			else
			{
				RadioLog( $"FetchAndPlayStream: HTTP {(int)response.StatusCode} — поток не получен" );
			}
		}
		catch ( Exception e )
		{
			RadioLog( $"FetchAndPlayStream: исключение — {e.Message}" );
		}
	}

	private class ScStreamResponse
	{
		[JsonPropertyName("streamUrl")]
		public string StreamUrl { get; set; }
		[JsonPropertyName("error")]
		public string Error { get; set; }
	}
}
