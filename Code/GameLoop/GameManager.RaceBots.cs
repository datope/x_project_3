using Sandbox;
using Sandbox.Network;
using Sandbox.Npcs;
using VeloxNeo;
using VeloxNeo.Driving;

/// <summary>
/// Race bot debug commands and spawning.
/// </summary>
public sealed partial class GameManager
{
	private const string RaceBotTag = "race_bot";
	private const string RaceBotVehicleTag = "race_bot_vehicle";
	private const string RaceBotWaypointTag = "race_bot_waypoint";
	private const float RaceBotWaypointTrackPollInterval = 0.15f;
	private const float RaceBotWaypointTrackMinSpacing = 157.48f;
	private readonly List<GameObject> _botWaypoints = new();
	private Connection _raceBotWaypointTrackOwner;
	private Vector3 _raceBotWaypointTrackLastPosition;
	private float _raceBotWaypointTrackPollAccumulator;
	private bool _raceBotWaypointTrackActive;

	/// <summary>
	/// Spawn/toggle race bot debug.
	/// Usage: botdebug 1 (spawn with points), botdebug 2 (toggle obstacle rays), botdebug 3 (toggle arcs), botdebug 4 (toggle slope crawler)
	/// </summary>
	[ConCmd( "botdebug", ConVarFlags.Server, Help = "Race bot debug. 0 cleanup, 1 spawn with points, 2 rays, 3 arcs, 4 slope crawler. Developer only." )]
	private static void BotDebugCommand( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( !Networking.IsHost )
			return;

		var manager = Current;
		if ( manager is null )
			return;

		if ( state == 0 )
		{
			manager.CleanupRaceBots();
			source.SendLog( LogLevel.Info, "botdebug: cleaned up all race bots." );
			return;
		}

		if ( state is >= 2 and <= 4 && manager.TryToggleRaceBotDebugFlag( state, out var enabled ) )
		{
			source.SendLog( LogLevel.Info, $"botdebug: {DebugFlagName( state )} {(enabled ? "on" : "off")}." );
			return;
		}

		if ( state is >= 2 and <= 4 )
		{
			source.SendLog( LogLevel.Info, "botdebug: no race bots to toggle." );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( player is null )
			return;

		var spawnTransform = ComputeBotSpawnFromPlayerLook( player );
		var vehicle = manager.SpawnLadaWithBot( source, spawnTransform, RaceBotController.DebugDrawPoints );

		if ( vehicle.IsValid() )
			source.SendLog( LogLevel.Info, "botdebug: spawned Lada with race bot driver." );
		else
			source.SendLog( LogLevel.Error, "botdebug: failed to spawn vehicle or bot." );
	}

	private bool TryToggleRaceBotDebugFlag( int state, out bool enabled )
	{
		enabled = false;
		var flag = DebugFlagForBotDebugState( state );
		if ( flag == 0 )
			return false;

		var controllers = (Scene ?? Game.ActiveScene)?.GetAllComponents<RaceBotController>()
			.Where( c => c.IsValid() )
			.ToList();
		if ( controllers is null || controllers.Count == 0 )
			return false;

		enabled = controllers.Any( c => (c.DebugDrawMode & flag) == 0 );
		foreach ( var controller in controllers )
		{
			controller.DebugDrawMode = enabled
				? controller.DebugDrawMode | flag
				: controller.DebugDrawMode & ~flag;
		}

		return true;
	}

	private static int DebugFlagForBotDebugState( int state )
	{
		return state switch
		{
			1 => RaceBotController.DebugDrawPoints,
			2 => RaceBotController.DebugDrawRays,
			3 => RaceBotController.DebugDrawArcs,
			4 => RaceBotController.DebugDrawSlope,
			_ => 0
		};
	}

	private static string DebugFlagName( int state )
	{
		return state switch
		{
			1 => "points",
			2 => "raycasts",
			3 => "turn arcs",
			4 => "slope crawler",
			_ => "unknown"
		};
	}

	private static Transform ComputeBotSpawnFromPlayerLook( Player player )
	{
		var eyes = player.EyeTransform;
		var trace = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * 512f )
			.IgnoreGameObject( player.GameObject )
			.WithoutTags( "player" )
			.Run();

		var up = trace.Normal;
		var backward = -eyes.Forward;
		var right = Vector3.Cross( up, backward ).Normal;
		var forward = Vector3.Cross( right, up ).Normal;
		var facingAngle = Rotation.LookAt( forward, up );
		return new Transform( trace.EndPosition, facingAngle );
	}

	private VeloxNeoVehicle SpawnLadaWithBot( Connection owner, Transform spawnTransform, int debugMode = 1 )
	{
		var scene = Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return null;

		// Load prefab
		const string prefabPath = "entities/vehicles/lada2107.prefab";
		var prefabFile = ResourceLibrary.Get<PrefabFile>( prefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"botdebug: could not load prefab '{prefabPath}'" );
			return null;
		}

		// Apply ground offset
		var prefabScene = SceneUtility.GetPrefabScene( prefabFile );
		var bounds = prefabScene.GetLocalBounds();
		var depth = -bounds.Mins.z;
		spawnTransform.Position += spawnTransform.Up * depth;

		// Spawn vehicle
		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.Tags.Add( RaceBotVehicleTag );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, owner );
		go.NetworkSpawn( true, owner );

		// Get vehicle component
		var vehicle = go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
		if ( !vehicle.IsValid() )
		{
			Log.Warning( "botdebug: spawned vehicle has no VeloxNeoVehicle component" );
			return null;
		}

		// Ensure seats are populated
		if ( vehicle.Seats is null || vehicle.Seats.Count == 0 )
			vehicle.Seats = vehicle.Components.GetAll<VeloxNeoVehicle.Seat>( FindMode.EverythingInSelfAndDescendants ).ToList();

		// Find driver seat
		var driverSeat = vehicle.Seats.FirstOrDefault( s => s.IsValid() && s.IsDriver );
		if ( !driverSeat.IsValid() )
			driverSeat = vehicle.Seats.FirstOrDefault( s => s.IsValid() );

		if ( !driverSeat.IsValid() )
		{
			Log.Warning( "botdebug: vehicle has no seats" );
			return vehicle;
		}

		// Spawn and seat the bot
		SpawnBotInSeat( driverSeat, owner, debugMode );

		return vehicle;
	}

	private void SpawnBotInSeat( VeloxNeoVehicle.Seat seat, Connection owner, int debugMode = 1 )
	{
		if ( !seat.IsValid() )
			return;

		var vehicle = seat.Vehicle;
		if ( !vehicle.IsValid() )
			return;

		// Spawn bot
		var botGo = new GameObject( true, "RaceBot" );
		botGo.Tags.Add( "npc" );
		botGo.Tags.Add( RaceBotTag );
		botGo.WorldPosition = seat.WorldPosition;
		botGo.WorldRotation = seat.WorldRotation;

		var bot = botGo.Components.Create<RaceBotNpc>();
		bot.Configure();

		// Parent to seat and apply seated position
		botGo.NetworkSpawn( true, owner );
		bot.SitInVehicle( vehicle, seat );

		// Add AI controller to vehicle
		var controller = vehicle.Components.Get<RaceBotController>( FindMode.EverythingInSelfAndDescendants );
		if ( !controller.IsValid() )
		{
			controller = vehicle.Components.Create<RaceBotController>();
		}
		controller.DebugDrawMode = debugMode;

		// Start driving if waypoints exist
		controller.StartDriving();
	}

	private void CleanupRaceBots()
	{
		var scene = Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		// Destroy all race bot NPCs
		foreach ( var bot in scene.GetAllComponents<RaceBotNpc>().ToArray() )
		{
			if ( bot.IsValid() && bot.GameObject.IsValid() )
				bot.GameObject.Destroy();
		}

		// Destroy all race bot vehicles
		foreach ( var go in scene.FindAllWithTag( RaceBotVehicleTag ).ToArray() )
		{
			if ( go.IsValid() && go.Network.Active )
			{
				// Eject occupants before destroying
				var vehicle = go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
				if ( vehicle.IsValid() )
				{
					foreach ( var seat in vehicle.Seats )
					{
						if ( seat.IsValid() && seat.IsOccupied )
						{
							var occupant = seat.GetOccupant();
							if ( occupant.IsValid() )
								seat.Eject( occupant );
						}
					}
				}
				go.Destroy();
			}
		}
	}

	// ============================================
	// WAYPOINT COMMANDS
	// ============================================

	/// <summary>
	/// Add a waypoint at your current position.
	/// Usage: botwaypoint add
	/// </summary>
	[ConCmd( "botwaypoint", ConVarFlags.Server, Help = "Race bot waypoint tools. Usage: botwaypoint add | clear | track start | track stop | track clear. Developer only." )]
	private static void BotWaypointCommand( Connection source, string action = "add", string mode = "" )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( !Networking.IsHost )
			return;

		var manager = Current;
		if ( manager is null )
			return;

		var player = Player.FindForConnection( source );
		if ( player is null )
			return;

		switch ( action.ToLower() )
		{
			case "add":
				manager.AddWaypointAtPlayer( player );
				source.SendLog( LogLevel.Info, $"botwaypoint: added waypoint #{manager._botWaypoints.Count}." );
				break;

			case "clear":
				manager.ClearWaypoints();
				source.SendLog( LogLevel.Info, "botwaypoint: cleared all waypoints." );
				break;

			case "track":
				manager.HandleWaypointTrackCommand( source, player, mode );
				break;

			default:
				source.SendLog( LogLevel.Warn, "botwaypoint: use 'add', 'clear', 'track start', 'track stop' or 'track clear'." );
				break;
		}
	}

	private void HandleWaypointTrackCommand( Connection source, Player player, string mode )
	{
		switch ( mode.ToLower() )
		{
			case "start":
				StartWaypointTrack( source, player );
				break;

			case "stop":
				StopWaypointTrack();
				source.SendLog( LogLevel.Info, $"botwaypoint track: stopped with {_botWaypoints.Count} waypoints." );
				break;

			case "clear":
				StopWaypointTrack();
				ClearWaypoints();
				source.SendLog( LogLevel.Info, "botwaypoint track: stopped and cleared." );
				break;

			default:
				source.SendLog( LogLevel.Warn, "botwaypoint track: use 'start', 'stop' or 'clear'." );
				break;
		}
	}

	private void StartWaypointTrack( Connection source, Player player )
	{
		if ( !TryGetWaypointTrackPosition( player, out var pos ) )
		{
			source.SendLog( LogLevel.Warn, "botwaypoint track: no valid player or vehicle position." );
			return;
		}

		ClearWaypoints();
		_raceBotWaypointTrackOwner = source;
		_raceBotWaypointTrackActive = true;
		_raceBotWaypointTrackPollAccumulator = 0f;
		_raceBotWaypointTrackLastPosition = pos;
		AddWaypointAtPosition( pos, source );
		source.SendLog( LogLevel.Info, "botwaypoint track: started. Drive the route, then use 'botwaypoint track stop'." );
	}

	private void StopWaypointTrack()
	{
		_raceBotWaypointTrackActive = false;
		_raceBotWaypointTrackOwner = null;
		_raceBotWaypointTrackPollAccumulator = 0f;
	}

	private void RaceBotWaypointTrackRuntimeTick()
	{
		if ( !_raceBotWaypointTrackActive || !Networking.IsHost )
			return;

		_raceBotWaypointTrackPollAccumulator += Time.Delta;
		if ( _raceBotWaypointTrackPollAccumulator < RaceBotWaypointTrackPollInterval )
			return;

		_raceBotWaypointTrackPollAccumulator = 0f;

		var owner = _raceBotWaypointTrackOwner;
		if ( owner is null || !owner.IsActive )
		{
			StopWaypointTrack();
			return;
		}

		var player = Player.FindForConnection( owner );
		if ( player is null || !TryGetWaypointTrackPosition( player, out var pos ) )
		{
			StopWaypointTrack();
			return;
		}

		var distance = (pos - _raceBotWaypointTrackLastPosition).WithZ( 0 ).Length;
		if ( distance < RaceBotWaypointTrackMinSpacing )
			return;

		_raceBotWaypointTrackLastPosition = pos;
		AddWaypointAtPosition( pos, owner );
	}

	private void AddWaypointAtPlayer( Player player )
	{
		if ( !TryGetWaypointTrackPosition( player, out var pos ) )
			return;

		AddWaypointAtPosition( pos, player.Network.Owner );
	}

	private void AddWaypointAtPosition( Vector3 pos, Connection owner )
	{
		var scene = Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var index = _botWaypoints.Count;

		var go = new GameObject( true, $"BotWaypoint_{index}" );
		go.WorldPosition = pos;
		go.Tags.Add( RaceBotWaypointTag );
		go.Tags.Add( "removable" );

		var wp = go.Components.Create<RaceBotWaypoint>();
		wp.Index = index;

		go.NetworkSpawn( true, owner );
		_botWaypoints.Add( go );

		Log.Info( $"[RaceBot] Waypoint {index} added at: {pos.x:F0}, {pos.y:F0}, {pos.z:F0}" );
	}

	private bool TryGetWaypointTrackPosition( Player player, out Vector3 pos )
	{
		pos = default;
		if ( !player.IsValid() || !player.Controller.IsValid() )
			return false;

		var chair = player.Scene.GetAll<BaseChair>()
			.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == player.Controller );
		if ( chair.IsValid() )
		{
			var vehicle = chair.GameObject.Root.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
			if ( vehicle.IsValid() )
			{
				pos = vehicle.WorldPosition;
				return true;
			}

			pos = chair.GameObject.Root.WorldPosition;
			return true;
		}

		pos = player.Controller.WorldPosition;
		return true;
	}

	private void ClearWaypoints()
	{
		foreach ( var wp in _botWaypoints.ToArray() )
		{
			if ( wp.IsValid() )
				wp.Destroy();
		}
		_botWaypoints.Clear();
	}
}
