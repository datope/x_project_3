using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Npcs.Taxi;
using Sandbox.UI;
using VeloxNeo.Driving;

[Title( "Taxi Ride Point" )]
[Category( "Map" )]
[Icon( "local_taxi" )]
public sealed class TaxiRidePoint : Component
{
	private const string DefaultModelPath = "models/map/cylinder_wide.vmdl";
	private const float CylinderVisualDropFromAnchor = 20f;
	private const float CylinderVisualRaiseFromAnchor = 15f;
	private const float SidewalkProbeDistance = 220f;
	private const float PassengerExitSideDistance = 75f;
	private const float PassengerExitBackDistance = 20f;

	[Property, Group( "Route" )] public string PointId { get; set; } = "taxi_start";
	[Property, Group( "Route" )] public string DestinationPointId { get; set; } = "taxi_finish";
	[Property, Group( "Route" )] public bool IsPickupPoint { get; set; } = true;
	[Property, Sync( SyncFlags.FromHost ), Group( "Route" )] public Guid AssignedDriverId { get; set; }
	[Property, Sync( SyncFlags.FromHost ), Group( "Route" )] public bool DebugOnly { get; set; }
	[Property, Group( "Passenger" )] public Vector3 PassengerWaitPosition { get; set; }
	[Property, Group( "Passenger" )] public Rotation PassengerWaitRotation { get; set; } = Rotation.Identity;
	[Property, Group( "Passenger" )] public Vector3 WalkAwayOffset { get; set; } = new( 420f, 420f, 0f );

	[Property, Group( "Zone" )] public float TriggerRadius { get; set; } = 900f;
	[Property, Group( "Zone" )] public float TriggerHalfHeight { get; set; } = 700f;
	[Property, Group( "Zone" )] public float StationarySpeedKmh { get; set; } = 8f;
	[Property, Group( "Zone" )] public float PassengerExitSpeedKmh { get; set; } = 5f;

	[Property, Group( "Visual" )] public string ModelPath { get; set; } = DefaultModelPath;
	[Property, Group( "Visual" )] public string CylinderMaterialPath { get; set; } = "models/map/speedtrap.vmat";
	[Property, Group( "Visual" )] public float ModelScale { get; set; } = 8f;
	[Property, Group( "Visual" )] public Color Tint { get; set; } = new( 1f, 0.92f, 0.1f, 0.78f );
	[Property, Group( "Visual" )] public float MaxRenderDistance { get; set; } = 11800f;

	private GameObject _visual;
	private ModelRenderer _renderer;
	private MinimapIcon _minimapIcon;
	private TimeSince _lastVehiclePoll;
	private readonly Dictionary<Guid, double> _nextSlowDownNoticeTime = [];

	private float StationarySpeed => StationarySpeedKmh / 3.6f * 39.3701f;
	private float PassengerExitSpeed => PassengerExitSpeedKmh / 3.6f * 39.3701f;

	private Vector3 GetCylinderVisualWorldPosition()
		=> WorldPosition + Vector3.Down * CylinderVisualDropFromAnchor + Vector3.Up * CylinderVisualRaiseFromAnchor;

	protected override void OnStart()
	{
		CreateVisual();
		EnsureMinimapIcon();
	}

	protected override void OnUpdate()
	{
		UpdateVisual();
		UpdateMinimapIcon();

		if ( DebugOnly )
			return;

		if ( !Networking.IsHost || Scene.IsEditor || !Game.IsPlaying )
			return;

		if ( _lastVehiclePoll < 0.15f )
			return;

		_lastVehiclePoll = 0;
		TickVehicles();
	}

	public void GetPassengerDropOff( VeloxNeoCar car, out Vector3 exitPosition, out Vector3 walkAwayDirection )
	{
		if ( !car.IsValid() )
		{
			exitPosition = WorldPosition;
			walkAwayDirection = WorldRotation.Right.WithZ( 0f ).Normal;
			return;
		}

		var right = car.WorldRotation.Right.WithZ( 0f ).Normal;
		var forward = car.WorldRotation.Forward.WithZ( 0f ).Normal;
		var rightProbe = TraceGround( car.WorldPosition + right * SidewalkProbeDistance );
		var leftProbe = TraceGround( car.WorldPosition - right * SidewalkProbeDistance );

		var exitSide = rightProbe.z >= leftProbe.z ? right : -right;
		walkAwayDirection = exitSide;
		exitPosition = TraceGround( car.WorldPosition + exitSide * PassengerExitSideDistance - forward * PassengerExitBackDistance );
	}

	private Vector3 TraceGround( Vector3 position )
	{
		var start = position + Vector3.Up * 220f;
		var tr = Scene.Trace
			.Ray( start, start + Vector3.Down * 700f )
			.WithoutTags( "npc", "player" )
			.Run();

		return tr.Hit ? tr.HitPosition + Vector3.Up * 2f : position;
	}

	private void TickVehicles()
	{
		CleanupPassengersWithoutActiveTaxi();
		EnsureWaitingPassengersForActiveTaxis();

		foreach ( var car in Scene.GetAllComponents<VeloxNeoCar>() )
		{
			if ( !IsVehicleInZone( car ) )
				continue;

			if ( TryDropOffPassenger( car ) )
				continue;
		}
	}

	public static bool TryGetLocalTaxiDriverId( Scene scene, out Guid driverId )
	{
		driverId = Guid.Empty;

		if ( scene is null || !scene.IsValid || SceneIsEditorOrNotPlaying( scene ) )
			return false;

		var player = Player.FindLocalPlayer();
		var controller = player?.Controller;
		if ( !controller.IsValid() )
			return false;

		var chair = scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == controller );
		if ( !chair.IsValid() )
			return false;

		var car = chair.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndAncestors );
		if ( !car.IsValid() || !car.TaxiMode || controller.Network.Owner is not { } owner )
			return false;

		driverId = owner.Id;
		return true;
	}

	public static bool TryGetLocalConnectionOwnerId( Scene scene, out Guid ownerId )
	{
		ownerId = Guid.Empty;

		if ( scene is null || !scene.IsValid || SceneIsEditorOrNotPlaying( scene ) )
			return false;

		var player = Player.FindLocalPlayer();
		if ( player?.Network.Owner is not { } owner )
			return false;

		ownerId = owner.Id;
		return ownerId != Guid.Empty;
	}

	private static bool SceneIsEditorOrNotPlaying( Scene scene ) => scene.IsEditor || !Game.IsPlaying;

	public static bool IsLocalCallPassengerAvailable()
	{
		var player = Player.FindLocalPlayer();
		var controller = player?.Controller;
		if ( player?.Scene is null || !controller.IsValid() || controller.Network.Owner is not { } owner )
			return false;

		foreach ( var point in player.Scene.GetAllComponents<TaxiRidePoint>() )
		{
			if ( point.IsValid() && point.CanCallPassengerForLocalVehicle( owner.Id ) )
				return true;
		}

		return false;
	}

	public static bool TryGetLocalTargetPoint( Scene scene, out TaxiRidePoint targetPoint )
	{
		targetPoint = null;

		if ( scene is null || !scene.IsValid || SceneIsEditorOrNotPlaying( scene ) )
			return false;

		foreach ( var point in scene.GetAllComponents<TaxiRidePoint>() )
		{
			if ( point.IsValid() && point.IsLocalTargetPoint() )
			{
				targetPoint = point;
				return true;
			}
		}

		return false;
	}

	public string TargetTitle => IsPickupPoint ? "Pick Up Passenger" : "Drop Off Passenger";

	private bool CanCallPassengerForLocalVehicle( Guid driverId )
	{
		if ( !TryGetLocalTaxiVehicle( Scene, out var car ) || car.HasTaxiPassenger )
			return false;

		if ( !IsStoppedVehicleInZone( car ) )
			return false;

		var passenger = Scene.GetAllComponents<TaxiPassengerNpc>()
			.FirstOrDefault( x => x.IsValid() && x.CanBePickedUpBy( driverId, PointId ) );

		return passenger.IsValid();
	}

	public static bool TryGetLocalTaxiVehicle( Scene scene, out VeloxNeoCar car )
	{
		car = null;

		if ( scene is null || !scene.IsValid || SceneIsEditorOrNotPlaying( scene ) )
			return false;

		var player = Player.FindLocalPlayer();
		var controller = player?.Controller;
		if ( !controller.IsValid() )
			return false;

		var chair = scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == controller );
		if ( !chair.IsValid() )
			return false;

		car = chair.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndAncestors );
		return car.IsValid() && car.TaxiMode;
	}

	private void EnsureWaitingPassengersForActiveTaxis()
	{
		if ( !IsPickupPoint )
			return;

		foreach ( var car in Scene.GetAllComponents<VeloxNeoCar>() )
		{
			if ( !car.IsValid() || !car.TaxiMode || car.HasTaxiPassenger )
				continue;

			var driver = car.Driver;
			var owner = driver?.Network.Owner;
			if ( owner is null )
				continue;

			if ( AssignedDriverId != Guid.Empty && AssignedDriverId != owner.Id )
				continue;

			GetOrCreatePassengerFor( owner );
		}
	}

	private void CleanupPassengersWithoutActiveTaxi()
	{
		foreach ( var passenger in Scene.GetAllComponents<TaxiPassengerNpc>() )
		{
			if ( !passenger.IsValid() || passenger.PickupPointId != PointId )
				continue;

			if ( HasActiveTaxiFor( passenger.AssignedDriverId ) )
				continue;

			passenger.GameObject.Destroy();
		}
	}

	private bool HasActiveTaxiFor( Guid driverId )
	{
		if ( driverId == Guid.Empty )
			return false;

		foreach ( var car in Scene.GetAllComponents<VeloxNeoCar>() )
		{
			if ( !car.IsValid() || !car.TaxiMode )
				continue;

			var driver = car.Driver;
			var owner = driver?.Network.Owner;
			if ( owner is not null && owner.Id == driverId )
				return true;

			var root = car.GameObject.Root;
			var ownable = root?.Components.Get<Ownable>();
			if ( ownable?.Owner?.Id == driverId || root?.Network.Owner?.Id == driverId )
				return true;

			if ( car.HasTaxiPassengerAssignedTo( driverId ) )
				return true;
		}

		return false;
	}

	public bool TryCallPassengerFor( VeloxNeoCar car )
	{
		if ( !Networking.IsHost || !IsPickupPoint || !IsStoppedVehicleInZone( car ) || car.HasTaxiPassenger || !car.TaxiMode )
			return false;

		var driver = car.Driver;
		var owner = driver?.Network.Owner;
		if ( owner is null )
			return false;

		if ( AssignedDriverId != Guid.Empty && AssignedDriverId != owner.Id )
			return false;

		var passenger = FindWaitingPassengerFor( owner );
		if ( !passenger.IsValid() )
			return false;

		passenger.ConfirmPickup( car, this );
		return true;
	}

	private bool TryDropOffPassenger( VeloxNeoCar car )
	{
		if ( !car.HasTaxiPassenger )
			return false;

		if ( !car.HasTaxiPassengerForDestination( PointId ) )
			return false;

		var driver = car.Driver;
		var owner = driver?.Network.Owner;
		if ( owner is null )
			return false;

		if ( AssignedDriverId != Guid.Empty && AssignedDriverId != owner.Id )
			return false;

		if ( car.Controller is { IsValid: true } && car.Controller.TotalSpeed > PassengerExitSpeed )
		{
			ShowSlowDownNoticeThrottled( owner );
			return true;
		}

		return car.TryDropOffTaxiPassenger( this );
	}

	private void ShowSlowDownNoticeThrottled( Connection owner )
	{
		if ( owner is null )
			return;

		if ( _nextSlowDownNoticeTime.TryGetValue( owner.Id, out var nextTime ) && Time.Now < nextTime )
			return;

		_nextSlowDownNoticeTime[owner.Id] = Time.Now + 2.0;

		using ( Rpc.FilterInclude( owner ) )
		{
			ShowTaxiPassengerNotice( "Please slow down so the passenger can get out." );
		}
	}

	[Rpc.Broadcast]
	private static void ShowTaxiPassengerNotice( string message )
	{
		if ( Application.IsDedicatedServer )
			return;

		Sandbox.UI.Notices.AddNotice( "!", Color.Yellow, message, 4f );
	}

	public bool IsStoppedVehicleInZone( VeloxNeoCar car )
	{
		if ( !car.IsValid() )
			return false;

		if ( car.Controller is not { IsValid: true } || car.Controller.TotalSpeed > StationarySpeed )
			return false;

		if ( !car.Driver.IsValid() )
			return false;

		return IsObjectInZone( car.GameObject.Root );
	}

	private bool IsVehicleInZone( VeloxNeoCar car )
	{
		if ( !car.IsValid() )
			return false;

		if ( !car.Driver.IsValid() )
			return false;

		return IsObjectInZone( car.GameObject.Root );
	}

	private bool IsObjectInZone( GameObject target )
	{
		if ( !target.IsValid() )
			return false;

		if ( _renderer is not { IsValid: true } )
			return false;

		return BoundsIntersectsVisualCylinder( target.GetBounds(), _renderer.Bounds );
	}

	private static bool BoundsIntersectsVisualCylinder( BBox targetBounds, BBox visualBounds )
	{
		var center = visualBounds.Center;
		var extents = visualBounds.Extents;
		var radius = MathF.Max( extents.x, extents.y );

		if ( targetBounds.Maxs.z < visualBounds.Mins.z || targetBounds.Mins.z > visualBounds.Maxs.z )
			return false;

		var qx = Math.Clamp( center.x, targetBounds.Mins.x, targetBounds.Maxs.x );
		var qy = Math.Clamp( center.y, targetBounds.Mins.y, targetBounds.Maxs.y );
		var ex = center.x - qx;
		var ey = center.y - qy;
		return ex * ex + ey * ey <= radius * radius;
	}

	private TaxiPassengerNpc GetOrCreatePassengerFor( Connection owner )
	{
		if ( !IsPickupPoint )
			return null;

		var existing = FindWaitingPassengerFor( owner );

		if ( existing.IsValid() )
			return existing;

		var go = new GameObject( true, $"taxi_passenger_{PointId}_{owner.Id}" );
		go.WorldPosition = PassengerWaitPosition;
		go.WorldRotation = PassengerWaitRotation;
		go.Tags.Add( "npc" );

		if ( GameObject.Parent.IsValid() )
			go.Parent = GameObject.Parent;

		go.Components.Create<NavMeshAgent>();
		go.Components.Create<BoxCollider>();

		var passenger = go.Components.Create<TaxiPassengerNpc>();
		passenger.Configure( PointId, DestinationPointId, owner.Id, PassengerWaitPosition, PassengerWaitRotation, WorldPosition + WalkAwayOffset );

		go.NetworkSpawn( true, null );
		return passenger;
	}

	private TaxiPassengerNpc FindWaitingPassengerFor( Connection owner )
	{
		return Scene.GetAllComponents<TaxiPassengerNpc>()
			.FirstOrDefault( passenger => passenger.IsValid()
				&& passenger.CanBePickedUpBy( owner.Id, PointId ) );
	}

	private void CreateVisual()
	{
		_visual = new GameObject( true, "taxi_ride_point_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.WorldPosition = GetCylinderVisualWorldPosition();
		_visual.LocalRotation = Rotation.Identity;
		_visual.LocalScale = ModelScale;

		_renderer = _visual.Components.Create<ModelRenderer>();
		_renderer.Model = Model.Load( ModelPath );
		_renderer.Tint = Tint;
		ApplyCylinderMaterial();
	}

	private void UpdateVisual()
	{
		if ( _renderer is not { IsValid: true } )
			return;

		var show = DebugOnly || Scene.IsEditor && !Game.IsPlaying;
		var camera = Scene.Camera;
		if ( !show && IsLocalTargetPoint() && camera.IsValid() )
		{
			var maxDistanceSq = MaxRenderDistance * MaxRenderDistance;
			show = (WorldPosition - camera.WorldPosition).LengthSquared < maxDistanceSq;
		}

		if ( _visual.IsValid() )
		{
			_visual.WorldPosition = GetCylinderVisualWorldPosition();
			_visual.Enabled = Networking.IsHost || show;
		}

		_renderer.Enabled = show;
	}

	private void ApplyCylinderMaterial()
	{
		if ( string.IsNullOrWhiteSpace( CylinderMaterialPath ) || _renderer is not { IsValid: true } )
			return;

		var material = Material.Load( CylinderMaterialPath.TrimStart( '/' ) );
		if ( material.IsValid && _renderer.Model.IsValid() && _renderer.Model.Materials.Any() )
			_renderer.Materials.SetOverride( 0, material );
	}

	private void EnsureMinimapIcon()
	{
		_minimapIcon = Components.Get<MinimapIcon>( FindMode.EverythingInSelf );
		if ( !_minimapIcon.IsValid() )
			_minimapIcon = Components.Create<MinimapIcon>();

		_minimapIcon.IconPath = "ui/minimap/taxi.png";
		_minimapIcon.IconScale = 1.5f;
		_minimapIcon.Enabled = false;
	}

	private void UpdateMinimapIcon()
	{
		if ( !_minimapIcon.IsValid() )
			return;

		_minimapIcon.Enabled = DebugOnly || IsLocalTargetPoint();
	}

	public bool IsLocalTargetPoint()
	{
		if ( !TryGetLocalConnectionOwnerId( Scene, out var driverId ) )
			return false;

		if ( IsPickupPoint )
		{
			return Scene.GetAllComponents<TaxiPassengerNpc>()
				.Any( passenger => passenger.IsValid()
					&& passenger.AssignedDriverId == driverId
					&& passenger.PickupPointId == PointId
					&& passenger.State is TaxiPassengerState.Waiting or TaxiPassengerState.WalkingToCar );
		}

		return Scene.GetAllComponents<TaxiPassengerNpc>()
			.Any( passenger => passenger.IsValid()
				&& passenger.AssignedDriverId == driverId
				&& passenger.DestinationPointId == PointId
				&& passenger.IsRiding );
	}
}
