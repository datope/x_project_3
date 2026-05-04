using Sandbox;
using Sandbox.Network;
using Sandbox.Npcs.Taxi;
using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo.Driving;

public sealed partial class GameManager
{
	private const float TaxiRidePointPollInterval = 0.25f;
	private const float TaxiRidePointScale = 0.035f;
	private const float TaxiRidePointTriggerRadius = 630f;
	private const float TaxiRidePointTriggerHalfHeight = 490f;

	private static readonly TaxiRouteNode[] TaxiRouteNodes =
	[
		Node( "taxi_001", new Vector3( -19305.4707f, 97264.2656f, 140.92009f ), new Vector3( -19105f, 97264.2656f, 150.92009f ) ),
		Node( "taxi_002", new Vector3( -19354.873f, 102463.125f, 185.749756f ), new Vector3( -19154f, 102463.125f, 195.749756f ) ),
		Node( "taxi_003", new Vector3( -21536.8496f, 81917.9922f, 375.892853f ), new Vector3( -21381.416f, 81887.3984f, 391.797577f ) ),
		Node( "taxi_004", new Vector3( -23425.8027f, 74456.2578f, 408.723358f ), new Vector3( -23291.2207f, 74422.7578f, 424.701324f ) ),
		Node( "taxi_005", new Vector3( -15984.4756f, 76894.1406f, 220.482452f ), new Vector3( -16086.0176f, 76716.2344f, 236.78598f ) ),
		Node( "taxi_006", new Vector3( -12956.2852f, 76661.0859f, 210.03717f ), new Vector3( -13062.0244f, 76820.9219f, 224.434845f ) ),
		Node( "taxi_007", new Vector3( -3937.25513f, 74469.5625f, -33.1554241f ), new Vector3( -3931.10571f, 74305.2969f, -17.2463303f ) ),
		Node( "taxi_008", new Vector3( 1311.79456f, 78933.4453f, 57.5679855f ), new Vector3( 1461.58716f, 78917.5f, 72.9884872f ) ),
		Node( "taxi_009", new Vector3( 1505.44202f, 92609.8594f, 335.719879f ), new Vector3( 1609.43188f, 92511.9922f, 348.580353f ) ),
		Node( "taxi_010", new Vector3( 9601.52441f, 98230.7266f, -9.96013069f ), new Vector3( 9458.88672f, 98298.9297f, 5.95356131f ) ),
		Node( "taxi_011", new Vector3( -2898.80249f, 110585.68f, 500.017456f ), new Vector3( -2925.05981f, 110756.438f, 515.946594f ) ),
		Node( "taxi_012", new Vector3( -5806.54736f, 123792.203f, -9.95880497f ), new Vector3( -5671.67432f, 123754.422f, 5.9467454f ) ),
		Node( "taxi_013", new Vector3( -13248.2314f, 127323.617f, -9.9587841f ), new Vector3( -13196.8564f, 127188.492f, 5.9467864f ) ),
		Node( "taxi_014", new Vector3( -16268.5947f, 128031.961f, 2.39313889f ), new Vector3( -16260.7666f, 128213.477f, 12.3932486f ) ),
		Node( "taxi_015", new Vector3( -36991.7773f, 129245.781f, -1.84979534f ), new Vector3( -36988.0781f, 129390.25f, 14.0432673f ) ),
		Node( "taxi_016", new Vector3( -39337.6289f, 125375.805f, -8.49910498f ), new Vector3( -39484.2148f, 125378.492f, 7.41034698f ) ),
		Node( "taxi_017", new Vector3( -40298.1875f, 112771.227f, -12.0138993f ), new Vector3( -40487.5117f, 112762.562f, 6.58258104f ) ),
		Node( "taxi_018", new Vector3( -46599.2734f, 91687.8047f, 171.568512f ), new Vector3( -46447.7656f, 91648.2188f, 186.591171f ) ),
		Node( "taxi_019", new Vector3( -43341.0586f, 89142.3125f, 126.939194f ), new Vector3( -43388.5625f, 89303.2266f, 142.8452f ) ),
		Node( "taxi_020", new Vector3( -48302.0117f, 74459.2109f, 304.465759f ), new Vector3( -48069.0938f, 74499.2969f, 320.355591f ) ),
		Node( "taxi_021", new Vector3( -58974.3672f, 64279.7617f, 90.0525055f ), new Vector3( -58849.707f, 64298.1953f, 105.72036f ) ),
		Node( "taxi_022", new Vector3( -64880.1406f, 50040.2695f, 506.825378f ), new Vector3( -64714.957f, 49884.1484f, 521.396057f ) ),
		Node( "taxi_023", new Vector3( -54582.0664f, 52127.9844f, 540.788635f ), new Vector3( -54533.0312f, 52403.3047f, 550.700745f ) ),
		Node( "taxi_024", new Vector3( -54772.9141f, 47905.6719f, 534.136292f ), new Vector3( -54758.1875f, 47678.9961f, 544.117615f ) ),
		Node( "taxi_025", new Vector3( -44844.9062f, 49266.5586f, 542.668701f ), new Vector3( -44823.4102f, 49404.7656f, 558.569092f ) ),
		Node( "taxi_026", new Vector3( -26787.3535f, 47667.9766f, 541.222351f ), new Vector3( -26751.2207f, 47514.9727f, 557.127869f ) ),
		Node( "taxi_027", new Vector3( -6549.396f, 49726.4414f, 233.402145f ), new Vector3( -6587.5083f, 49573.1016f, 249.197617f ) ),
		Node( "taxi_028", new Vector3( 155.506607f, 41123.3359f, 248.81366f ), new Vector3( 74.5920334f, 41024.168f, 261.473358f ) ),
		Node( "taxi_029", new Vector3( 15921.9414f, 30426.2285f, -9.05984259f ), new Vector3( 16058.8076f, 30338.2793f, 6.79795647f ) ),
		Node( "taxi_030", new Vector3( 25624.5371f, 19505.082f, -229.680023f ), new Vector3( 25774.7852f, 19597.584f, -213.905411f ) ),
		Node( "taxi_031", new Vector3( 27250.791f, -46264.7617f, -281.798981f ), new Vector3( 27173.8867f, -46105.6367f, -271.647003f ) ),
		Node( "taxi_032", new Vector3( 27056.748f, -79128.0234f, 3693.17871f ), new Vector3( 27040.2207f, -79476.7031f, 3679.65161f ) ),
		Node( "taxi_033", new Vector3( 14757.1416f, -91978.5859f, 3943.73486f ), new Vector3( 15002.8105f, -91975.7031f, 3953.8269f ) ),
		Node( "taxi_034", new Vector3( -17857.4277f, -100773.156f, 3707.72534f ), new Vector3( -17988.8027f, -100916.531f, 3723.0354f ) ),
		Node( "taxi_035", new Vector3( -26493f, -102242.406f, 3772.23096f ), new Vector3( -26617.6953f, -102092.484f, 3788.1333f ) ),
		Node( "taxi_036", new Vector3( -35653.9258f, -112456.898f, 3786.57129f ), new Vector3( -35766.3125f, -112643.195f, 3804.67944f ) ),
		Node( "taxi_037", new Vector3( -23682.3965f, -95700.1094f, 3730.9729f ), new Vector3( -23642.125f, -95490.7109f, 3746.62866f ) ),
		Node( "taxi_038", new Vector3( -63467.0781f, -111974.828f, 3301.09033f ), new Vector3( -63674.1875f, -111793.258f, 3310.87256f ) ),
		Node( "taxi_039", new Vector3( -59889.2969f, -116910.969f, 3977.3855f ), new Vector3( -59915.0938f, -117090.055f, 3988.10815f ) ),
		Node( "taxi_040", new Vector3( -64941.8125f, -152020.906f, 14276.1416f ), new Vector3( -65025.6875f, -152207.156f, 14286.1426f ) ),
		Node( "taxi_041", new Vector3( -24556.6582f, -134542.094f, 9723.30566f ), new Vector3( -24494.5723f, -134220.5f, 9728.52441f ) ),
		Node( "taxi_042", new Vector3( -63679.2305f, -16336.0859f, 5049.17188f ), new Vector3( -63880.4922f, -16221.29f, 5065.36182f ) ),
		Node( "taxi_043", new Vector3( -10325.2295f, -44763.9023f, 3110.66724f ), new Vector3( -10538.1084f, -44686.7617f, 3126.54199f ) ),
		Node( "taxi_044", new Vector3( 26058.2773f, -15238.2256f, 1724.79089f ), new Vector3( 26254.7578f, -15214.7549f, 1743.01514f ) ),
		Node( "taxi_045", new Vector3( -46382.6406f, -49904.9414f, 2960.11816f ), new Vector3( -46374.0625f, -49696.7422f, 2970.62695f ) ),
		Node( "taxi_046", new Vector3( -139163.156f, -109237.805f, 17080.4043f ), new Vector3( -138992.594f, -109101.672f, 17090.293f ) ),
		Node( "taxi_047", new Vector3( -126710.102f, -141183.766f, 17874.7441f ), new Vector3( -126519.359f, -141125.359f, 17884.3301f ) ),
		Node( "taxi_048", new Vector3( -121498.406f, -52301.1367f, 10684.041f ), new Vector3( -121665.289f, -52229f, 10703.5605f ) ),
		Node( "taxi_049", new Vector3( -129724.867f, -37593.8125f, 12882.1982f ), new Vector3( -129972.422f, -37630.5508f, 12892.4951f ) ),
		Node( "taxi_050", new Vector3( -28723.7461f, 92810.1016f, -9.96009636f ), new Vector3( -28765.8711f, 92957.9609f, 5.94659519f ) )
	];

	private readonly Dictionary<Guid, TaxiRidePointSet> _taxiRidePointsByDriver = [];
	private readonly HashSet<Guid> _taxiNewbieRoutingDrivers = [];
	private float _taxiRidePointPollAccumulator;
	private GameObject _taxiRideRuntimeRoot;
	private GameObject _taxiRideDebugRoot;

	[ConCmd( "taxidebug", ConVarFlags.Server, Help = "Show all taxi route points and Terry NPCs. Usage: taxidebug 1 or taxidebug 0. Developer only." )]
	private static void TaxiDebugCommand( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( !Application.CheatsEnabled )
			return;

		var manager = Current;
		if ( manager is null )
			return;

		var enabled = state != 0;
		manager.SetTaxiDebugEnabled( enabled, source );
		source.SendLog( LogLevel.Info, enabled ? "taxidebug: enabled." : "taxidebug: disabled." );
	}

	private void TaxiRidePointRuntimeTick()
	{
		if ( !Networking.IsHost || Scene is null || !Scene.IsValid || Scene.IsEditor )
			return;

		_taxiRidePointPollAccumulator += Time.Delta;
		if ( _taxiRidePointPollAccumulator < TaxiRidePointPollInterval )
			return;

		_taxiRidePointPollAccumulator = 0f;
		SyncTaxiRidePointsForActiveDrivers();
	}

	private void SyncTaxiRidePointsForActiveDrivers()
	{
		var activeDrivers = new HashSet<Guid>();
		var positionHintByDriver = new Dictionary<Guid, Vector3>();

		foreach ( var car in Scene.GetAllComponents<VeloxNeoCar>() )
		{
			if ( !car.IsValid() || !car.TaxiMode )
				continue;

			if ( !TryGetTaxiDriverId( car, out var driverKey ) )
				continue;

			activeDrivers.Add( driverKey );
			positionHintByDriver[driverKey] = car.WorldPosition;
			if ( !_taxiRidePointsByDriver.ContainsKey( driverKey ) )
				_taxiRidePointsByDriver[driverKey] = CreateTaxiRidePointSet( driverKey, car.WorldPosition );
		}

		foreach ( var passenger in Scene.GetAllComponents<TaxiPassengerNpc>() )
		{
			if ( !passenger.IsValid() )
				continue;

			var st = passenger.State;
			if ( st != TaxiPassengerState.Waiting
				&& st != TaxiPassengerState.WalkingToCar
				&& st != TaxiPassengerState.Riding )
				continue;

			var id = passenger.AssignedDriverId;
			if ( id == Guid.Empty )
				continue;

			if ( !HasActiveTaxiForDriver( id ) )
				continue;

			activeDrivers.Add( id );
			if ( positionHintByDriver.ContainsKey( id ) )
				continue;

			if ( st == TaxiPassengerState.Riding
				&& passenger.GameObject.Components.TryGet<VeloxNeoCar>( out var riderCar, FindMode.EverythingInSelfAndAncestors )
				&& riderCar.IsValid() )
				positionHintByDriver[id] = riderCar.WorldPosition;
			else
				positionHintByDriver[id] = passenger.WorldPosition;
		}

		foreach ( var driverId in activeDrivers )
		{
			if ( _taxiRidePointsByDriver.ContainsKey( driverId ) )
				continue;

			if ( positionHintByDriver.TryGetValue( driverId, out var pos ) )
				_taxiRidePointsByDriver[driverId] = CreateTaxiRidePointSet( driverId, pos );
		}

		foreach ( var driverId in _taxiRidePointsByDriver.Keys.ToArray() )
		{
			if ( activeDrivers.Contains( driverId ) )
				continue;

			DestroyTaxiRidePointSet( driverId );
		}
	}

	public void CompleteTaxiRideForDriver( Guid driverId, VeloxNeoCar car )
	{
		if ( !Networking.IsHost || driverId == Guid.Empty || !car.IsValid() )
			return;

		DestroyTaxiRidePointSet( driverId, destroyPassengers: false );
		_taxiNewbieRoutingDrivers.Remove( driverId );

		if ( car.TaxiMode && car.Driver?.Network.Owner?.Id == driverId )
			_taxiRidePointsByDriver[driverId] = CreateTaxiRidePointSet( driverId, car.WorldPosition );
	}

	public void SetTaxiNewbieRouting( Connection source, bool enabled )
	{
		if ( !Networking.IsHost || source is null )
			return;

		if ( enabled && IsLikelyOnboardingNewbie( source ) )
		{
			_taxiNewbieRoutingDrivers.Add( source.Id );
			return;
		}

		_taxiNewbieRoutingDrivers.Remove( source.Id );
	}

	public void ClearTaxiRideForDriver( Guid driverId )
	{
		if ( !Networking.IsHost || driverId == Guid.Empty )
			return;

		_taxiNewbieRoutingDrivers.Remove( driverId );
		DestroyTaxiRidePointSet( driverId );
		DestroyTaxiRidePointsForDriver( driverId );
		DestroyTaxiPassengersForDriver( driverId );
		DestroyTaxiRuntimeRootIfUnused();
	}

	private bool HasActiveTaxiForDriver( Guid driverId )
	{
		if ( driverId == Guid.Empty )
			return false;

		foreach ( var car in Scene.GetAllComponents<VeloxNeoCar>() )
		{
			if ( !car.IsValid() || !car.TaxiMode )
				continue;

			if ( TryGetTaxiDriverId( car, out var carDriverId ) && carDriverId == driverId )
				return true;
		}

		return false;
	}

	private static bool TryGetTaxiDriverId( VeloxNeoCar car, out Guid driverId )
	{
		driverId = Guid.Empty;
		if ( !car.IsValid() )
			return false;

		var owner = car.Driver?.Network.Owner;
		if ( owner is not null )
		{
			driverId = owner.Id;
			return driverId != Guid.Empty;
		}

		var root = car.GameObject.Root;
		var ownable = root?.Components.Get<Ownable>();
		if ( ownable?.Owner is not null )
		{
			driverId = ownable.Owner.Id;
			return driverId != Guid.Empty;
		}

		if ( root?.Network.Owner is not null )
		{
			driverId = root.Network.Owner.Id;
			return driverId != Guid.Empty;
		}

		if ( car.HasTaxiPassenger )
		{
			driverId = car.TaxiPassengerOwnerId;
			return driverId != Guid.Empty;
		}

		return false;
	}

	private static bool IsLikelyOnboardingNewbie( Connection source )
	{
		var steamId = source.SteamId.Value;
		return !PlayerStatsHttp.LastSnapshot.TryGetValue( (long)steamId, out var row )
			|| row.OnboardingStep < OnboardingFlow.CompletedStep;
	}

	private TaxiRidePointSet CreateTaxiRidePointSet( Guid driverId, Vector3 taxiPosition )
	{
		var root = EnsureTaxiRideRuntimeRoot();
		var pickupNode = PickPickupNode( taxiPosition );
		var destinationNode = PickDestinationNode( pickupNode, _taxiNewbieRoutingDrivers.Contains( driverId ) );
		var startId = $"{pickupNode.Id}_pickup_{driverId:N}";
		var finishId = $"{destinationNode.Id}_dropoff_{driverId:N}";

		var start = CreateTaxiRidePointObject(
			$"taxi_ride_start_{driverId:N}",
			pickupNode.Position,
			startId,
			finishId,
			isPickupPoint: true,
			driverId,
			pickupNode.PassengerWaitPosition,
			pickupNode.PassengerWaitRotation,
			pickupNode.WalkAwayOffset,
			root );

		var finish = CreateTaxiRidePointObject(
			$"taxi_ride_finish_{driverId:N}",
			destinationNode.Position,
			finishId,
			startId,
			isPickupPoint: false,
			driverId,
			destinationNode.PassengerWaitPosition,
			destinationNode.PassengerWaitRotation,
			destinationNode.WalkAwayOffset,
			root );

		return new TaxiRidePointSet( start, finish );
	}

	private static TaxiRouteNode PickPickupNode( Vector3 taxiPosition )
	{
		var nodes = GetEnabledTaxiRouteNodes()
			.OrderBy( node => (node.Position - taxiPosition).LengthSquared )
			.Take( 3 )
			.ToArray();

		return nodes.Length > 0 ? nodes[Random.Shared.Int( 0, nodes.Length - 1 )] : TaxiRouteNodes[0];
	}

	private static TaxiRouteNode PickDestinationNode( TaxiRouteNode pickupNode, bool newbieRouting )
	{
		var candidates = GetEnabledTaxiRouteNodes()
			.Where( node => node.Id != pickupNode.Id )
			.OrderBy( node => (node.Position - pickupNode.Position).LengthSquared )
			.ToArray();

		if ( candidates.Length == 0 )
			return pickupNode;

		if ( newbieRouting )
		{
			var nearbyCandidates = candidates.Skip( 1 ).Take( 9 ).ToArray();
			if ( nearbyCandidates.Length > 0 )
				return nearbyCandidates[Random.Shared.Int( 0, nearbyCandidates.Length - 1 )];
		}

		var totalWeight = 0;
		var weights = new int[candidates.Length];
		for ( var i = 0; i < candidates.Length; i++ )
		{
			var rank = i + 1;
			var weight = rank is >= 5 and <= 25 ? 2 : 1;
			weights[i] = weight;
			totalWeight += weight;
		}

		var roll = Random.Shared.Int( 1, totalWeight );
		for ( var i = 0; i < candidates.Length; i++ )
		{
			roll -= weights[i];
			if ( roll <= 0 )
				return candidates[i];
		}

		return candidates[^1];
	}

	private static IEnumerable<TaxiRouteNode> GetEnabledTaxiRouteNodes()
	{
		return TaxiRouteNodes.Where( node => node.Enabled );
	}

	private static TaxiRouteNode Node( string id, Vector3 position, Vector3 passengerWaitPosition )
		=> new( id, true, position, passengerWaitPosition, FacePoint( passengerWaitPosition, position ), new Vector3( 0f, 420f, 0f ) );

	private static Rotation FacePoint( Vector3 from, Vector3 to )
	{
		var direction = (to - from).WithZ( 0f ).Normal;
		return Rotation.LookAt( direction, Vector3.Up );
	}

	private GameObject EnsureTaxiRideRuntimeRoot()
	{
		if ( _taxiRideRuntimeRoot.IsValid() )
			return _taxiRideRuntimeRoot;

		_taxiRideRuntimeRoot = new GameObject( true, "TaxiRideObjects Runtime" );
		_taxiRideRuntimeRoot.Tags.Add( "taxi" );
		_taxiRideRuntimeRoot.NetworkSpawn( true, null );
		return _taxiRideRuntimeRoot;
	}

	private static GameObject CreateTaxiRidePointObject(
		string name,
		Vector3 position,
		string pointId,
		string destinationPointId,
		bool isPickupPoint,
		Guid driverId,
		Vector3 passengerWaitPosition,
		Rotation passengerWaitRotation,
		Vector3 walkAwayOffset,
		GameObject parent,
		bool debugOnly = false )
	{
		var go = new GameObject( true, name );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.Identity;
		go.WorldScale = TaxiRidePointScale;
		go.Tags.Add( "taxi" );

		if ( parent.IsValid() )
			go.Parent = parent;

		var point = go.Components.Create<TaxiRidePoint>();
		point.PointId = pointId;
		point.DestinationPointId = destinationPointId;
		point.IsPickupPoint = isPickupPoint;
		point.AssignedDriverId = driverId;
		point.DebugOnly = debugOnly;
		point.PassengerWaitPosition = passengerWaitPosition;
		point.PassengerWaitRotation = passengerWaitRotation;
		point.WalkAwayOffset = walkAwayOffset;
		point.TriggerRadius = TaxiRidePointTriggerRadius;
		point.TriggerHalfHeight = TaxiRidePointTriggerHalfHeight;
		point.StationarySpeedKmh = 8f;
		point.PassengerExitSpeedKmh = 5f;
		point.ModelPath = "models/map/cylinder_wide.vmdl";
		point.CylinderMaterialPath = "models/map/speedtrap.vmat";
		point.ModelScale = 8f;
		point.MaxRenderDistance = 11800f;
		point.Tint = new Color( 1f, 0.92f, 0.1f, 0.78f );

		go.NetworkSpawn( true, null );
		return go;
	}

	private void SetTaxiDebugEnabled( bool enabled, Connection source )
	{
		ClearTaxiDebug();

		if ( !enabled || source is null )
			return;

		_taxiRideDebugRoot = new GameObject( true, "TaxiRideObjects Debug" );
		_taxiRideDebugRoot.Tags.Add( "taxi" );
		_taxiRideDebugRoot.NetworkSpawn( true, null );

		foreach ( var node in GetEnabledTaxiRouteNodes() )
		{
			var pointId = $"{node.Id}_debug";
			CreateTaxiRidePointObject(
				$"taxi_debug_point_{node.Id}",
				node.Position,
				pointId,
				"",
				isPickupPoint: true,
				source.Id,
				node.PassengerWaitPosition,
				node.PassengerWaitRotation,
				node.WalkAwayOffset,
				_taxiRideDebugRoot,
				debugOnly: true );

			CreateTaxiDebugPassenger( node, pointId, source.Id );
		}
	}

	private void ClearTaxiDebug()
	{
		if ( _taxiRideDebugRoot.IsValid() )
			_taxiRideDebugRoot.Destroy();

		_taxiRideDebugRoot = null;
	}

	private void CreateTaxiDebugPassenger( TaxiRouteNode node, string pointId, Guid driverId )
	{
		var go = new GameObject( true, $"taxi_debug_passenger_{node.Id}" );
		go.WorldPosition = node.PassengerWaitPosition;
		go.WorldRotation = node.PassengerWaitRotation;
		go.Tags.Add( "npc" );

		if ( _taxiRideDebugRoot.IsValid() )
			go.Parent = _taxiRideDebugRoot;

		go.Components.Create<NavMeshAgent>();
		go.Components.Create<BoxCollider>();

		var passenger = go.Components.Create<Sandbox.Npcs.Taxi.TaxiPassengerNpc>();
		passenger.Configure( pointId, "", driverId, node.PassengerWaitPosition, node.PassengerWaitRotation, node.Position + node.WalkAwayOffset );

		go.NetworkSpawn( true, null );
	}

	private void DestroyTaxiRidePointSet( Guid driverId, bool destroyPassengers = true )
	{
		if ( !_taxiRidePointsByDriver.Remove( driverId, out var set ) )
			return;

		if ( set.Start.IsValid() )
			set.Start.Destroy();

		if ( set.Finish.IsValid() )
			set.Finish.Destroy();

		if ( destroyPassengers )
			DestroyTaxiPassengersForDriver( driverId );

		DestroyTaxiRuntimeRootIfUnused();
	}

	private void DestroyTaxiPassengersForDriver( Guid driverId )
	{
		foreach ( var passenger in Scene.GetAllComponents<Sandbox.Npcs.Taxi.TaxiPassengerNpc>() )
		{
			if ( passenger.IsValid() && passenger.AssignedDriverId == driverId )
				passenger.GameObject.Destroy();
		}
	}

	private void DestroyTaxiRidePointsForDriver( Guid driverId )
	{
		foreach ( var point in Scene.GetAllComponents<TaxiRidePoint>() )
		{
			if ( point.IsValid() && point.AssignedDriverId == driverId && !point.DebugOnly )
				point.GameObject.Destroy();
		}
	}

	private void DestroyTaxiRuntimeRootIfUnused()
	{
		if ( _taxiRidePointsByDriver.Count == 0 && _taxiRideRuntimeRoot.IsValid() )
		{
			_taxiRideRuntimeRoot.Destroy();
			_taxiRideRuntimeRoot = null;
		}
	}

	private readonly record struct TaxiRidePointSet( GameObject Start, GameObject Finish );
	private readonly record struct TaxiRouteNode( string Id, bool Enabled, Vector3 Position, Vector3 PassengerWaitPosition, Rotation PassengerWaitRotation, Vector3 WalkAwayOffset );
}
