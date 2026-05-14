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
	private readonly List<GameObject> _botWaypoints = new();

	/// <summary>
	/// Spawn a Lada 2107 with a race bot sitting in the driver seat.
	/// Usage: botdebug 1 (spawn), botdebug 0 (cleanup)
	/// </summary>
	[ConCmd( "botdebug", ConVarFlags.Server, Help = "Spawn Lada with race bot driver. Usage: botdebug 1 (spawn), botdebug 0 (cleanup). Developer only." )]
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

		var player = Player.FindForConnection( source );
		if ( player is null )
			return;

		var spawnTransform = ComputeBotSpawnFromPlayerLook( player );
		var vehicle = manager.SpawnLadaWithBot( source, spawnTransform );

		if ( vehicle.IsValid() )
			source.SendLog( LogLevel.Info, "botdebug: spawned Lada with race bot driver." );
		else
			source.SendLog( LogLevel.Error, "botdebug: failed to spawn vehicle or bot." );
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

	private VeloxNeoVehicle SpawnLadaWithBot( Connection owner, Transform spawnTransform )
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
		SpawnBotInSeat( driverSeat, owner );

		return vehicle;
	}

	private void SpawnBotInSeat( VeloxNeoVehicle.Seat seat, Connection owner )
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
	[ConCmd( "botwaypoint", ConVarFlags.Server, Help = "Add race bot waypoint. Usage: botwaypoint add | botwaypoint clear. Developer only." )]
	private static void BotWaypointCommand( Connection source, string action = "add" )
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

			default:
				source.SendLog( LogLevel.Warn, "botwaypoint: use 'add' or 'clear'." );
				break;
		}
	}

	private void AddWaypointAtPlayer( Player player )
	{
		if ( !player.IsValid() || !player.Controller.IsValid() )
			return;

		var scene = Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var pos = player.Controller.WorldPosition;
		var index = _botWaypoints.Count;

		var go = new GameObject( true, $"BotWaypoint_{index}" );
		go.WorldPosition = pos;
		go.Tags.Add( RaceBotWaypointTag );
		go.Tags.Add( "removable" );

		var wp = go.Components.Create<RaceBotWaypoint>();
		wp.Index = index;

		go.NetworkSpawn( true, player.Network.Owner );
		_botWaypoints.Add( go );

		Log.Info( $"[RaceBot] Waypoint {index} added at: {pos.x:F0}, {pos.y:F0}, {pos.z:F0}" );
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
