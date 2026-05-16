using Sandbox;
using Sandbox.Network;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

public sealed partial class GameManager : GameObjectSystem<GameManager>, Component.INetworkListener, ISceneStartup
{
	private const string GamePackageIdent = "teamx.xproject";
	private static readonly HashSet<Guid> CloudSpawnLoadsInProgress = new();

	public static string ServerCloudRevision { get; private set; } = "";

	public GameManager( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishUpdate, 0, PropPlacementForbiddenZoneTick, nameof( PropPlacementForbiddenZoneTick ) );
		Listen( Stage.FinishUpdate, 0, TaxiRidePointRuntimeTick, nameof( TaxiRidePointRuntimeTick ) );
		Listen( Stage.FinishUpdate, 0, RaceBotWaypointTrackRuntimeTick, nameof( RaceBotWaypointTrackRuntimeTick ) );
		Listen( Stage.FinishUpdate, 0, TruckJobBoardRuntimeTick, nameof( TruckJobBoardRuntimeTick ) );
		Listen( Stage.FinishUpdate, 0, TruckJobSession.UpdateRuntime, nameof( TruckJobSession.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.SkillChainHud.UpdateRuntime, nameof( Sandbox.UI.SkillChainHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.TruckJobsMiniHud.UpdateRuntime, nameof( Sandbox.UI.TruckJobsMiniHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.TruckJobsFullHud.UpdateRuntime, nameof( Sandbox.UI.TruckJobsFullHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.TruckCargoLoadingHud.UpdateRuntime, nameof( Sandbox.UI.TruckCargoLoadingHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, () => Sandbox.UI.TruckLoadingNavigationHud.UpdateRuntime( Game.ActiveScene ), nameof( Sandbox.UI.TruckLoadingNavigationHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.MapNavigationHud.UpdateRuntime, nameof( Sandbox.UI.MapNavigationHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.TruckJobTimerHud.UpdateRuntime, nameof( Sandbox.UI.TruckJobTimerHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, Sandbox.UI.RaceBotDebugHud.UpdateRuntime, nameof( Sandbox.UI.RaceBotDebugHud.UpdateRuntime ) );
		Listen( Stage.FinishUpdate, 0, UiOffMode.Maintain, nameof( UiOffMode.Maintain ) );
	}

	void ISceneStartup.OnHostInitialize()
	{
		if ( !Networking.IsActive )
		{
			Log.Info( "--- Starting Dedicated Server Lobby ---" );

			var config = new Sandbox.Network.LobbyConfig
			{
				Privacy = Sandbox.Network.LobbyPrivacy.Public,
				MaxPlayers = 128,
				Name = "X-PROJECT | DOWNTOWN RPG",
				DestroyWhenHostLeaves = false,
				AutoSwitchToBestHost = true,
				Hidden = false
			};

			Networking.CreateLobby( config );
			
			Log.Info( $"Lobby created: {config.Name} (Max Players: {config.MaxPlayers})" );

			_ = LogServerVersionStampAfterLobbyAsyncSafe();
		}
	}

	/// <summary>
	/// After lobby exists, wait so the line stays visible in the console, then log the live cloud package revision.
	/// </summary>
	private static async Task LogServerVersionStampAfterLobbyAsyncSafe()
	{
		try
		{
			await GameTask.DelayRealtimeSeconds( 15f );
			var stamp = await FetchCloudRevisionStampAsync();
			if ( string.IsNullOrWhiteSpace( stamp ) )
			{
				Log.Warning( $"Could not resolve cloud revision for {GamePackageIdent}" );
				return;
			}

			ServerCloudRevision = stamp;
			Log.Info( $"ver: {stamp}" );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "LogServerVersionStampAfterLobby failed" );
		}
	}

	private static async Task<string> FetchCloudRevisionStampAsync()
	{
		var package = await Package.FetchAsync( GamePackageIdent, false );
		if ( package?.Revision is null )
			return "";

		return ExtractPackageRevisionValue( package.Revision );
	}

	private static string ExtractPackageRevisionValue( object revision )
	{
		var json = JsonSerializer.Serialize( revision );
		using var doc = JsonDocument.Parse( json );
		var root = doc.RootElement;

		foreach ( var propertyName in new[] { "Changes", "AssetVersionId", "Id", "Number", "Version", "Revision", "Hash" } )
		{
			if ( !root.TryGetProperty( propertyName, out var value ) )
				continue;

			var text = value.ToString().Trim();
			if ( !string.IsNullOrWhiteSpace( text ) )
				return text;
		}

		Log.Warning( $"Could not extract PackageRevision value from JSON: {json}" );
		return "";
	}

	void Component.INetworkListener.OnActive( Connection channel )
	{
		ApplyConnectionPermissions( channel );

		BeginJoinAfterBanCheck( channel );
	}

	public void OnBecameHost()
	{
		if ( !Networking.IsHost )
			return;

		Log.Info( "[HostMigration] Became host, repairing session state" );
		RepairHostStateAfterMigration();
	}

	private void RepairHostStateAfterMigration()
	{
		foreach ( var connection in Connection.All )
		{
			if ( connection is null || !connection.IsActive )
				continue;

			ApplyConnectionPermissions( connection );

			BeginJoinAfterBanCheck( connection );
		}
	}

	private void BeginJoinAfterBanCheck( Connection channel )
	{
		if ( channel is null )
			return;

		var steam64 = (long)channel.SteamId;
		if ( !SteamIdRules.IsUsableSteam64Id( steam64 ) || XAdmin.IsBanImmune( steam64 ) )
		{
			var playerData = PlayerData.For( channel ) ?? CreatePlayerInfo( channel );
			SpawnPlayer( playerData );
			return;
		}

		if ( PlayerBanHttp.TryGetCachedBanStatus( steam64, out var cachedBan ) && cachedBan.Banned )
		{
			channel.Kick( XAdminActions.BuildBanKickReason( cachedBan.Reason, cachedBan.MinutesLeft ?? 0 ) );
			return;
		}

		GameTask.RunInThreadAsync( async () =>
		{
			try
			{
				var status = await PlayerBanHttp.TryGetBanStatusAsync( steam64 );
				await GameTask.MainThread();

				if ( Current is null || channel is null || !channel.IsActive )
					return;
				if ( !Networking.IsHost )
					return;

				if ( status.Banned )
				{
					var kickReason = XAdminActions.BuildBanKickReason( status.Reason, status.MinutesLeft ?? 0 );
					channel.Kick( kickReason );
					return;
				}

				var playerData = PlayerData.For( channel ) ?? CreatePlayerInfo( channel );
				SpawnPlayer( playerData );
			}
			catch ( Exception e )
			{
				Log.Warning( e, "BeginJoinAfterBanCheck failed" );
				await GameTask.MainThread();

				if ( Current is null || channel is null || !channel.IsActive )
					return;
				if ( !Networking.IsHost )
					return;

				var playerData = PlayerData.For( channel ) ?? CreatePlayerInfo( channel );
				SpawnPlayer( playerData );
			}
		} );
	}

	private static void ApplyConnectionPermissions( Connection channel )
	{
		if ( channel is null )
			return;

		// Networking.config does not always apply to Connection on its own; docs recommend setting per-connection.
		var net = ProjectSettings.Networking;
		channel.CanSpawnObjects = net.ClientsCanSpawnObjects;
		channel.CanRefreshObjects = net.ClientsCanRefreshObjects;
		channel.CanDestroyObjects = net.ClientsCanDestroyObjects;
	}

	/// <summary>
	/// Called when someone leaves the server. This will only be called for the host.
	/// </summary>
	void Component.INetworkListener.OnDisconnected( Connection channel )
	{
		DestroyPreviousXCarLadaForOwner( channel, Scene );
		DestroyPreviousXCarKamazForOwner( channel, Scene );

		var player = Scene.GetAll<Player>()
			.FirstOrDefault( x => x.IsValid() && x.Network.Owner == channel );
		var playerData = PlayerData.For( channel );

		if ( player.IsValid() )
		{
			player.GameObject.Destroy();
		}

		if ( playerData.IsValid() )
		{
			playerData.GameObject.Destroy();
		}
	}

	private PlayerData CreatePlayerInfo( Connection channel, GameObject parent = null )
	{
		var go = new GameObject( true, $"PlayerInfo - {channel.DisplayName}" );
		if ( parent.IsValid() ) go.SetParent( parent );

		var data = go.AddComponent<PlayerData>();
		data.SteamId = (long)channel.SteamId;
		data.PlayerId = channel.Id;
		data.DisplayName = channel.DisplayName;
		XAdmin.ApplyDisguiseState( data );

		// Persist playtime + max speed → FileSystem.Data / game_code/all_players.json
		go.AddComponent<UTimeTracker>();
		go.AddComponent<UMaxSpeedTracker>();

		go.NetworkSpawn( null );
		go.Network.SetOwnerTransfer( OwnerTransfer.Fixed );

		_ = data.LoadRatingsAsync();

		return data;
	}

	public void SpawnPlayer( Connection connection ) => SpawnPlayer( PlayerData.For( connection ) ?? CreatePlayerInfo( connection ) );

	public void SpawnPlayer( PlayerData playerData )
	{
		Assert.NotNull( playerData, "PlayerData is null" );
		Assert.True( Networking.IsHost, $"Client tried to SpawnPlayer: {playerData.DisplayName}" );
		XAdmin.ApplyDisguiseState( playerData );

		// does this connection already have a player?
		if ( Scene.GetAll<Player>().Any( x => x.Network.Owner?.Id == playerData.PlayerId ) )
			return;

		// Find a spawn location for this player
		var startLocation = FindSpawnLocation().WithScale( 1 );

		// Spawn this object and make the client the owner
		var playerGo = GameObject.Clone( "prefabs/engine/player.prefab", new CloneConfig { Name = playerData.DisplayName, StartEnabled = false, Transform = startLocation } );

		// Parent the player info to the player object as requested
		if ( playerData.GameObject.IsValid() )
		{
			playerData.GameObject.SetParent( playerGo );
		}

		var player = playerGo.Components.Get<Player>( true );
		player.PlayerData = playerData;

		if ( playerGo.Components.Get<PlayerMaxSpeedRecord>( true ) is null )
			playerGo.AddComponent<PlayerMaxSpeedRecord>();

		var owner = Connection.Find( playerData.PlayerId );
		playerGo.NetworkSpawn( owner );

		IPlayerEvent.PostToGameObject( player.GameObject, x => x.OnSpawned() );
		player.EquipBestWeapon();
	}

	public void SpawnPlayerDelayed( PlayerData playerData )
	{
		GameTask.RunInThreadAsync( async () =>
		{
			try
			{
				await Task.Delay( 4000 );
				await GameTask.MainThread();
				if ( Current is not null && playerData.IsValid() )
					Current.SpawnPlayer( playerData );
			}
			catch ( Exception e )
			{
				Log.Warning( e, "SpawnPlayerDelayed failed" );
			}
		} );
	}

	/// <summary>
	/// In the editor, spawn the player where they're looking
	/// </summary>
	public static Transform EditorSpawnLocation { get; set; }

	/// <summary>
	/// Find the most appropriate place to respawn
	/// </summary>
	Transform FindSpawnLocation()
	{
		//
		// If we have any SpawnPoint components in the scene, then use those
		//
		var spawnPoints = Scene.GetAllComponents<SpawnPoint>().ToArray();

		if ( spawnPoints.Length == 0 )
		{
			if ( Application.IsEditor && !EditorSpawnLocation.Position.IsNearlyZero() )
			{
				return EditorSpawnLocation;
			}

			return Transform.Zero;
		}

		var players = Scene.GetAll<Player>();

		if ( !players.Any() )
		{
			return Random.Shared.FromArray( spawnPoints ).Transform.World;
		}

		//
		// Find spawnpoint furthest away from any players
		// TODO: in the future we may want a different logic, as spawning far away is not necessarily good.
		// But good enough for now and also reduces chances of players from spawning on top of  or inside each other.
		//
		SpawnPoint spawnPointFurthestAway = null;
		float spawnPointFurthestAwayDistanceSqr = float.MinValue;

		foreach ( var spawnPoint in spawnPoints )
		{
			float closestPlayerDistanceToSpawnpointSqr = float.MaxValue;

			foreach ( var player in players )
			{
				float playerDistanceToSpawnPointSqr = (spawnPoint.Transform.World.Position - player.Transform.World.Position).LengthSquared;

				if ( playerDistanceToSpawnPointSqr < closestPlayerDistanceToSpawnpointSqr )
				{
					closestPlayerDistanceToSpawnpointSqr = playerDistanceToSpawnPointSqr;
				}
			}

			if ( closestPlayerDistanceToSpawnpointSqr > spawnPointFurthestAwayDistanceSqr )
			{
				spawnPointFurthestAwayDistanceSqr = closestPlayerDistanceToSpawnpointSqr;
				spawnPointFurthestAway = spawnPoint;
			}
		}

		return spawnPointFurthestAway.WorldTransform;
	}

	[Rpc.Broadcast]
	private static void SendMessage( string msg )
	{
		Log.Info( msg );
	}

	/// <summary>
	/// Called on the host when a played is killed
	/// </summary>
	public void OnDeath( Player player, DamageInfo dmg )
	{
		Assert.True( Networking.IsHost );

		Assert.True( player.IsValid(), "Player invalid" );
		Assert.True( player.PlayerData.IsValid(), $"{player.GameObject.Name}'s PlayerData invalid" );

		player.PlayerData.Deaths++; // Increment deaths for everyone, even environmental damage

		var weapon = dmg.Weapon;
		var attacker = dmg.Attacker?.GetComponent<Player>();

		if ( !dmg.Attacker.IsValid() || !attacker.IsValid() )
		{
			return;
		}

		var isSuicide = attacker == player;

		if ( attacker.IsValid() && !isSuicide )
		{
			Assert.True( weapon.IsValid(), $"Weapon invalid. (Attacker: {attacker.DisplayName}, Victim: {player.DisplayName})" );

			attacker.PlayerData.Kills++;
			attacker.PlayerData.AddStat( $"kills" );

			if ( weapon.IsValid() )
			{
				attacker.PlayerData.AddStat( $"kills.{weapon.Name}" );
			}
		}

		var w = weapon.IsValid() ? weapon.GetComponentInChildren<IKillIcon>() : null;
		Scene.RunEvent<Feed>( x => x.NotifyDeath( player.PlayerData, attacker.PlayerData, w?.DisplayIcon, dmg.Tags ) );

		var attackerName = attacker.IsValid() ? attacker.DisplayName : dmg.Attacker?.Name;
		if ( string.IsNullOrEmpty( attackerName ) )
		{
			SendMessage( $"{player.DisplayName} died (tags: {dmg.Tags})" );
		}
		else if ( weapon.IsValid() )
		{
			SendMessage( $"{attackerName} killed {(isSuicide ? "self" : player.DisplayName)} with {weapon.Name} (tags: {dmg.Tags})" );
		}
		else
		{
			SendMessage( $"{attackerName} killed {(isSuicide ? "self" : player.DisplayName)} (tags: {dmg.Tags})" );
		}
	}

	[ConCmd( "spawn" )]
	private static void SpawnCommand( string path_or_ident )
	{
		Spawn( path_or_ident );
	}

	public static void Spawn( string path_or_ident )
	{
		if ( Connection.Local is not null )
		{
			var data = new Dictionary<string, object>();
			data["ident"] = path_or_ident;
			Sandbox.Services.Stats.Increment( "spawn", 1, data );

			Sound.Play( "sounds/ui/ui.spawn.sound" );
		}

		SpawnOnHost( path_or_ident );
	}

	/// <summary>
	/// Cloud/model spawn: only the host resolves packages and spawns.
	/// </summary>
	[Rpc.Host]
	private static async void SpawnOnHost( string path_or_ident )
	{
		if ( !Networking.IsHost )
			return;

		var spawner = Rpc.Caller;
		var player = Player.FindForConnection( spawner );
		if ( player is null )
			return;

		if ( !Ownable.CanSpawnMore( spawner, Current?.Scene ?? Game.ActiveScene ) )
		{
			Ownable.SendSpawnLimitWarning( spawner );
			return;
		}

		// store off their eye transform
		var eyes = player.EyeTransform;

		var trace = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * 200 )
			.IgnoreGameObject( player.GameObject )
			.WithoutTags( "player" )
			.Run();


		var up = trace.Normal;
		var backward = -eyes.Forward;

		var right = Vector3.Cross( up, backward ).Normal;
		var forward = Vector3.Cross( right, up ).Normal;
		var facingAngle = Rotation.LookAt( forward, up );

		var spawnTransform = new Transform( trace.EndPosition, facingAngle );

		using var spawnInfo = new SpawnConfig();
		spawnInfo.Location = new Transform( trace.EndPosition, facingAngle );
		spawnInfo.Path = path_or_ident;
		spawnInfo.SpawnerConnection = spawner;

		if ( IsForbiddenPlacementPosition( spawnTransform.Position, Current?.Scene ?? Game.ActiveScene, out var initialForbiddenDistance ) )
		{
			Ownable.SendPropPlacementZoneNotice( spawner );
			DebugDegriefSpawnBlocked( "before-load", path_or_ident, spawner, spawnTransform.Position, initialForbiddenDistance );
			return;
		}

		// we're a model
		if ( await FindModelPath( spawnInfo ) is Model model )
		{
			SpawnModel( model, spawnTransform, player, spawner );
			return;
		}

		if ( spawnInfo.CloudLoadLimitRejected )
			return;

		// we're a model
		if ( await FindEntityPath( spawnInfo ) is ScriptedEntity entity )
		{
			if ( !XAdmin.IsDeveloper( spawner ) )
			{
				spawner.SendLog( LogLevel.Warn, "Entity spawning is only available to developers." );
				return;
			}

			SpawnEntity( entity, spawnTransform, player, spawner );
			return;
		}

		Log.Warning( $"Couldn't resolve '{path_or_ident}'" );

	}

	class SpawnConfig : IDisposable
	{
		public SpawningProgress Placeholder;
		public Transform Location;
		public string Path;
		public Connection SpawnerConnection;
		public bool CloudLoadLimitRejected;

		public void Dispose()
		{
			Placeholder?.GameObject?.Destroy();
		}

		public void CreatePlaceholder()
		{
			if ( Placeholder is not null )
				return;

			const string placeholderPath = "prefabs/engine/spawn-progress.prefab";

			var go = GameObject.Clone( placeholderPath );
			go.WorldTransform = Location.WithScale( 1 );

			go.NetworkSpawn( true, SpawnerConnection );
			Placeholder = go.GetComponent<SpawningProgress>();
		}

		internal void UpdatePlaceholder( Package package )
		{
			var mins = package.GetMeta<Vector3>( "RenderMins", -1 );
			var maxs = package.GetMeta<Vector3>( "RenderMaxs", -1 );

			Placeholder.SpawnBounds = new BBox( mins, maxs );
		}
	}

	static async Task<Model> FindModelPath( SpawnConfig spawn )
	{
		if ( spawn.Path.EndsWith( ".sent" ) || spawn.Path.EndsWith( ".prefab" ) )
			return null;

		if ( spawn.Path.EndsWith( ".vmdl" ) )
		{
			var se = await ResourceLibrary.LoadAsync<Model>( spawn.Path );
			if ( se is not null ) return se;
		}

		Package package = default;

		var shouldLimitCloudLoad = !XAdmin.IsDeveloper( spawn.SpawnerConnection );
		if ( shouldLimitCloudLoad && !TryBeginCloudSpawnLoad( spawn ) )
			return null;

		// Already downloaded, cool
		if ( Package.TryGetCached( spawn.Path, out package, false ) )
		{
			try
			{
				return await Cloud.Load<Model>( spawn.Path );
			}
			finally
			{
				if ( shouldLimitCloudLoad )
					EndCloudSpawnLoad( spawn );
			}
		}

		try
		{
			spawn.CreatePlaceholder();

			package = await Package.FetchAsync( spawn.Path, false );
			if ( package is null || package.TypeName != "model" )
				return null;

			spawn.UpdatePlaceholder( package );

			return await Cloud.Load<Model>( spawn.Path );
		}
		finally
		{
			if ( shouldLimitCloudLoad )
				EndCloudSpawnLoad( spawn );
		}
	}

	static async Task<ScriptedEntity> FindEntityPath( SpawnConfig spawn )
	{
		var se = await ResourceLibrary.LoadAsync<ScriptedEntity>( spawn.Path );
		if ( se is not null ) return se;

		Package package = default;

		var shouldLimitCloudLoad = !XAdmin.IsDeveloper( spawn.SpawnerConnection );
		if ( shouldLimitCloudLoad && !TryBeginCloudSpawnLoad( spawn ) )
			return null;

		// Already downloaded, cool
		if ( Package.TryGetCached( spawn.Path, out package, false ) )
		{
			try
			{
				return await Cloud.Load<ScriptedEntity>( spawn.Path, true );
			}
			finally
			{
				if ( shouldLimitCloudLoad )
					EndCloudSpawnLoad( spawn );
			}
		}

		try
		{
			spawn.CreatePlaceholder();

			package = await Package.FetchAsync( spawn.Path, false );
			if ( package is null || package.TypeName != "sent" )
				return null;

			spawn.UpdatePlaceholder( package );

			return await Cloud.Load<ScriptedEntity>( spawn.Path, true );
		}
		finally
		{
			if ( shouldLimitCloudLoad )
				EndCloudSpawnLoad( spawn );
		}
	}

	private static bool TryBeginCloudSpawnLoad( SpawnConfig spawn )
	{
		var spawner = spawn.SpawnerConnection;
		if ( spawner is null )
			return false;

		if ( XAdmin.IsDeveloper( spawner ) )
			return true;

		if ( CloudSpawnLoadsInProgress.Add( spawner.Id ) )
			return true;

		spawn.CloudLoadLimitRejected = true;
		Ownable.SendCloudSpawnLimitWarning( spawner );
		return false;
	}

	private static void EndCloudSpawnLoad( SpawnConfig spawn )
	{
		var spawner = spawn.SpawnerConnection;
		if ( spawner is null || XAdmin.IsDeveloper( spawner ) )
			return;

		CloudSpawnLoadsInProgress.Remove( spawner.Id );
	}


	private static void SpawnModel( Model model, Transform spawnTransform, Player player, Connection spawner )
	{
		if ( !Ownable.CanSpawnMore( spawner, Current?.Scene ?? Game.ActiveScene ) )
		{
			Ownable.SendSpawnLimitWarning( spawner );
			return;
		}

		Log.Info( $"[{player}] Spawning Model {model.Name}" );

		var depth = -model.Bounds.Mins.z;

		spawnTransform.Position += spawnTransform.Up * depth;
		if ( IsForbiddenPlacementPosition( spawnTransform.Position, Current?.Scene ?? Game.ActiveScene, out var forbiddenDistance ) )
		{
			Ownable.SendPropPlacementZoneNotice( spawner );
			DebugDegriefSpawnBlocked( "model-final", model.Name, spawner, spawnTransform.Position, forbiddenDistance );
			return;
		}

		var go = new GameObject( false, "prop" );
		go.Tags.Add( "removable" );
		go.WorldTransform = spawnTransform;

		var prop = go.AddComponent<Prop>();
		prop.Model = model;

		if ( (model.Physics?.Parts?.Count ?? 0) == 0 )
		{
			Log.Info( "No physics - adding a cube" );

			var collider = go.AddComponent<BoxCollider>();
			collider.Scale = model.Bounds.Size;
			collider.Center = model.Bounds.Center;


			go.AddComponent<Rigidbody>();
		}

		Ownable.Set( go, spawner );
		go.NetworkSpawn( true, spawner );

		var undo = player.Undo.Create();
		undo.Name = "Spawn Model";
		undo.Add( go );

		var modelName = model.Name?.ToLowerInvariant() ?? "";
		if ( modelName.Contains( "ragdoll" ) )
		{
			Sandbox.Services.Stats.Increment( "ragdolls_spawned", 1 );
		}
		else
		{
			Sandbox.Services.Stats.Increment( "props_spawned", 1 );
		}
	}

	private static void SpawnEntity( ScriptedEntity entity, Transform spawnTransform, Player player, Connection spawner )
	{
		if ( !Ownable.CanSpawnMore( spawner, Current?.Scene ?? Game.ActiveScene ) )
		{
			Ownable.SendSpawnLimitWarning( spawner );
			return;
		}

		Log.Info( $"[{player}] Spawning Entity {entity.Title}" );

		var prefabFile = entity.Prefab;
		//var bounds = prefabFile.GetScene().GetLocalBounds();
		var bounds = SceneUtility.GetPrefabScene( prefabFile ).GetLocalBounds();

		var depth = -bounds.Mins.z;
		spawnTransform.Position += spawnTransform.Up * depth;
		if ( IsForbiddenPlacementPosition( spawnTransform.Position, Current?.Scene ?? Game.ActiveScene, out var forbiddenDistance ) )
		{
			Ownable.SendPropPlacementZoneNotice( spawner );
			DebugDegriefSpawnBlocked( "entity-final", entity.Title, spawner, spawnTransform.Position, forbiddenDistance );
			return;
		}

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, spawner );
		go.NetworkSpawn( true, spawner );

		var undo = player.Undo.Create();
		undo.Name = $"Spawn {entity.Title}";
		undo.Add( go );

	}

	[Rpc.Host]
	public static void CleanupMySpawned()
	{
		if ( !Networking.IsHost )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		foreach ( var go in scene.FindAllWithTag( "removable" ) )
		{
			if ( !go.Network.Active )
				continue;

			if ( go.Tags.Contains( XCarLadaTag ) || go.Tags.Contains( XCarKamazTag ) )
				continue;

			if ( !IsRemovableMine( go, caller ) )
				continue;

			go.Destroy();
		}

		CleanupToolConstraintsInScene( scene, caller );
	}

	/// <summary>
	/// Prefer <see cref="GameObject.NetworkAccessor.Owner"/> (set via <c>NetworkSpawn( _, connection )</c>).
	/// Fallback: <see cref="GameObject.NetworkAccessor.CreatorId"/> for older spawns.
	/// </summary>
	private static bool IsRemovableMine( GameObject go, Connection caller )
	{
		var net = go.Network;
		if ( net.Owner is { } owner && owner.Id == caller.Id )
			return true;
		if ( net.CreatorId == caller.Id )
			return true;
		return false;
	}

	[Rpc.Host]
	public static void CleanupAllSpawned()
	{
		if ( !Networking.IsHost )
			return;

		if ( !XAdmin.IsSuperAdmin( Rpc.Caller ) )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		foreach ( var go in scene.FindAllWithTag( "removable" ) )
		{
			if ( !go.Network.Active )
				continue;

			if ( go.Tags.Contains( XCarLadaTag ) )
				continue;

			go.Destroy();
		}

		CleanupToolConstraintsInScene( scene, restrictToOwner: null );
	}

	/// <param name="restrictToOwner">If set, only destroys constraints owned by this connection (via <see cref="Ownable"/>).</param>
	private static void CleanupToolConstraintsInScene( Scene scene, Connection restrictToOwner )
	{
		foreach ( var go in scene.FindAllWithTag( Ownable.ToolConstraintTag ) )
		{
			if ( !go.Network.Active )
				continue;

			if ( go.Tags.Contains( XCarLadaTag ) )
				continue;

			if ( restrictToOwner is not null )
			{
				var ownable = go.Components.Get<Ownable>();
				if ( ownable is null || !ownable.IsValid() )
					continue;

				if ( ownable.Owner?.Id != restrictToOwner.Id )
					continue;
			}

			go.Destroy();
		}
	}

	/// <summary>
	/// Change a property, remotely
	/// </summary>
	[Rpc.Host]
	public static void ChangeProperty( Component c, string propertyName, object value )
	{
		if ( !c.IsValid() ) return;

		var tl = TypeLibrary.GetType( c.GetType() );
		if ( tl is null ) return;

		var prop = tl.GetProperty( propertyName );
		if ( prop is null ) return;

		prop.SetValue( c, value );

		// Broadcast the change to everyone

		// BUG - this is optimal I think, but doesn't work??
		// c.GameObject.Network.Refresh( c );

		c.GameObject.Network?.Refresh();
	}
}
