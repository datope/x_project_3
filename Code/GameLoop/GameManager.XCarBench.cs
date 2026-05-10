using Sandbox;
using Sandbox.Network;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo;
using VeloxNeo.Driving;

/// <summary>
/// Dev spawn: Lada 2107 (<c>xcarbb 3</c>), KAMAZ (<c>xcarbb 4</c>). У игрока — одна лада и один камаз тега соответственно.
/// </summary>
public sealed partial class GameManager
{
	public const string XCarLadaTag = "xcar_lada";
	public const string XCarKamazTag = "xcar_kamaz";
	public const string RacerJobTitle = "Racer";
	public const string TaxiDriverJobTitle = "Taxi Driver";
	public const string TruckDriverJobTitle = "Truck Driver";

	private const string Lada2107PrefabPath = "entities/vehicles/lada2107.prefab";
	private const string KamazBortPrefabPath = "entities/vehicles/kamaz_bort.prefab";
	private const float TruckDriverBenchKamazOffsetX = -300f;

	[ConCmd( "xcarbb", ConVarFlags.Server, Help = "Spawn dev vehicle (developer only). Usage: xcarbb 3 (Lada 2107), xcarbb 4 (KAMAZ)" )]
	private static void XCarBenchCommand( Connection source, int slot )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( !Networking.IsHost )
			return;

		var player = Player.FindForConnection( source );
		if ( player is null )
			return;

		var spawnTransform = ComputeXCarSpawnFromPlayerLook( player );

		switch ( slot )
		{
			case 3:
				SpawnXCarLada2107Core( source, player, slot, spawnTransform, logSpawn: true );
				return;
			case 4:
				SpawnXCarKamazBortCore( source, player, slot, spawnTransform, logSpawn: true );
				return;
			default:
				source.SendLog( LogLevel.Warn, "xcarbb: use slot 3 (Lada 2107) or 4 (KAMAZ)" );
				return;
		}
	}

	/// <param name="logSpawn"> Если false — та же логика спавна, но без записи в консоль (кнопка на карте). </param>
	public static void SpawnXCarLada2107AtWorldForHost( Connection caller, int slot, Vector3 worldPosition, Rotation worldRotation, bool logSpawn = true )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( caller is null )
			return;

		var player = Player.FindForConnection( caller );
		if ( player is null )
			return;

		if ( slot != 3 )
		{
			Log.Warning( "xcarbb map spawn: only slot 3 is supported for Lada helper" );
			return;
		}

		var pd = PlayerData.For( caller );
		if ( pd is { IsValid: true } && pd.JobTitle == TruckDriverJobTitle )
		{
			var kamazPosition = worldPosition + Vector3.Right * TruckDriverBenchKamazOffsetX;
			SpawnXCarKamazBortCore( caller, player, 4, new Transform( kamazPosition, worldRotation ), logSpawn );
			return;
		}

		SpawnXCarLada2107Core( caller, player, slot, new Transform( worldPosition, worldRotation ), logSpawn );
	}

	static Transform ComputeXCarSpawnFromPlayerLook( Player player )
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

	static void ApplyPrefabGroundOffset( ref Transform spawnTransform, string prefabPath )
	{
		var prefabFile = ResourceLibrary.Get<PrefabFile>( prefabPath );
		if ( prefabFile is null )
			return;

		var bounds = SceneUtility.GetPrefabScene( prefabFile ).GetLocalBounds();
		var depth = -bounds.Mins.z;
		spawnTransform.Position += spawnTransform.Up * depth;
	}

	static void DestroyPreviousXCarForOwner( Connection owner, Scene scene, string tag )
	{
		if ( owner is null || scene is null || !scene.IsValid )
			return;

		foreach ( var go in scene.FindAllWithTag( tag ) )
		{
			if ( !go.Network.Active )
				continue;

			if ( !IsRemovableMine( go, owner ) )
				continue;

			EjectVehicleOccupants( go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants ) );
			go.Destroy();
		}
	}

	static void DestroyPreviousXCarLadaForOwner( Connection owner, Scene scene )
		=> DestroyPreviousXCarForOwner( owner, scene, XCarLadaTag );

	static void DestroyPreviousXCarKamazForOwner( Connection owner, Scene scene )
		=> DestroyPreviousXCarForOwner( owner, scene, XCarKamazTag );

	public static void ApplyTruckDriverVehicleForHost( Connection caller, bool enabled )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( caller is null )
			return;

		var pd = PlayerData.For( caller );
		if ( pd is { IsValid: true } )
			pd.JobTitle = enabled ? TruckDriverJobTitle : RacerJobTitle;

		if ( enabled )
		{
			Current?.ClearTaxiRideForDriver( caller.Id );
			ReplaceOrSpawnJobVehicleForHost( caller, KamazBortPrefabPath, XCarKamazTag, XCarLadaTag, taxiMode: false );
			return;
		}

		ReplaceOrSpawnJobVehicleForHost( caller, Lada2107PrefabPath, XCarLadaTag, XCarKamazTag, taxiMode: false );
	}

	public static void ReplaceTruckVehicleWithLadaForHost( Connection caller, bool taxiMode )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		ReplaceOrSpawnJobVehicleForHost( caller, Lada2107PrefabPath, XCarLadaTag, XCarKamazTag, taxiMode );
	}

	private static void ReplaceOrSpawnJobVehicleForHost( Connection caller, string prefabPath, string targetTag, string oldJobTag, bool taxiMode )
	{
		if ( caller is null )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var player = Player.FindForConnection( caller );
		if ( !player.IsValid() || player.Controller is not { } controller || !controller.IsValid() )
			return;

		var capture = CaptureCurrentVehicleState( scene, controller );
		var prefabFile = ResourceLibrary.Get<PrefabFile>( prefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"job vehicle: could not load prefab '{prefabPath}'" );
			return;
		}

		var currentIsOldJobVehicle = capture.HasVehicle && IsOwnedTaggedXCar( capture.Vehicle, caller, oldJobTag );
		var currentIsTargetVehicle = capture.HasVehicle && IsOwnedTaggedXCar( capture.Vehicle, caller, targetTag );
		var oldJobVehicle = FindOwnedXCarVehicleForOwner( caller, scene, oldJobTag );
		var targetVehicle = FindOwnedXCarVehicleForOwner( caller, scene, targetTag );

		if ( currentIsOldJobVehicle )
		{
			DestroyOwnedXCarsForOwnerExcept( caller, scene, targetTag, capture.Vehicle );
			DestroyOwnedXCarsForOwnerExcept( caller, scene, oldJobTag, capture.Vehicle );
			var newVehicle = SpawnOwnedXCarVehicle( caller, prefabFile, targetTag, capture.Vehicle.GameObject.WorldTransform );
			if ( !newVehicle.IsValid() )
				return;

			ApplyCapturedVehicleState( newVehicle, capture );
			ApplyCapturedVehiclePhysicsLocally( newVehicle, capture );
			ApplyCapturedVehiclePhysicsOnOwner( newVehicle, capture );
			ApplyTaxiModeIfNeeded( newVehicle, taxiMode );
			TransferVehicleOccupants( capture, newVehicle );
			DestroyOwnedVehicleIfDifferent( capture.Vehicle, newVehicle );
			return;
		}

		if ( currentIsTargetVehicle )
		{
			DestroyOwnedXCarsForOwnerExcept( caller, scene, targetTag, capture.Vehicle );
			DestroyOwnedXCarsForOwnerExcept( caller, scene, oldJobTag, capture.Vehicle );
			ApplyTaxiModeIfNeeded( capture.Vehicle, taxiMode );
			return;
		}

		if ( targetTag == XCarKamazTag )
		{
			DestroyOwnedXCarsForOwnerExcept( caller, scene, targetTag, capture.Vehicle );
			DestroyOwnedXCarsForOwnerExcept( caller, scene, oldJobTag, capture.Vehicle );

			var nearPlayerTransform = ComputeXCarSpawnFromPlayerLook( player );
			ApplyPrefabGroundOffset( ref nearPlayerTransform, prefabPath );
			SpawnOwnedXCarVehicle( caller, prefabFile, targetTag, nearPlayerTransform );
			return;
		}

		if ( oldJobVehicle.IsValid() )
		{
			var spawnTransform = oldJobVehicle.GameObject.WorldTransform;
			DestroyOwnedXCarsForOwnerExcept( caller, scene, targetTag, oldJobVehicle );
			DestroyOwnedXCarsForOwnerExcept( caller, scene, oldJobTag, null );
			var newVehicle = SpawnOwnedXCarVehicle( caller, prefabFile, targetTag, spawnTransform );
			ApplyTaxiModeIfNeeded( newVehicle, taxiMode );
			return;
		}

		if ( targetTag != XCarKamazTag )
		{
			DestroyOwnedXCarsForOwnerExcept( caller, scene, targetTag, targetVehicle );
			ApplyTaxiModeIfNeeded( targetVehicle, taxiMode );
			return;
		}
	}

	private readonly struct VehicleSwapCapture
	{
		public bool HasVehicle { get; init; }
		public VeloxNeoVehicle Vehicle { get; init; }
		public VeloxNeoVehicle.Seat Seat { get; init; }
		public IReadOnlyList<PlayerController> Occupants { get; init; }
		public Vector3 Velocity { get; init; }
		public Vector3 AngularVelocity { get; init; }
		public float Throttle { get; init; }
		public float Brakes { get; init; }
		public float SteeringAngle { get; init; }
		public float Handbrake { get; init; }
		public bool EngineIgnition { get; init; }
	}

	private static VehicleSwapCapture CaptureCurrentVehicleState( Scene scene, PlayerController controller )
	{
		var seat = scene.GetAll<BaseChair>()
			.OfType<VeloxNeoVehicle.Seat>()
			.FirstOrDefault( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == controller );

		if ( !seat.IsValid() || !seat.Vehicle.IsValid() )
			return default;

		var chassis = seat.Vehicle.Controller;
		var body = chassis?.Body;
		EnsureVehicleSeats( seat.Vehicle );
		var occupants = seat.Vehicle.Seats
			.Where( x => x.IsValid() && x.IsOccupied )
			.Select( x => x.GetOccupant() )
			.Where( x => x.IsValid() )
			.ToList();

		return new VehicleSwapCapture
		{
			HasVehicle = true,
			Vehicle = seat.Vehicle,
			Seat = seat,
			Occupants = occupants,
			Velocity = chassis.IsValid() ? chassis.Velocity : Vector3.Zero,
			AngularVelocity = body.IsValid() ? body.AngularVelocity : Vector3.Zero,
			Throttle = chassis.IsValid() ? chassis.Throttle : 0f,
			Brakes = chassis.IsValid() ? chassis.Brakes : 0f,
			SteeringAngle = chassis.IsValid() ? chassis.SteeringAngle : 0f,
			Handbrake = chassis.IsValid() ? chassis.Handbrake : 0f,
			EngineIgnition = chassis.IsValid() && chassis.EngineIgnition
		};
	}

	private static void ApplyCapturedVehicleState( VeloxNeoVehicle vehicle, VehicleSwapCapture capture )
	{
		if ( !vehicle.IsValid() || !capture.HasVehicle )
			return;

		var chassis = vehicle.Controller;
		if ( !chassis.IsValid() )
			return;

		chassis.EngineIgnition = capture.EngineIgnition;
		chassis.Throttle = capture.Throttle;
		chassis.Brakes = capture.Brakes;
		chassis.SteeringAngle = capture.SteeringAngle;
		chassis.Handbrake = capture.Handbrake;
	}

	private static void ApplyCapturedVehiclePhysicsOnOwner( VeloxNeoVehicle vehicle, VehicleSwapCapture capture )
	{
		if ( !vehicle.IsValid() || !capture.HasVehicle )
			return;

		vehicle.ApplyJobSwapPhysicsOnOwner( capture.Velocity, capture.AngularVelocity );
	}

	private static void ApplyCapturedVehiclePhysicsLocally( VeloxNeoVehicle vehicle, VehicleSwapCapture capture )
	{
		if ( !vehicle.IsValid() || !capture.HasVehicle )
			return;

		var chassis = vehicle.Controller;
		if ( !chassis.IsValid() )
			return;

		var body = chassis.Body;
		if ( !body.IsValid() || body.IsProxy )
			return;

		body.Velocity = capture.Velocity;
		body.AngularVelocity = capture.AngularVelocity;
	}

	private static void TransferVehicleOccupants( VehicleSwapCapture capture, VeloxNeoVehicle targetVehicle )
	{
		if ( !capture.HasVehicle || !targetVehicle.IsValid() )
			return;

		var occupants = capture.Occupants ?? [];
		EjectVehicleOccupants( capture.Vehicle );
		EnsureVehicleSeats( targetVehicle );

		var seatIndex = 0;
		foreach ( var occupant in occupants )
		{
			if ( !occupant.IsValid() )
				continue;

			if ( seatIndex >= targetVehicle.Seats.Count )
				continue;

			var seat = targetVehicle.Seats[seatIndex++];
			if ( !seat.IsValid() || seat.IsOccupied || !seat.CanEnter( occupant ) )
				continue;

			seat.Sit( occupant );
		}
	}

	private static VeloxNeoVehicle SpawnOwnedXCarVehicle( Connection owner, PrefabFile prefabFile, string tag, Transform spawnTransform )
	{
		if ( owner is null || prefabFile is null )
			return null;

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.Tags.Add( tag );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, owner );
		go.NetworkSpawn( true, owner );

		return go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
	}

	private static VeloxNeoVehicle FindOwnedXCarVehicleForOwner( Connection owner, Scene scene, string tag )
	{
		if ( owner is null || scene is null || !scene.IsValid )
			return null;

		foreach ( var go in scene.FindAllWithTag( tag ) )
		{
			if ( !go.Network.Active || !IsRemovableMine( go, owner ) )
				continue;

			var vehicle = go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
			if ( vehicle.IsValid() )
				return vehicle;
		}

		return null;
	}

	private static bool IsOwnedTaggedXCar( VeloxNeoVehicle vehicle, Connection owner, string tag )
	{
		if ( !vehicle.IsValid() || owner is null )
			return false;

		var root = vehicle.GameObject.Root;
		return root.IsValid()
		       && root.Tags.Contains( tag )
		       && IsRemovableMine( root, owner );
	}

	private static void DestroyOwnedVehicleIfDifferent( VeloxNeoVehicle vehicle, VeloxNeoVehicle keepVehicle )
	{
		if ( !vehicle.IsValid() )
			return;

		if ( keepVehicle.IsValid() && vehicle.GameObject.Root == keepVehicle.GameObject.Root )
			return;

		EjectVehicleOccupants( vehicle );
		vehicle.GameObject.Root.Destroy();
	}

	private static void DestroyOwnedXCarsForOwnerExcept( Connection owner, Scene scene, string tag, VeloxNeoVehicle keepVehicle )
	{
		if ( owner is null || scene is null || !scene.IsValid )
			return;

		foreach ( var go in scene.FindAllWithTag( tag ) )
		{
			if ( !go.Network.Active || !IsRemovableMine( go, owner ) )
				continue;

			var vehicle = go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
			DestroyOwnedVehicleIfDifferent( vehicle, keepVehicle );
		}
	}

	private static void EjectVehicleOccupants( VeloxNeoVehicle vehicle )
	{
		if ( !vehicle.IsValid() )
			return;

		EnsureVehicleSeats( vehicle );
		foreach ( var seat in vehicle.Seats )
		{
			if ( !seat.IsValid() || !seat.IsOccupied )
				continue;

			var occupant = seat.GetOccupant();
			if ( occupant.IsValid() )
				seat.Eject( occupant );
		}
	}

	private static void EnsureVehicleSeats( VeloxNeoVehicle vehicle )
	{
		if ( !vehicle.IsValid() )
			return;

		if ( vehicle.Seats is null || vehicle.Seats.Count == 0 )
			vehicle.Seats = vehicle.Components.GetAll<VeloxNeoVehicle.Seat>( FindMode.EverythingInSelfAndDescendants ).ToList();
	}

	private static void ApplyTaxiModeIfNeeded( VeloxNeoVehicle vehicle, bool taxiMode )
	{
		if ( taxiMode && vehicle is VeloxNeoCar taxiCar )
			taxiCar.SetTaxiMode( true );
	}

	static void SpawnXCarLada2107Core( Connection caller, Player player, int slot, Transform spawnTransform, bool logSpawn )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( slot != 3 )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var prefabFile = ResourceLibrary.Get<PrefabFile>( Lada2107PrefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"xcarbb: could not load prefab '{Lada2107PrefabPath}'" );
			return;
		}

		DestroyPreviousXCarForOwner( caller, scene, XCarLadaTag );

		ApplyPrefabGroundOffset( ref spawnTransform, Lada2107PrefabPath );

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.Tags.Add( XCarLadaTag );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, caller );
		go.NetworkSpawn( true, caller );

		var pd = PlayerData.For( caller );
		if ( pd is { IsValid: true } && pd.JobTitle == TaxiDriverJobTitle )
		{
			var car = go.Components.Get<VeloxNeo.Driving.VeloxNeoCar>();
			car?.SetTaxiMode( true );
		}

		if ( logSpawn )
			Log.Info( $"[{player.DisplayName}] xcarbb {slot}" );
	}

	static void SpawnXCarKamazBortCore( Connection caller, Player player, int slot, Transform spawnTransform, bool logSpawn )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( slot != 4 )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var prefabFile = ResourceLibrary.Get<PrefabFile>( KamazBortPrefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"xcarbb: could not load prefab '{KamazBortPrefabPath}'" );
			return;
		}

		DestroyPreviousXCarForOwner( caller, scene, XCarKamazTag );

		ApplyPrefabGroundOffset( ref spawnTransform, KamazBortPrefabPath );

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.Tags.Add( XCarKamazTag );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, caller );
		go.NetworkSpawn( true, caller );

		if ( logSpawn )
			Log.Info( $"[{player.DisplayName}] xcarbb {slot}" );
	}
}
