using Sandbox.Driving;
using static Sandbox.Component;

public sealed partial class Player : Component, Component.INetworkSpawn, PlayerController.IEvents, INetworkVisible
{

	private const float PartitionGridSpaceSize = 256.0f * 39.37f;

	private (int x, int y) GetCellForPosition( Vector3 position )
	{
		int xCell = (int)Math.Floor( position.x / PartitionGridSpaceSize );
		int yCell = (int)Math.Floor( position.y / PartitionGridSpaceSize );
		return (xCell, yCell);
	}

	bool INetworkVisible.IsVisibleToConnection( Connection connection, in BBox worldBounds )
	{
		if ( Networking.IsHost )
			return true;

		var player = For( connection );
		if ( !player.IsValid() )
			return true;

		var (playerCellX, playerCellY) = GetCellForPosition( player.WorldPosition );
		var (carCellX, carCellY) = GetCellForPosition( WorldPosition );
		var visible = Math.Abs( carCellX - playerCellX ) <= 1 && Math.Abs( carCellY - playerCellY ) <= 1;

		return visible;
	}

	public static bool IsWorking;

	[RequireComponent] public PlayerController Controller { get; private set; }
	public string CurrentMap { get; set; }

	private Dresser _cachedDresser;
	public Dresser Dresser => _cachedDresser ??= GetComponent<Dresser>();

	private Car _cachedVehicle;
	private bool _vehicleCacheDirty = true;
	public Car CurrentVehicle
	{
		get
		{
			if ( _vehicleCacheDirty )
			{
				_cachedVehicle = GameObject.Components.TryGet<Car>( out var veh, FindMode.EverythingInAncestors ) ? veh : null;
				_vehicleCacheDirty = false;
			}
			return _cachedVehicle;
		}
	}

	public Car NearestVehicle => VehicleManager.FindMyCar();

	private Seat _cachedSeat;
	private bool _seatCacheDirty = true;
	public Seat CurrentSeat
	{
		get
		{
			if ( _seatCacheDirty )
			{
				_cachedSeat = GameObject.Components.TryGet<Seat>( out var seat, FindMode.EverythingInAncestors ) ? seat : null;
				_seatCacheDirty = false;
			}
			return _cachedSeat;
		}
	}
	//public Car NearestVehicle
	//{
	//	get
	//	{
	//		_updateNearestVehicle = true;
	//		return field;
	//	}
	//	private set => field = value;
	//}
	//public Car CurrentVehicle
	//{
	//	get
	//	{
	//		_updateCurrentVehicle = true;
	//		return field;
	//	}
	//	private set => field = value;
	//}
	//public Seat CurrentSeat
	//{
	//	get
	//	{
	//		_updateCurrentSeat = true;
	//		return field;
	//	}
	//	private set => field = value;
	//}


	//protected override void OnUpdate()
	//{
	//	if ( _updateCurrentVehicle )
	//		CurrentVehicle = GameObject.Components.TryGet<Car>( out var veh, FindMode.EverythingInAncestors ) ? veh : null;
	//	if ( _updateNearestVehicle )
	//		NearestVehicle = VehicleManager.FindMyCar();
	//	if ( _updateCurrentSeat )
	//		CurrentSeat = GameObject.Components.TryGet<Seat>( out var seat, FindMode.EverythingInAncestors ) ? seat : null;
	//}

	Component PlayerController.IEvents.GetUsableComponent( GameObject go )
	{

		if ( go.Root.Components.TryGet<Car>( out var car ) )
			return car;
		return null;
	}

	public bool IsInAnyVehicle => CurrentVehicle.IsValid();
	public bool IsDriver => IsInAnyVehicle && CurrentVehicle.Driver == Controller;
	public bool IsPassanger => IsInAnyVehicle && CurrentVehicle.Driver != Controller;
	public bool CanEnterVehicle { get; set; } = true;

	async void INetworkSpawn.OnNetworkSpawn( Connection channel )
	{
		await Dresser.Apply();
	}

	public override void OnParentDestroy()
	{
		GameObject.SetParent( null );
	}

	[Rpc.Broadcast]
	public void ClearIk()
	{
		var renderer = Controller.Renderer;

		renderer.ClearIk( "hand_left" );
		renderer.ClearIk( "hand_right" );
		renderer.ClearIk( "foot_left" );
		renderer.ClearIk( "foot_right" );
	}

	protected override void OnParentChanged( GameObject oldParent, GameObject newParent )
	{
		_vehicleCacheDirty = true;
		_seatCacheDirty = true;
		if ( !newParent.Components.TryGet<Seat>( out var seat, FindMode.EverythingInSelfAndParent ) )
			ClearIk();
	}

	//protected override async void OnStart()
	//{
	//	if ( !IsProxy )
	//	{
	//		await TeleportManager.TeleportToMap( TeleportManager.Maps[0] );
	//	}
	//}
}
