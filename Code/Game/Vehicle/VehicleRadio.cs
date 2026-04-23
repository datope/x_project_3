using Sandbox;
using Sandbox.Audio;
using System;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Sandbox.Driving;

/// <summary>
/// Networked radio state for a vehicle. Audio playback is handled by RadioAudioSystem.
/// </summary>
[Title( "Vehicle Radio" )]
[Category( "Vehicle" )]
[Icon( "radio" )]
public sealed class VehicleRadio : Component
{
	[Sync] public string StreamUrl { get; set; }
	[Sync] public string CurrentPlaylistUrl { get; set; }
	[Sync] public bool IsPlaying { get; set; }
	[Sync] public float Volume { get; set; } = 100f;
	[Sync] public float ExteriorVolumeMultiplier { get; set; } = 1.0f;

	/// <summary> Bumps when a new HLS stream is applied — forces 3D MusicPlayer recreate even if StreamUrl string matches. </summary>
	[Sync] public int StreamGeneration { get; set; }

	/// <summary> Maximum distance (units) at which the radio can be heard. </summary>
	public const float AudioMaxDistance = 1500f;

	/// <summary> Falloff curve shared with RadioAudioSystem. Normalized 0–1 where 1 = AudioMaxDistance. </summary>
	public static readonly Curve AudioFalloff = new( new System.Collections.Generic.List<Curve.Frame>
	{
		new( 0f,     1f    ),   // at source — 100 %
		new( 0.025f, 0.5f  ),   // ~37 m — 50 %
		new( 0.1f,   0.1f  ),   // ~150 m — 10 %
		new( 0.2f,   0.02f ),   // ~300 m — 2 %
		new( 1f,     0f    ),   // 1500 m — silence
	} );

	private string _lastKnownTrackUrl;
	private string _pendingFetchUrl;

	// ── Seek sync ──────────────────────────────────────────────────────────────
	/// <summary> Target seek position in seconds (set on track change or user seek). </summary>
	public float SeekTarget { get; private set; }
	/// <summary> Game-time (Time.Now) at the moment the seek event was received. Used to compensate for HTTP fetch latency. </summary>
	public float SeekReceivedAt { get; private set; }
	/// <summary> Whether a seek is pending application by RadioAudioSystem. </summary>
	public bool SeekPending { get; private set; }

	public void ClearSeekPending() => SeekPending = false;

	private static void RadioLog( string msg )
	{
		if ( Sandbox.UI.VehicleMusicPanel.IsScDebug ) Log.Info( $"[SC Radio] {msg}" );
	}

	/// <summary> Returns true if the local player is sitting inside this vehicle. </summary>
	public bool IsLocalPlayerInside()
	{
		var localPlayer = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !localPlayer.IsValid() ) return false;

		var chair = Scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == localPlayer );
		if ( !chair.IsValid() ) return false;

		return chair.GameObject.IsDescendant( GameObject );
	}

	/// <summary> Returns true if the caller is authorized to control this radio (sitting in the car or is the owner). </summary>
	private bool IsCallerAuthorized()
	{
		if ( Rpc.Caller == null ) return true; // Host / local call

		var allChairs = Components.GetAll<BaseChair>( FindMode.EverythingInSelfAndDescendants );
		foreach ( var chair in allChairs )
		{
			if ( !chair.IsOccupied ) continue;
			var occupant = chair.GetOccupant();
			if ( occupant.IsValid() && occupant.Network.Owner == Rpc.Caller )
				return true;
		}

		return GameObject.Network.Owner == Rpc.Caller;
	}

	public void OnTrackChanged( string trackUrl, string playlistUrl, string backendApiBase, float currentTime = 0f )
	{
		if ( !IsCallerAuthorized() ) return;
		if ( string.IsNullOrWhiteSpace( trackUrl ) ) return;

		// Защита от дубликатов (дёрганья звука при посадке в машину / открытии UI).
		// Если трек тот же самый, мы не перезапрашиваем его у бекенда с нуля.
		if ( trackUrl == _lastKnownTrackUrl && !string.IsNullOrEmpty( StreamUrl ) )
		{
			RadioLog( $"[VR] OnTrackChanged: IGNORED DUPLICATE | url={trackUrl}" );
			return;
		}

		if ( !string.IsNullOrWhiteSpace( playlistUrl ) )
			CurrentPlaylistUrl = playlistUrl;

		RadioLog( $"[VR] OnTrackChanged: TRACK | url={trackUrl} | startTime={currentTime:F2}s" );
		_lastKnownTrackUrl = trackUrl;

		FetchAndPlayStream( trackUrl, playlistUrl, backendApiBase, currentTime );
	}

	/// <summary> Called when the user scrubs the 2D player. Instead of seeking, we refetch the m3u8 trimmed from the backend. </summary>
	public void OnSeekRequested( float currentTime )
	{
		if ( !IsCallerAuthorized() ) return;
		
		// Компенсируем задержку (ping + backend fetch + S&box buffer)
		var compensatedTime = currentTime + 1.5f;
		
		RadioLog( $"[VR] OnSeekRequested: {currentTime:F2}s - Requesting refetch with startTime={compensatedTime:F2}s" );
		
		// If we know the current track, refetch it with the new startTime
		if ( !string.IsNullOrWhiteSpace( _lastKnownTrackUrl ) )
		{
			// Need to get backendApiBase from somewhere. Assuming it's still available via the active music panel.
			var musicPanel = Scene.GetAllComponents<Sandbox.UI.VehicleMusicPanel>().FirstOrDefault();
			var baseUrl = musicPanel != null ? musicPanel.WebPlayerBaseUrl : "https://f4menu-web-production.up.railway.app";
			
			FetchAndPlayStream( _lastKnownTrackUrl, CurrentPlaylistUrl, baseUrl, compensatedTime );
		}
	}

	public void OnStateChanged( bool isPlaying, float volume )
	{
		if ( !IsCallerAuthorized() ) return;
		RadioLog( $"OnStateChanged: 3D → {(isPlaying ? "playing" : "paused")} vol={volume:F0} | stream={(string.IsNullOrEmpty(StreamUrl) ? "нет" : "есть")}" );
		IsPlaying = isPlaying;
		Volume = System.Math.Clamp( volume, 0f, 100f );
	}

	private async void FetchAndPlayStream( string trackUrl, string playlistUrl, string backendApiBase, float startTime = 0f )
	{
		if ( string.IsNullOrWhiteSpace( trackUrl ) ) return;
		// Only the network owner can write [Sync] properties
		if ( GameObject.Network.Owner != Connection.Local ) return;

		_pendingFetchUrl = trackUrl;
		var urlWithParam = $"{backendApiBase}/api/sc-stream?url={System.Uri.EscapeDataString( trackUrl )}";
		if ( startTime > 0 )
		{
			urlWithParam += $"&startTime={startTime.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
		}
		
		RadioLog( $"FetchAndPlayStream: GET /api/sc-stream | track={trackUrl} | start={startTime:F1}s" );
		try
		{
			var response = await Http.RequestAsync( urlWithParam, "GET" );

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
					
					// Forcing a property change so the system recreation triggers even if URL string is same 
					// (e.g. data: stream with different content but similar start, or just to force a fresh MusicPlayer)
					StreamUrl = "";
					await Task.DelayRealtimeSeconds(0.05f); // Tiny delay to ensure property sync triggers change detector
					
					if ( _pendingFetchUrl == trackUrl )
					{
						StreamUrl = result.StreamUrl;
						IsPlaying = true;
						StreamGeneration++;
					}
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
