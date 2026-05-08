using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Npcs.Layers;
using Sandbox.Utility;
using VeloxNeo.Driving;

namespace Sandbox.Npcs.Taxi;

[Title( "Taxi Passenger NPC" )]
[Category( "NPCs" )]
[Icon( "hail" )]
public sealed class TaxiPassengerNpc : Npc
{
	private const string TerryModelPath = "models/citizen/citizen.vmdl";
	private const float WalkToCarSpeed = 95f;
	private const float WalkAwaySpeed = 55f;
	private static readonly Vector3 SeatedLocalOffset = new( 9f, 0f, 4f );

	private static readonly BaseChair.AnimatorSitPose[] SeatPoses =
	[
		BaseChair.AnimatorSitPose.Chair,
		BaseChair.AnimatorSitPose.ChairCrossed,
		BaseChair.AnimatorSitPose.ChairForward
	];

	private static readonly string[] PassengerNames =
	[
		"Michael",
		"David",
		"James",
		"Robert",
		"William",
		"Daniel",
		"Anthony",
		"Thomas",
		"Christopher",
		"Matthew",
		"Andrew",
		"Joshua",
		"George",
		"Henry",
		"Samuel",
		"Joseph",
		"Charles",
		"Edward",
		"Benjamin",
		"Nathan",
		"Victor",
		"Arthur",
		"Martin",
		"Oliver",
		"Patrick",
		"Richard",
		"Peter",
		"Terry"
	];

	private static readonly Clothing.ClothingCategory[] TopCategories =
	[
		Clothing.ClothingCategory.Shirt,
		Clothing.ClothingCategory.TShirt,
		Clothing.ClothingCategory.Hoodie,
		Clothing.ClothingCategory.Sweatshirt,
	];

	private static readonly Clothing.ClothingCategory[] BottomCategories =
	[
		Clothing.ClothingCategory.Trousers,
		Clothing.ClothingCategory.Jeans,
		Clothing.ClothingCategory.Shorts,
	];

	private static readonly Clothing.ClothingCategory[] FootwearCategories =
	[
		Clothing.ClothingCategory.Boots,
		Clothing.ClothingCategory.Shoes,
		Clothing.ClothingCategory.Trainers,
	];

	private static readonly Clothing.ClothingCategory[] HatCategories =
	[
		Clothing.ClothingCategory.Hat,
		Clothing.ClothingCategory.HatBeanie,
		Clothing.ClothingCategory.HatCap,
		Clothing.ClothingCategory.HatFormal,
		Clothing.ClothingCategory.Headwear,
	];

	private static readonly Clothing.ClothingCategory[] GlassesCategories =
	[
		Clothing.ClothingCategory.GlassesEye,
		Clothing.ClothingCategory.GlassesSun,
		Clothing.ClothingCategory.GlassesSpecial,
		Clothing.ClothingCategory.Eyewear,
	];

	[Sync( SyncFlags.FromHost ), Change( nameof( OnStateChanged ) )]
	public TaxiPassengerState State { get; private set; } = TaxiPassengerState.Waiting;

	[Sync( SyncFlags.FromHost )] public Guid AssignedDriverId { get; private set; }
	[Sync( SyncFlags.FromHost )] public string PickupPointId { get; private set; } = "";
	[Sync( SyncFlags.FromHost )] public string DestinationPointId { get; private set; } = "";
	[Sync( SyncFlags.FromHost ), Change( nameof( OnPassengerNameChanged ) )]
	public string PassengerName { get; private set; } = "Passenger";
	[Sync( SyncFlags.FromHost )] private int SeatedPose { get; set; } = (int)BaseChair.AnimatorSitPose.ChairForward;

	[Property] public float MinimumBoardingDistance { get; set; } = 12f;
	[Property] public float WalkStopDistance { get; set; } = 28f;

	private NavMeshAgent _agent;
	private BoxCollider _collider;
	private SkinnedModelRenderer _renderer;
	private Dresser _dresser;
	private VeloxNeoCar _targetCar;
	private global::TaxiRidePoint _pickupPoint;
	private Vector3 _waitPosition;
	private Vector3 _walkAwayTarget;
	private Vector3 _walkAwayFacingDirection;
	private TimeSince _timeSinceStartedWalkingAway;
	private Vector3 _lastWorldPosition;
	private bool _hasLastWorldPosition;
	private bool _boardConfirmed;
	private float _seatedAnimationHeight;
	private float _groundFallbackZ;
	private bool _hasGroundFallbackZ;

	public bool IsWaiting => State == TaxiPassengerState.Waiting;
	public bool IsRiding => State == TaxiPassengerState.Riding;

	public void Configure( string pickupPointId, string destinationPointId, Guid assignedDriverId, Vector3 waitPosition, Rotation waitRotation, Vector3 walkAwayTarget )
	{
		if ( !Networking.IsHost )
			return;

		PickupPointId = pickupPointId;
		DestinationPointId = destinationPointId;
		AssignedDriverId = assignedDriverId;
		PassengerName = PassengerNames[Random.Shared.Int( 0, PassengerNames.Length - 1 )];
		_waitPosition = waitPosition;
		_walkAwayTarget = walkAwayTarget;
		_groundFallbackZ = waitPosition.z;
		_hasGroundFallbackZ = true;
		WorldPosition = waitPosition;
		WorldRotation = waitRotation;
		State = TaxiPassengerState.Waiting;
	}

	public bool IsAssignedTo( Guid driverId ) => AssignedDriverId == driverId;

	public bool CanBePickedUpBy( Guid driverId, string pickupPointId )
	{
		return IsAssignedTo( driverId )
			&& PickupPointId == pickupPointId
			&& State is TaxiPassengerState.Waiting or TaxiPassengerState.WalkingToCar;
	}

	/// <summary>
	/// F-key: confirms that the passenger should actually board when close enough.
	/// </summary>
	public void ConfirmPickup( VeloxNeoCar car, global::TaxiRidePoint pickupPoint )
	{
		if ( !Networking.IsHost || !car.IsValid() || !pickupPoint.IsValid() )
			return;

		_targetCar = car;
		_pickupPoint = pickupPoint;
		_boardConfirmed = true;
		StopMoving();
		if ( _agent.IsValid() )
			_agent.Enabled = false;

		if ( State == TaxiPassengerState.Waiting )
			State = TaxiPassengerState.WalkingToCar;
	}

	public void BoardVehicle( VeloxNeoCar car, GameObject seatPoint, float sitHeight )
	{
		if ( !Networking.IsHost || !car.IsValid() || !seatPoint.IsValid() )
			return;

		StopMoving();
		SetCollisionEnabled( false );

		GameObject.Parent = seatPoint;
		LocalPosition = SeatedLocalOffset;
		LocalRotation = Rotation.Identity;
		_seatedAnimationHeight = sitHeight * 12f;
		SeatedPose = (int)SeatPoses[Random.Shared.Int( 0, SeatPoses.Length - 1 )];

		_targetCar = car;
		State = TaxiPassengerState.Riding;
		ApplySeatedAnimation();
	}

	public void ExitVehicle( Vector3 exitPosition, Vector3 walkAwayDirection, VeloxNeoCar carFromWhichWeExit )
	{
		if ( !Networking.IsHost )
			return;

		var lateral = walkAwayDirection.WithZ( 0f );
		var outward = lateral.LengthSquared > 1f ? lateral.Normal : Vector3.Forward;

		if ( carFromWhichWeExit.IsValid() )
		{
			var radial = exitPosition - carFromWhichWeExit.WorldPosition;
			radial = radial.WithZ( 0f );
			if ( radial.LengthSquared > 25f )
				outward = radial.Normal;
		}

		_walkAwayFacingDirection = outward;
		_groundFallbackZ = WorldPosition.z - GetLargestWheelRadiusWorldUnits( carFromWhichWeExit );
		_hasGroundFallbackZ = true;
		var groundedExitPosition = SnapToGround( exitPosition, extendedProbe: true, fallbackZ: _groundFallbackZ );

		GameObject.SetParent( null );
		WorldPosition = groundedExitPosition;
		WorldRotation = Rotation.LookAt( _walkAwayFacingDirection, Vector3.Up );
		_walkAwayTarget = groundedExitPosition + walkAwayDirection.WithZ( 0f ).Normal * 650f;
		State = TaxiPassengerState.WalkingAway;
		_timeSinceStartedWalkingAway = 0;
		_targetCar = null;
		_pickupPoint = null;
	}

	private void SnapWaitPositionToGround()
	{
		if ( !Networking.IsHost || Scene is null || !Scene.IsValid )
			return;

		_waitPosition = SnapToGround( _waitPosition );
		WorldPosition = _waitPosition;
		_groundFallbackZ = _waitPosition.z;
		_hasGroundFallbackZ = true;
	}

	private void RefreshWaitPositionOnGround()
	{
		if ( !Networking.IsHost || Scene is null || !Scene.IsValid )
			return;

		_waitPosition = SnapToGround( _waitPosition );
		_groundFallbackZ = _waitPosition.z;
		_hasGroundFallbackZ = true;
	}

	protected override void OnStart()
	{
		_agent = Components.Get<NavMeshAgent>( FindMode.EverythingInSelf );
		if ( !_agent.IsValid() && Networking.IsHost )
			_agent = Components.Create<NavMeshAgent>();

		if ( _agent.IsValid() )
		{
			_agent.MaxSpeed = 145f;
			_agent.Acceleration = 220f;
			_agent.Radius = 16f;
			_agent.Height = 64f;
			_agent.UpdateRotation = false;
		}

		_collider = Components.Get<BoxCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() && Networking.IsHost )
			_collider = Components.Create<BoxCollider>();

		if ( _collider.IsValid() )
		{
			_collider.Center = new Vector3( 0f, 0f, 37.5f );
			_collider.Scale = new Vector3( 25f, 25f, 75f );
		}

		EnsureTerryVisual();
		base.OnStart();
		ApplyPhysicalState();
		ApplyStateAnimation();
		UpdateLocalVisibility();

		if ( Networking.IsHost && State == TaxiPassengerState.Waiting )
			SnapWaitPositionToGround();
	}

	protected override void OnUpdate()
	{
		UpdateLocalVisibility();

		if ( State == TaxiPassengerState.Riding )
		{
			ApplyPhysicalState();
			ApplySeatedAnimation();
			return;
		}

		base.OnUpdate();
		UpdateMovementAnimationFromPosition();

		if ( !Networking.IsHost )
			return;

		UpdateHostState();
	}

	private void UpdateHostState()
	{
		switch ( State )
		{
			case TaxiPassengerState.WalkingToCar:
				UpdateWalkingToCar();
				break;
			case TaxiPassengerState.WalkingAway:
				UpdateWalkingAway();
				break;
		}
	}

	private void UpdateLocalVisibility()
	{
		foreach ( var renderer in Components.GetAll<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( renderer.IsValid() )
				renderer.Enabled = true;
		}
	}

	private void UpdateWalkingToCar()
	{
		if ( !_targetCar.IsValid() || !_pickupPoint.IsValid() || !_pickupPoint.IsStoppedVehicleInZone( _targetCar ) )
		{
			ReturnToWaiting();
			return;
		}

		var target = GetBoardingPosition( _targetCar );
		MoveToCar( target );

		if ( _boardConfirmed && HorizontalDistanceToCar( _targetCar ) <= MinimumBoardingDistance )
			_targetCar.TrySeatTaxiPassenger( this, _pickupPoint );
	}

	private void UpdateWalkingAway()
	{
		MoveAwayFromCar();
		UpdateMovementAnimationFromPosition();

		if ( _timeSinceStartedWalkingAway > 15f || WorldPosition.Distance( _walkAwayTarget ) <= WalkStopDistance )
			GameObject.Destroy();
	}

	private void MoveAwayFromCar()
	{
		var direction = (_walkAwayTarget - WorldPosition).WithZ( 0f );
		if ( direction.LengthSquared < 1f )
			return;

		var step = direction.Normal * WalkAwaySpeed * Time.Delta;
		if ( step.LengthSquared > direction.LengthSquared )
			step = direction;

		var newPos = WorldPosition + step;
		newPos = SnapToGround( newPos, extendedProbe: true, fallbackZ: _groundFallbackZ );
		WorldPosition = newPos;
		if ( _walkAwayFacingDirection.WithZ( 0f ).LengthSquared > 0.01f )
			WorldRotation = Rotation.LookAt( _walkAwayFacingDirection.WithZ( 0f ).Normal, Vector3.Up );
	}

	private void MoveToCar( Vector3 target )
	{
		var direction = (target - WorldPosition).WithZ( 0f );
		if ( direction.LengthSquared < 1f )
			return;

		var step = direction.Normal * WalkToCarSpeed * Time.Delta;
		if ( step.LengthSquared > direction.LengthSquared )
			step = direction;

		var newPos = WorldPosition + step;
		newPos = SnapToGround( newPos );
		WorldPosition = newPos;
		WorldRotation = Rotation.LookAt( direction.Normal, Vector3.Up );
	}

	private Vector3 SnapToGround( Vector3 pos, bool extendedProbe = false, float? fallbackZ = null )
	{
		var resolvedFallbackZ = fallbackZ ?? (_hasGroundFallbackZ ? _groundFallbackZ : pos.z);
		var start = pos.WithZ( resolvedFallbackZ ) + Vector3.Up * (extendedProbe ? 300f : 150f);
		var distance = extendedProbe ? 1200f : 400f;
		var tr = Scene.Trace
			.Ray( start, start + Vector3.Down * distance )
			.WithoutTags( "npc", "player" )
			.Run();

		if ( !tr.Hit )
			return pos.WithZ( resolvedFallbackZ );

		var groundedPos = tr.HitPosition + Vector3.Up * 2f;
		_groundFallbackZ = groundedPos.z;
		_hasGroundFallbackZ = true;
		return groundedPos;
	}

	private static float GetLargestWheelRadiusWorldUnits( VeloxNeoCar car )
	{
		if ( !car.IsValid() || car.Controller?.Wheels is null )
			return 0f;

		var radius = 0f;
		foreach ( var wheel in car.Controller.Wheels )
		{
			if ( wheel.IsValid() )
				radius = MathF.Max( radius, wheel.Radius.MeterToInch() );
		}

		return radius;
	}

	private void ReturnToWaiting()
	{
		_targetCar = null;
		_pickupPoint = null;
		_boardConfirmed = false;
		State = TaxiPassengerState.Waiting;
		RefreshWaitPositionOnGround();
		WorldRotation = Rotation.FromYaw( 180f );
		if ( _agent.IsValid() )
			_agent.Enabled = true;
		MoveTo( _waitPosition );
	}

	private void MoveTo( Vector3 position )
	{
		if ( _agent.IsValid() )
			_agent.MoveTo( position );
	}

	private void StopMoving()
	{
		if ( _agent.IsValid() )
			_agent.Stop();

		Navigation?.Reset();
	}

	private Vector3 GetBoardingPosition( VeloxNeoCar car )
	{
		return car.GameObject.Root.GetBounds().ClosestPoint( WorldPosition );
	}

	private float HorizontalDistanceToCar( VeloxNeoCar car )
	{
		var closestPoint = car.GameObject.Root.GetBounds().ClosestPoint( WorldPosition );
		return WorldPosition.WithZ( 0f ).Distance( closestPoint.WithZ( 0f ) );
	}

	private void SetCollisionEnabled( bool enabled )
	{
		if ( _collider.IsValid() )
			_collider.Enabled = enabled;

		if ( _agent.IsValid() )
			_agent.Enabled = enabled;
	}

	private void EnsureTerryVisual()
	{
		_renderer = Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( _renderer.IsValid() )
			return;

		var visual = new GameObject( true, "terry_visual" );
		visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		visual.Parent = GameObject;
		visual.LocalPosition = Vector3.Zero;
		visual.LocalRotation = Rotation.Identity;
		visual.LocalScale = 1f;

		_renderer = visual.Components.Create<SkinnedModelRenderer>();
		_renderer.Model = Model.Load( TerryModelPath );
		_renderer.UseAnimGraph = true;

		_dresser = visual.Components.Create<Dresser>();
		_dresser.BodyTarget = _renderer;
		ApplyPassengerOutfit();
	}

	private void ApplyPassengerOutfit()
	{
		if ( !_dresser.IsValid() || !_renderer.IsValid() )
			return;

		_dresser.Clear();
		if ( string.Equals( PassengerName, "Terry", StringComparison.OrdinalIgnoreCase ) )
		{
			new ClothingContainer
			{
				Height = 0.5f,
				Age = 0.3f,
				Tint = 0.45f
			}.Apply( _renderer );
			return;
		}

		ApplyRandomOutfit( _dresser );
	}

	private void ApplyRandomOutfit( Dresser dresser )
	{
		var all = ResourceLibrary.GetAll<Clothing>()
			.Where( c => !c.ResourcePath.Contains( "labcoat" ) )
			.ToList();

		var outfit = new ClothingContainer
		{
			Height = Random.Shared.Float( 0.35f, 0.65f ),
			Age = Random.Shared.Float( 0.15f, 0.65f ),
			Tint = Random.Shared.Float( 0.05f, 0.85f )
		};

		var top = PickRandomClothing( all, TopCategories );
		var bottom = PickRandomClothing( all, BottomCategories );
		var shoe = PickRandomClothing( all, FootwearCategories );
		var hat = Random.Shared.Float( 0f, 1f ) > 0.2f ? PickRandomClothing( all, HatCategories ) : null;
		var glasses = Random.Shared.Float( 0f, 1f ) > 0.5f ? PickRandomClothing( all, GlassesCategories ) : null;

		if ( top is not null ) outfit.Add( top );
		if ( bottom is not null ) outfit.Add( bottom );
		if ( shoe is not null ) outfit.Add( shoe );
		if ( hat is not null ) outfit.Add( hat );
		if ( glasses is not null ) outfit.Add( glasses );

		dresser.Clear();
		outfit.Apply( _renderer );
	}

	private static Clothing PickRandomClothing( List<Clothing> all, Clothing.ClothingCategory[] categories )
	{
		var candidates = all.Where( c => categories.Contains( c.Category ) ).ToList();
		if ( !candidates.Any() )
			return null;

		return candidates[Random.Shared.Int( 0, candidates.Count - 1 )];
	}

	private void OnStateChanged( TaxiPassengerState oldValue, TaxiPassengerState newValue )
	{
		ApplyPhysicalState();
		ApplyStateAnimation();
	}

	private void OnPassengerNameChanged( string oldValue, string newValue )
	{
		ApplyPassengerOutfit();
	}

	private void ApplyPhysicalState()
	{
		SetCollisionEnabled( State == TaxiPassengerState.Waiting );
	}

	private void ApplyStateAnimation()
	{
		if ( State == TaxiPassengerState.Riding )
			ApplySeatedAnimation();
		else
			ApplyStandingAnimation();
	}

	private void ApplyStandingAnimation()
	{
		if ( !_renderer.IsValid() )
			return;

		_renderer.Set( "sit", (int)BaseChair.AnimatorSitPose.Standing );
		_renderer.Set( "sit_offset_height", 0f );
		_renderer.Set( "b_grounded", true );
	}

	private void UpdateMovementAnimationFromPosition()
	{
		if ( !_renderer.IsValid() )
			return;

		if ( !_hasLastWorldPosition || Time.Delta <= 0f )
		{
			_lastWorldPosition = WorldPosition;
			_hasLastWorldPosition = true;
			return;
		}

		var velocity = (WorldPosition - _lastWorldPosition) / Time.Delta;
		_lastWorldPosition = WorldPosition;

		var forward = WorldRotation.Forward.Dot( velocity );
		var sideward = WorldRotation.Right.Dot( velocity );
		var angle = MathF.Atan2( sideward, forward ).RadianToDegree().NormalizeDegrees();

		_renderer.Set( "sit", (int)BaseChair.AnimatorSitPose.Standing );
		_renderer.Set( "b_grounded", true );
		_renderer.Set( "move_direction", angle );
		_renderer.Set( "move_speed", velocity.Length );
		_renderer.Set( "move_groundspeed", velocity.WithZ( 0 ).Length );
		_renderer.Set( "move_x", forward );
		_renderer.Set( "move_y", sideward );
		_renderer.Set( "move_z", velocity.z );
	}

	private void ApplySeatedAnimation()
	{
		if ( !_renderer.IsValid() )
			return;

		_renderer.Set( "sit", SeatedPose );
		_renderer.Set( "sit_offset_height", _seatedAnimationHeight );
		_renderer.Set( "b_grounded", true );
		_renderer.Set( "move_speed", 0f );
		_renderer.Set( "move_groundspeed", 0f );
		_renderer.Set( "move_x", 0f );
		_renderer.Set( "move_y", 0f );
		_renderer.Set( "move_z", 0f );
	}
}
