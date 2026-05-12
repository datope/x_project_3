using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;
using VeloxNeo.Driving;
using VeloxNeo.Vehicles.Kamaz;

/// <summary>
/// Dev console commands for testing truck cargo mechanics.
/// truckdebug 1  — spawn 1-10 random spawnmenu props into Kamaz bed + start 1-s proximity log.
/// truckdebug 2  — show all unloading points.
/// truckdebug 3  — force refresh truck job board.
/// truckdebug 4  — force refresh truck job board with one fixed giant watermelon job.
/// truckdebug 0  — stop logging.
/// </summary>
public sealed partial class GameManager
{
	public const string TruckCargoTag = "truck_cargo";
	public const string TruckCargoGibTag = "truck_cargo_gib";
	public const string TruckWatermelonGibTag = "truck_watermelon_gib";
	public const string TruckExplosiveBarrelGibTag = "truck_explosive_barrel_gib";
	public const string TruckWaterDrumGibTag = "truck_water_drum_gib";

	private static readonly float[] CargoGridX = { 0f, -30f, -60f, -90f, -120f };
	private static readonly float[] CargoGridY = { 30f, -30f };
	private const float CargoGridZ = 43f;
	private static readonly Vector3 SingleLargeCargoLocalPosition = new( -60f, 0f, CargoGridZ );

	private const float SmallCargoMaxDimension = 65f;
	private const float MediumCargoMaxDimension = 140f;
	private const float MaxCargoMassKg = 1600f;
	private const float MooseCargoMassKg = 500f;
	private const float WatermelonCargoMassKg = 10f;
	private const float WatermelonGibMassKg = 0.1f;
	private const float WatermelonGibMassRadius = 120f;
	private const float WatermelonGibCleanupSeconds = 1f;
	private const float CargoGibCleanupSeconds = 10f;
	private const float ExplosiveBarrelGibMassRadius = 180f;
	private const float WaterDrumGibMassRadius = 160f;
	private const float GiantWatermelonScale = 5f;
	private const float GiantWatermelonGibMassRadius = WatermelonGibMassRadius * GiantWatermelonScale;
	private const float WatermelonHealthMultiplier = 10f;
	private const float GiantWatermelonHealthMultiplier = 10f;
	private const float SecondaryForkliftCargoMassKg = 100f;
	private const float LadaBodyCargoChance = 0.12f;
	private const string LadaBodyModelPath = "xcars/2107new/2107body.vmdl";
	private const string GiantWatermelonCargoId = "giant_watermelon";
	private const string ExplosiveBarrelCargoIdent = "facepunch.oildrumexplosive";
	private const string ForkliftCargoIdent = "starblue.forklifttruck";
	private const string MooseCargoIdent = "fish.moose";
	private const string WaterDrumCargoIdent = "facepunch.water_drum_01";
	private const string WatermelonCargoIdent = "facepunch.watermelon";
	private const float WatermelonSpawnGraceSeconds = 1f;

	// Radius around the Kamaz world position to count nearby props.
	private const float CountRadius = 260f;

	// Log interval in seconds.
	private const float LogInterval = 1f;

	private static bool _truckDebugActive;
	private static int _truckDebugTotalSpawned;
	private static RealTimeSince _truckDebugLastLog;

	private static readonly FavoriteCargoEntry[] FavoriteCargo =
	{
		new( "facepunch.oildrumexplosive", "barrel" ),
		new( "facepunch.watermelon", "watermelon" ),
		new( "facepunch.toolchest", "tool chest" ),
		new( "facepunch.cabinet_a3", "cabinet" ),
		new( "facepunch.wooden_chair_a", "chair" ),
		new( "facepunch.water_drum_01", "water drum" ),
		new( "facepunch.metalwheelbarrow", "wheelbarrow" ),
		new( "facepunch.hoovera", "hoover" ),
		new( "facepunch.washingmachine", "washing machine" ),
		new( "fpopium.crackhead_02", "npc prop" ),
		new( "fish.moose", "moose" ),
		new( "starblue.forklifttruck", "forklift" ),
	};

	private readonly record struct FavoriteCargoEntry( string Ident, string Title );
	private readonly record struct LoadedCargo( FavoriteCargoEntry Entry, Model Model, CargoSize Size );
	private enum CargoSize { Small, Medium, Large }

	[ConCmd( "truckdebug", ConVarFlags.Server, Help = "Truck cargo debug. Usage: truckdebug 1 (spawn + log), truckdebug 2 (show unload points), truckdebug 3 (refresh jobs), truckdebug 4 (refresh jobs + fixed watermelon job), truckdebug 0 (stop). Developer only." )]
	public static async void TruckDebugCommand( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "truckdebug: developer only." );
			return;
		}

		if ( state == 0 )
		{
			_truckDebugActive = false;
			Current?.ClearTruckUnloadDebug();
			source.SendLog( LogLevel.Info, "truckdebug: stopped." );
			return;
		}

		if ( state == 2 )
		{
			var manager = Current;
			if ( manager is null )
				return;

			manager.SetTruckUnloadDebugEnabled( true );
			source.SendLog( LogLevel.Info, "truckdebug: showing all truck unloading points. truckdebug 0 to hide." );
			return;
		}

		if ( state == 3 )
		{
			var board = TruckJobBoard.Instance;
			if ( !board.IsValid() )
			{
				source.SendLog( LogLevel.Warn, "truckdebug: truck job board not found." );
				return;
			}

			board.ForceRefreshHost();
			source.SendLog( LogLevel.Info, "truckdebug: refreshed truck job board." );
			return;
		}

		if ( state == 4 )
		{
			var board = TruckJobBoard.Instance;
			if ( !board.IsValid() )
			{
				source.SendLog( LogLevel.Warn, "truckdebug: truck job board not found." );
				return;
			}

			board.ForceRefreshDebugFixedMissionHost();
			source.SendLog( LogLevel.Info, "truckdebug: refreshed truck job board with one fixed giant watermelon job." );
			return;
		}

		var kamaz = FindOwnedKamaz( source );
		if ( kamaz is null || !kamaz.IsValid() )
		{
			source.SendLog( LogLevel.Warn, "truckdebug: you must be the owner of a Kamaz (spawn one with xcarbb 4)." );
			return;
		}

		var spawned = await SpawnRandomFavoriteCargoProps( source, kamaz );
		if ( spawned <= 0 )
		{
			source.SendLog( LogLevel.Warn, "truckdebug: could not resolve spawnmenu model props." );
			return;
		}

		_truckDebugTotalSpawned = spawned;
		_truckDebugActive = true;
		_truckDebugLastLog = LogInterval; // fire first log immediately next tick
		source.SendLog( LogLevel.Info, $"truckdebug: dropped {spawned} spawnmenu props into Kamaz bed. Proximity log every {LogInterval}s. truckdebug 0 to stop." );
	}

	/// <summary>
	/// Called every frame from <see cref="TruckJobBoardRuntimeTick"/> (host only).
	/// Fires a proximity log every <see cref="LogInterval"/> seconds.
	/// </summary>
	private static void TruckDebugTick()
	{
		if ( !_truckDebugActive )
			return;

		if ( _truckDebugLastLog < LogInterval )
			return;

		_truckDebugLastLog = 0f;

		foreach ( var scene in Scene.All )
		{
			if ( scene is null || !scene.IsValid )
				continue;

			foreach ( var vehicle in scene.GetAllComponents<VeloxNeoVehicle>() )
			{
				if ( !vehicle.IsValid() )
					continue;

				if ( !string.Equals( VehicleCloudId.Resolve( vehicle.GameObject ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase ) )
					continue;

				var nearby = CountNearbyCargoProps( vehicle.WorldPosition, CountRadius );
				Log.Info( $"[TruckDebug] Props near Kamaz: {nearby} / {_truckDebugTotalSpawned}  (radius {CountRadius} units)" );
			}
		}
	}

	private static GameObject FindOwnedKamaz( Connection owner )
	{
		foreach ( var scene in Scene.All )
		{
			if ( scene is null || !scene.IsValid )
				continue;

			foreach ( var vehicle in scene.GetAllComponents<VeloxNeoVehicle>() )
			{
				if ( !vehicle.IsValid() )
					continue;

				var go = vehicle.GameObject;
				if ( !go.IsValid() )
					continue;

				if ( !string.Equals( VehicleCloudId.Resolve( go ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase ) )
					continue;

				// NetworkSpawn(true, owner) sets Network.Owner to the connection.
				if ( go.Network.Active && go.Network.Owner == owner )
					return go;

				// Fallback: Ownable component (in case ownership differs).
				var ownable = go.Components.Get<Ownable>( FindMode.EverythingInSelf );
				if ( ownable.IsValid() && ownable.Owner == owner )
					return go;
			}
		}

		return null;
	}

	private static async Task<int> SpawnRandomFavoriteCargoProps( Connection source, GameObject kamazGo )
	{
		if ( Random.Shared.Float() < LadaBodyCargoChance )
			return SpawnLadaBodyCargo( source, kamazGo );

		var loaded = await LoadFavoriteCargoModels( source );
		if ( loaded.Length == 0 )
			return 0;

		var size = PickCargoSize( loaded );
		var candidates = loaded.Where( x => x.Size == size ).OrderBy( _ => Random.Shared.Float() ).ToArray();
		if ( candidates.Length == 0 )
			return 0;

		var totalCount = size switch
		{
			CargoSize.Small => Random.Shared.Int( 5, 10 ),
			CargoSize.Medium => Random.Shared.Int( 2, 4 ),
			_ => 1
		};

		if ( size == CargoSize.Large )
		{
			var largeCargo = candidates[0];
			SpawnFavoriteCargoModel( largeCargo, CargoGridTransform( kamazGo, SingleLargeCargoLocalPosition, largeCargo.Model ), source );
			Log.Info( $"[TruckDebug] Cargo batch: 1 {largeCargo.Entry.Title}" );
			return 1;
		}

		var cargo = candidates[0];
		var gridSlots = PickCargoGridSlots( totalCount );

		var spawned = 0;
		for ( var i = 0; i < totalCount; i++ )
		{
			var localPosition = gridSlots[i];
			SpawnFavoriteCargoModel( cargo, CargoGridTransform( kamazGo, localPosition, cargo.Model ), source );
			spawned++;
		}

		Log.Info( $"[TruckDebug] Cargo batch: {spawned} {cargo.Entry.Title}" );
		return spawned;
	}

	private static int SpawnLadaBodyCargo( Connection source, GameObject kamazGo )
	{
		var model = Model.Load( LadaBodyModelPath );
		if ( model is null || model.IsError )
			return 0;

		SpawnRigidBodyCargoModel( model, CargoGridTransform( kamazGo, SingleLargeCargoLocalPosition, model ), source, MaxCargoMassKg );
		Log.Info( "[TruckDebug] Cargo batch: 1 Lada body" );
		return 1;
	}

	private static async Task<LoadedCargo[]> LoadFavoriteCargoModels( Connection source )
	{
		var result = new System.Collections.Generic.List<LoadedCargo>();

		foreach ( var entry in FavoriteCargo.OrderBy( _ => Random.Shared.Float() ) )
		{
			using var spawn = new SpawnConfig
			{
				Path = entry.Ident,
				Location = Transform.Zero,
				SpawnerConnection = source
			};

			var model = await FindModelPath( spawn );
			if ( model is null || model.IsError )
				continue;

			result.Add( new LoadedCargo( entry, model, ResolveCargoSize( model ) ) );
		}

		return result.ToArray();
	}

	private static float? ResolveForcedCargoMass( LoadedCargo cargo )
	{
		if ( cargo.Entry.Ident == ForkliftCargoIdent )
			return MaxCargoMassKg;
		if ( cargo.Entry.Ident == MooseCargoIdent )
			return MooseCargoMassKg;
		if ( cargo.Entry.Ident == WatermelonCargoIdent )
			return WatermelonCargoMassKg;

		return null;
	}

	private static CargoSize PickCargoSize( LoadedCargo[] loaded )
	{
		for ( var i = 0; i < 8; i++ )
		{
			var roll = Random.Shared.Float();
			var wanted = roll switch
			{
				< 0.6f => CargoSize.Small,
				< 0.9f => CargoSize.Medium,
				_ => CargoSize.Large
			};

			if ( loaded.Any( x => x.Size == wanted ) )
				return wanted;
		}

		return loaded[Random.Shared.Int( 0, loaded.Length - 1 )].Size;
	}

	private static CargoSize ResolveCargoSize( Model model )
	{
		var size = model.Bounds.Size;
		var maxDimension = MathF.Max( size.x, MathF.Max( size.y, size.z ) );
		if ( maxDimension <= SmallCargoMaxDimension )
			return CargoSize.Small;
		if ( maxDimension <= MediumCargoMaxDimension )
			return CargoSize.Medium;
		return CargoSize.Large;
	}

	private static Vector3[] PickCargoGridSlots( int count )
	{
		return BuildCargoGridSlots()
			.OrderBy( x => x.Distance( SingleLargeCargoLocalPosition ) )
			.Take( count )
			.OrderBy( _ => Random.Shared.Float() )
			.ToArray();
	}

	private static Vector3[] BuildCargoGridSlots()
	{
		var slots = new System.Collections.Generic.List<Vector3>();
		foreach ( var x in CargoGridX )
		{
			foreach ( var y in CargoGridY )
				slots.Add( new Vector3( x, y, CargoGridZ ) );
		}
		return slots.ToArray();
	}

	private static Transform CargoGridTransform( GameObject kamazGo, Vector3 localPosition, Model model, float scale = 1f )
	{
		localPosition.z += -model.Bounds.Mins.z * scale;
		var anchor = GetKamazModelCenterLocal( kamazGo );
		return new Transform(
			kamazGo.WorldTransform.PointToWorld( anchor + localPosition ),
			kamazGo.WorldRotation * Rotation.FromYaw( Random.Shared.Float( -4f, 4f ) ),
			scale
		);
	}

	private static Vector3 GetKamazModelCenterLocal( GameObject kamazGo )
	{
		var collider = kamazGo.Components.Get<ModelCollider>( FindMode.EverythingInSelfAndDescendants );
		if ( collider.IsValid() && collider.Model is not null )
			return kamazGo.WorldTransform.PointToLocal( collider.WorldTransform.PointToWorld( collider.Model.Bounds.Center ) );

		var renderer = kamazGo.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( renderer.IsValid() && renderer.Model is not null )
			return kamazGo.WorldTransform.PointToLocal( renderer.WorldTransform.PointToWorld( renderer.Model.Bounds.Center ) );

		return Vector3.Zero;
	}

	private static GameObject SpawnFavoriteCargoModel( LoadedCargo cargo, Transform spawnTransform, Connection owner )
	{
		if ( cargo.Entry.Ident == WaterDrumCargoIdent )
			return SpawnPlainRigidBodyCargoModel( cargo.Model, spawnTransform, owner );

		var forcedMass = ResolveForcedCargoMass( cargo );
		var secondaryMass = cargo.Entry.Ident == ForkliftCargoIdent ? SecondaryForkliftCargoMassKg : (float?)null;
		var protectOnSpawn = cargo.Entry.Ident == WatermelonCargoIdent;
		var gibTag = cargo.Entry.Ident switch
		{
			WatermelonCargoIdent => TruckWatermelonGibTag,
			ExplosiveBarrelCargoIdent => TruckExplosiveBarrelGibTag,
			WaterDrumCargoIdent => TruckWaterDrumGibTag,
			_ => null
		};
		var gibRadius = cargo.Entry.Ident switch
		{
			ExplosiveBarrelCargoIdent => ExplosiveBarrelGibMassRadius,
			WaterDrumCargoIdent => WaterDrumGibMassRadius,
			_ => WatermelonGibMassRadius
		};
		var gibMass = cargo.Entry.Ident == WatermelonCargoIdent ? WatermelonGibMassKg : 0f;
		var gibCleanup = cargo.Entry.Ident switch
		{
			WatermelonCargoIdent => WatermelonGibCleanupSeconds,
			ExplosiveBarrelCargoIdent => CargoGibCleanupSeconds,
			WaterDrumCargoIdent => CargoGibCleanupSeconds,
			_ => 0f
		};

		return SpawnCargoModel( cargo.Model, spawnTransform, owner, forcedMass, protectOnSpawn, secondaryMass, gibTag, gibRadius, gibMass, gibCleanup );
	}

	private static GameObject SpawnCargoModel( Model model, Transform spawnTransform, Connection owner, float? forceMassKg = null, bool protectOnSpawn = false, float? secondaryMassKg = null, string gibTag = null, float gibRadius = 0f, float gibMassKg = 0f, float gibCleanupSeconds = 0f, float healthMultiplier = 1f )
	{
		var go = new GameObject( false, "truck_cargo_debug" );
		go.Tags.Add( "removable" );
		go.Tags.Add( TruckCargoTag );
		go.WorldTransform = spawnTransform;

		var prop = go.AddComponent<Prop>();
		prop.Model = model;
		if ( healthMultiplier > 1f )
			prop.Health *= healthMultiplier;

		if ( (model.Physics?.Parts?.Count ?? 0) == 0 )
		{
			var col = go.AddComponent<BoxCollider>();
			col.Scale = model.Bounds.Size;
			col.Center = model.Bounds.Center;

			go.AddComponent<Rigidbody>();
		}

		TruckCargoMassOverride.Setup( go, MaxCargoMassKg, forceMassKg, secondaryMassKg );
		LimitCargoMass( go, forceMassKg, secondaryMassKg );

		Ownable.Set( go, owner );

		if ( protectOnSpawn )
		{
			TruckCargoSpawnGrace.Protect( prop, WatermelonSpawnGraceSeconds );
		}

		if ( !string.IsNullOrWhiteSpace( gibTag ) )
			TruckCargoGibWatcher.Watch( prop, gibTag, gibRadius, gibMassKg, gibCleanupSeconds );

		if ( Networking.IsActive )
			go.NetworkSpawn( true, owner );

		LimitCargoMass( go, forceMassKg, secondaryMassKg );

		return go;
	}

	private static GameObject SpawnRigidBodyCargoModel( Model model, Transform spawnTransform, Connection owner, float massKg )
	{
		var go = new GameObject( false, "truck_cargo_lada_body" );
		go.Tags.Add( "removable" );
		go.Tags.Add( TruckCargoTag );
		go.WorldTransform = spawnTransform;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = model;

		var collider = go.AddComponent<ModelCollider>();
		collider.Model = model;

		var body = go.AddComponent<Rigidbody>();
		body.MassOverride = massKg;

		Ownable.Set( go, owner );

		if ( Networking.IsActive )
			go.NetworkSpawn( true, owner );

		return go;
	}

	private static GameObject SpawnPlainRigidBodyCargoModel( Model model, Transform spawnTransform, Connection owner, float? forceMassKg = null )
	{
		var go = new GameObject( false, "truck_cargo_rigidbody" );
		go.Tags.Add( "removable" );
		go.Tags.Add( TruckCargoTag );
		go.WorldTransform = spawnTransform;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = model;

		var collider = go.AddComponent<ModelCollider>();
		collider.Model = model;

		var body = go.AddComponent<Rigidbody>();
		if ( forceMassKg.HasValue )
			body.MassOverride = forceMassKg.Value;

		TruckCargoMassOverride.Setup( go, MaxCargoMassKg, forceMassKg, null );
		LimitCargoMass( go, forceMassKg, null );
		Ownable.Set( go, owner );

		if ( Networking.IsActive )
			go.NetworkSpawn( true, owner );

		LimitCargoMass( go, forceMassKg, null );
		return go;
	}

	private static void LimitCargoMass( GameObject go, float? forceMassKg, float? secondaryMassKg )
	{
		if ( !go.IsValid() )
			return;

		var bodies = go.Components.GetAll<Rigidbody>( FindMode.EverythingInSelfAndDescendants )
			.Where( body => body.IsValid() )
			.OrderByDescending( body => body.Mass )
			.ToArray();

		if ( bodies.Length == 0 )
			return;

		if ( forceMassKg.HasValue )
		{
			bodies[0].MassOverride = forceMassKg.Value;
			if ( secondaryMassKg.HasValue )
			{
				foreach ( var body in bodies.Skip( 1 ) )
					body.MassOverride = secondaryMassKg.Value;
			}

			return;
		}

		foreach ( var body in bodies )
		{
			var targetMass = MathF.Min( body.Mass, MaxCargoMassKg );
			if ( targetMass > 0f )
				body.MassOverride = targetMass;
		}
	}

	private static int CountNearbyCargoProps( Vector3 center, float radius )
	{
		var count = 0;

		foreach ( var scene in Scene.All )
		{
			if ( scene is null || !scene.IsValid )
				continue;

			foreach ( var go in scene.FindAllWithTag( TruckCargoTag ) )
			{
				if ( go.IsValid() && go.WorldPosition.Distance( center ) <= radius )
					count++;
			}
		}

		return count;
	}

	public static async Task<List<GameObject>> SpawnTruckMissionCargoForHost( Connection owner, GameObject kamazGo, TruckJobMission mission )
	{
		var spawned = new List<GameObject>();
		if ( !Networking.IsHost || owner is null || !kamazGo.IsValid() || mission is null || mission.PropCount <= 0 )
			return spawned;

		if ( mission.CargoId == "ladas" || mission.CargoIdent == LadaBodyModelPath )
		{
			var model = Model.Load( LadaBodyModelPath );
			if ( model is null || model.IsError )
				return spawned;

			var go = SpawnRigidBodyCargoModel( model, CargoGridTransform( kamazGo, SingleLargeCargoLocalPosition, model ), owner, MaxCargoMassKg );
			if ( go.IsValid() )
				spawned.Add( go );
			return spawned;
		}

		using var spawn = new SpawnConfig
		{
			Path = mission.CargoIdent,
			Location = Transform.Zero,
			SpawnerConnection = owner
		};

		var cargoModel = await FindModelPath( spawn );
		if ( cargoModel is null || cargoModel.IsError )
			return spawned;

		var cargoScale = mission.CargoId == GiantWatermelonCargoId ? GiantWatermelonScale : 1f;

		if ( mission.PropCount == 1 )
		{
			var one = SpawnCargoForMissionModel( mission, cargoModel, CargoGridTransform( kamazGo, SingleLargeCargoLocalPosition, cargoModel, cargoScale ), owner );
			if ( one.IsValid() )
				spawned.Add( one );
			return spawned;
		}

		var slots = PickCargoGridSlots( Math.Min( mission.PropCount, CargoGridX.Length * CargoGridY.Length ) );
		for ( var i = 0; i < slots.Length; i++ )
		{
			var go = SpawnCargoForMissionModel( mission, cargoModel, CargoGridTransform( kamazGo, slots[i], cargoModel, cargoScale ), owner );
			if ( go.IsValid() )
				spawned.Add( go );
		}

		return spawned;
	}

	private static GameObject SpawnCargoForMissionModel( TruckJobMission mission, Model model, Transform spawnTransform, Connection owner )
	{
		if ( mission.CargoIdent == WaterDrumCargoIdent )
			return SpawnPlainRigidBodyCargoModel( model, spawnTransform, owner );

		float? forceMass = mission.CargoId switch
		{
			"forklifts" => MaxCargoMassKg,
			"moose_bodies" => MooseCargoMassKg,
			"watermelons" => WatermelonCargoMassKg,
			GiantWatermelonCargoId => WatermelonCargoMassKg * GiantWatermelonScale,
			_ => null
		};
		var isWatermelonCargo = mission.CargoId == "watermelons" || mission.CargoId == GiantWatermelonCargoId || mission.CargoIdent == WatermelonCargoIdent;
		var protectOnSpawn = isWatermelonCargo;
		var secondaryMass = mission.CargoId == "forklifts" ? SecondaryForkliftCargoMassKg : (float?)null;
		var gibTag = mission.CargoIdent switch
		{
			WatermelonCargoIdent => TruckWatermelonGibTag,
			ExplosiveBarrelCargoIdent => TruckExplosiveBarrelGibTag,
			WaterDrumCargoIdent => TruckWaterDrumGibTag,
			_ => null
		};
		var gibRadius = mission.CargoIdent switch
		{
			ExplosiveBarrelCargoIdent => ExplosiveBarrelGibMassRadius,
			WaterDrumCargoIdent => WaterDrumGibMassRadius,
			_ => WatermelonGibMassRadius
		};
		if ( mission.CargoId == GiantWatermelonCargoId )
			gibRadius = GiantWatermelonGibMassRadius;

		var gibMass = isWatermelonCargo ? WatermelonGibMassKg : 0f;
		var gibCleanup = mission.CargoIdent switch
		{
			WatermelonCargoIdent => WatermelonGibCleanupSeconds,
			ExplosiveBarrelCargoIdent => CargoGibCleanupSeconds,
			WaterDrumCargoIdent => CargoGibCleanupSeconds,
			_ => 0f
		};
		var healthMultiplier = mission.CargoId == GiantWatermelonCargoId
			? GiantWatermelonHealthMultiplier
			: (isWatermelonCargo ? WatermelonHealthMultiplier : 1f);

		return SpawnCargoModel( model, spawnTransform, owner, forceMass, protectOnSpawn, secondaryMass, gibTag, gibRadius, gibMass, gibCleanup, healthMultiplier );
	}
}

public sealed class TruckCargoSpawnGrace : Component
{
	private const float ProtectedHealth = 100000f;

	private Prop _prop;
	private bool _started;
	private RealTimeUntil _restoreAt;

	[Property, Sync( SyncFlags.FromHost )] public float OriginalHealth { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float GraceSeconds { get; set; }

	public static void Protect( Prop prop, float seconds )
	{
		if ( !prop.IsValid() )
			return;

		var grace = prop.GameObject.AddComponent<TruckCargoSpawnGrace>();
		grace.OriginalHealth = prop.Health;
		grace.GraceSeconds = seconds;
		prop.Health = ProtectedHealth;
	}

	protected override void OnStart()
	{
		TryStartGrace();
	}

	protected override void OnUpdate()
	{
		if ( !TryStartGrace() )
			return;

		if ( _restoreAt > 0f )
		{
			if ( _prop.IsValid() )
				_prop.Health = ProtectedHealth;
			return;
		}

		if ( _prop.IsValid() )
			_prop.Health = OriginalHealth;

		Destroy();
	}

	private bool TryStartGrace()
	{
		if ( _started )
			return true;
		if ( GraceSeconds <= 0f )
			return false;

		_prop = GameObject.Components.Get<Prop>();
		if ( !_prop.IsValid() )
			return false;

		_started = true;
		_restoreAt = GraceSeconds;
		_prop.Health = ProtectedHealth;
		return true;
	}
}

public sealed class TruckCargoGibWatcher : Component
{
	[Property, Sync( SyncFlags.FromHost )] public string GibTag { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float Radius { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float GibMassKg { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float CleanupSeconds { get; set; }

	private Prop _prop;

	public static void Watch( Prop prop, string gibTag, float radius, float gibMassKg = 0f, float cleanupSeconds = 0f )
	{
		if ( !prop.IsValid() )
			return;

		var watcher = prop.GameObject.AddComponent<TruckCargoGibWatcher>();
		watcher.GibTag = gibTag;
		watcher.Radius = radius;
		watcher.GibMassKg = gibMassKg;
		watcher.CleanupSeconds = cleanupSeconds;
	}

	protected override void OnStart()
	{
		_prop = GameObject.Components.Get<Prop>();
		if ( !_prop.IsValid() )
			return;

		_prop.OnPropBreak += OnPropBreak;
	}

	private void OnPropBreak()
	{
		if ( Network.Active && IsProxy )
			return;

		var ownerId = GameObject.Network.Owner?.Id
			?? Ownable.FindInSelfOrAncestors( GameObject )?.Owner?.Id
			?? Guid.Empty;

		ApplyGibSetupNearBreak( WorldPosition, ownerId, GibTag, Radius, GibMassKg, CleanupSeconds );
	}

	[Rpc.Broadcast]
	private void ApplyGibSetupNearBreak( Vector3 breakPosition, Guid ownerId, string gibTag, float radius, float gibMassKg, float cleanupSeconds )
	{
		_ = ApplyGibSetupNearBreakAsync( breakPosition, ownerId, gibTag, radius, gibMassKg, cleanupSeconds );
	}

	private static async System.Threading.Tasks.Task ApplyGibSetupNearBreakAsync( Vector3 breakPosition, Guid ownerId, string gibTag, float radius, float gibMassKg, float cleanupSeconds )
	{
		await GameTask.DelayRealtimeSeconds( 0.05f );
		var owner = ownerId == Guid.Empty ? null : Connection.Find( ownerId );

		foreach ( var scene in Scene.All )
		{
			if ( scene is null || !scene.IsValid )
				continue;

			foreach ( var gib in scene.GetAllComponents<Gib>() )
			{
				if ( !gib.IsValid() || gib.WorldPosition.Distance( breakPosition ) > radius )
					continue;

				if ( !string.IsNullOrWhiteSpace( gibTag ) )
					gib.GameObject.Tags.Add( gibTag );

				gib.GameObject.Tags.Add( GameManager.TruckCargoGibTag );

				foreach ( var body in gib.GameObject.Components.GetAll<Rigidbody>( FindMode.EverythingInSelfAndDescendants ) )
				{
					if ( !body.IsValid() || body.IsProxy )
						continue;

					if ( gibMassKg > 0f )
						body.MassOverride = gibMassKg;

					body.EnableImpactDamage = false;
					body.ImpactDamage = 0f;
				}

				if ( Networking.IsHost && owner is not null && gib.GameObject.Network.Active )
				{
					gib.GameObject.Network.AssignOwnership( owner );
					Ownable.Set( gib.GameObject, owner );
				}

				if ( cleanupSeconds > 0f )
					TruckCargoGibCleanup.Schedule( gib.GameObject, cleanupSeconds );
			}
		}
	}
}

public sealed class TruckCargoGibCleanup : Component
{
	private RealTimeUntil _destroyAt;

	[Property] public float Seconds { get; set; }

	public static void Schedule( GameObject go, float seconds )
	{
		if ( !go.IsValid() )
			return;
		if ( go.Components.Get<TruckCargoGibCleanup>( FindMode.EverythingInSelf ).IsValid() )
			return;

		var cleanup = go.AddComponent<TruckCargoGibCleanup>();
		cleanup.Seconds = seconds;
	}

	protected override void OnStart()
	{
		_destroyAt = Seconds;
	}

	protected override void OnUpdate()
	{
		if ( _destroyAt > 0f )
			return;

		GameObject.Destroy();
	}
}

public sealed class TruckCargoMassOverride : Component
{
	[Property, Sync( SyncFlags.FromHost )] public float MaxMassKg { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float ForceMassKg { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float SecondaryMassKg { get; set; }

	public static void Setup( GameObject go, float maxMassKg, float? forceMassKg, float? secondaryMassKg )
	{
		if ( !go.IsValid() )
			return;

		var massOverride = go.AddComponent<TruckCargoMassOverride>();
		massOverride.MaxMassKg = maxMassKg;
		massOverride.ForceMassKg = forceMassKg ?? 0f;
		massOverride.SecondaryMassKg = secondaryMassKg ?? 0f;
	}

	protected override void OnStart()
	{
		Apply();
	}

	protected override void OnFixedUpdate()
	{
		Apply();
	}

	private void Apply()
	{
		var bodies = GameObject.Components.GetAll<Rigidbody>( FindMode.EverythingInSelfAndDescendants )
			.Where( body => body.IsValid() && !body.IsProxy )
			.OrderByDescending( body => body.Mass )
			.ToArray();

		if ( bodies.Length == 0 )
			return;

		if ( ForceMassKg > 0f )
		{
			bodies[0].MassOverride = ForceMassKg;
			if ( SecondaryMassKg > 0f )
			{
				foreach ( var body in bodies.Skip( 1 ) )
					body.MassOverride = SecondaryMassKg;
			}

			return;
		}

		foreach ( var body in bodies )
		{
			var targetMass = MathF.Min( body.Mass, MaxMassKg );
			if ( targetMass > 0f )
				body.MassOverride = targetMass;
		}
	}
}
