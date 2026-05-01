using Sandbox;
using Sandbox.UI;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Server-side bridge between the Telegram control bot and in-game restart notices.
/// Does not need a scene object: GameObjectSystem is created for the scene.
/// </summary>
public sealed class ServerUpdateAnnouncer : GameObjectSystem<ServerUpdateAnnouncer>
{
	private const string StatusUrl = "http://localhost:8080/update-status";
	private const string PlayerStatusUrl = "http://localhost:8080/player-status";
	private const float PollIntervalSeconds = 2f;
	private const float PlayerStatusPostIntervalSeconds = 5f;

	private RealTimeSince _timeSincePoll;
	private RealTimeSince _timeSincePlayerStatusPost;
	private bool _pollInFlight;
	private bool _playerStatusPostInFlight;
	private int _lastAnnouncementId;

	public ServerUpdateAnnouncer( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishUpdate, 10, Tick, nameof( ServerUpdateAnnouncer ) );
		_timeSincePoll = PollIntervalSeconds;
	}

	private void Tick()
	{
		if ( Scene.IsEditor || !Networking.IsHost )
			return;

		if ( !Scene.GetAll<Chat>().Any() )
			return;

		if ( !_playerStatusPostInFlight && _timeSincePlayerStatusPost >= PlayerStatusPostIntervalSeconds )
		{
			_timeSincePlayerStatusPost = 0;
			_ = PostPlayerStatusAsync();
		}

		if ( _pollInFlight || _timeSincePoll < PollIntervalSeconds )
			return;

		_timeSincePoll = 0;
		_ = PollAsync();
	}

	private async Task PostPlayerStatusAsync()
	{
		_playerStatusPostInFlight = true;

		try
		{
			var payload = new PlayerStatusPayload
			{
				ServerTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
				ServerVersion = GameManager.ServerCloudRevision,
				Players = Connection.All
					.Where( x => x is not null && x.IsActive )
					.Select( x => new PlayerStatusPlayerDto
					{
						Id = x.Id.ToString(),
						SteamId = (long)x.SteamId,
						Name = x.DisplayName ?? "",
						Ping = x.Ping
					} )
					.ToList()
			};

			var body = JsonSerializer.Serialize( payload );
			using var content = new StringContent( body, System.Text.Encoding.UTF8, "application/json" );
			await Http.RequestAsync( PlayerStatusUrl, "POST", content );
		}
		catch ( OperationCanceledException )
		{
		}
		catch ( Exception e )
		{
			Log.Warning( e, "Player-status POST to control bot failed" );
		}
		finally
		{
			_playerStatusPostInFlight = false;
		}
	}

	private async Task PollAsync()
	{
		_pollInFlight = true;

		try
		{
			var json = await Http.RequestStringAsync( StatusUrl );
			var status = JsonSerializer.Deserialize<UpdateStatusDto>( json, new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			} );

			if ( status is null )
				return;

			if ( !status.Pending )
				return;

			if ( status.AnnouncementId <= 0 || status.AnnouncementId == _lastAnnouncementId )
				return;

			if ( string.IsNullOrWhiteSpace( status.Message ) )
			{
				Log.Warning( $"Pending server update announcement {status.AnnouncementId} has empty message" );
				return;
			}

			await GameTask.MainThread();
			BroadcastSystemNotice( status.Message, status.AnnouncementId );
			_lastAnnouncementId = status.AnnouncementId;
		}
		catch ( OperationCanceledException )
		{
		}
		catch ( Exception e )
		{
			Log.Warning( e, "Update-status poll to control bot failed" );
		}
		finally
		{
			_pollInFlight = false;
		}
	}

	private void BroadcastSystemNotice( string message, int announcementId )
	{
		var chat = Scene.GetAll<Chat>().FirstOrDefault();
		if ( chat is null )
		{
			Log.Warning( $"Server update notice (announcement_id={announcementId}) skipped: Chat missing in scene '{Scene.Name}'" );
			return;
		}

		chat.AddSystemNotice( message );
	}

	private sealed class UpdateStatusDto
	{
		public bool Pending { get; set; }

		[JsonPropertyName( "announcement_id" )]
		public int AnnouncementId { get; set; }

		public string Message { get; set; } = "";
	}

	private sealed class PlayerStatusPayload
	{
		[JsonPropertyName( "server_time" )]
		public long ServerTime { get; set; }

		[JsonPropertyName( "server_version" )]
		public string ServerVersion { get; set; } = "";

		[JsonPropertyName( "players" )]
		public List<PlayerStatusPlayerDto> Players { get; set; } = new();
	}

	private sealed class PlayerStatusPlayerDto
	{
		[JsonPropertyName( "id" )]
		public string Id { get; set; } = "";

		[JsonPropertyName( "steam_id" )]
		public long SteamId { get; set; }

		[JsonPropertyName( "name" )]
		public string Name { get; set; } = "";

		[JsonPropertyName( "ping" )]
		public float Ping { get; set; }
	}
}
