using Sandbox;
using Sandbox.UI;
using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Server-side bridge between the Telegram control bot and in-game system chat.
/// Does not need a scene object: GameObjectSystem is created for the scene.
/// </summary>
public sealed class ServerUpdateAnnouncer : GameObjectSystem<ServerUpdateAnnouncer>
{
	private const string StatusUrl = "http://localhost:8080/update-status";
	private const float PollIntervalSeconds = 2f;

	private RealTimeSince _timeSincePoll;
	private bool _pollInFlight;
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

		if ( _pollInFlight || _timeSincePoll < PollIntervalSeconds )
			return;

		_timeSincePoll = 0;
		_ = PollAsync();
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

			if ( status is null || !status.Pending )
				return;

			if ( status.AnnouncementId <= 0 || status.AnnouncementId == _lastAnnouncementId )
				return;

			if ( string.IsNullOrWhiteSpace( status.Message ) )
				return;

			await GameTask.MainThread();
			BroadcastSystemMessage( status.Message );
			_lastAnnouncementId = status.AnnouncementId;
		}
		catch ( OperationCanceledException )
		{
		}
		catch ( Exception e )
		{
			Log.Warning( e, "ServerUpdateAnnouncer poll failed" );
		}
		finally
		{
			_pollInFlight = false;
		}
	}

	private static void BroadcastSystemMessage( string message )
	{
		var chat = Game.ActiveScene?.GetAll<Chat>().FirstOrDefault();
		chat?.AddSystemText( message );
	}

	private sealed class UpdateStatusDto
	{
		public bool Pending { get; set; }

		[JsonPropertyName( "announcement_id" )]
		public int AnnouncementId { get; set; }

		public string Message { get; set; } = "";
	}
}
