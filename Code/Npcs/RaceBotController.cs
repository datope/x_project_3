using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo;
using VeloxNeo.Driving;

namespace Sandbox.Npcs;

[Title( "Race Bot Controller" )]
[Category( "NPCs" )]
[Icon( "smart_toy" )]
public sealed class RaceBotController : Component
{
	[Property] public float MaxSteerAngle { get; set; } = 1f;
	[Property] public float MaxThrottle { get; set; } = 0.8f;
	[Property] public float TurnThrottle { get; set; } = 0.4f;
	[Property] public float StopDistance { get; set; } = 100f;

	[Property] public float ObstacleRayDistance { get; set; } = 720f;
	[Property] public float SideRayDistance { get; set; } = 420f;
	[Property] public float RayStartForward { get; set; } = 90f;
	[Property] public float RayHeight { get; set; } = 85f;
	[Property] public float RaySize { get; set; } = 32f;
	[Property] public float BumperHalfWidth { get; set; } = 78f;
	[Property] public float ObstacleMaxNormalZ { get; set; } = 0.45f;
	[Property] public float CloseObstacleInches { get; set; } = 140f;
	[Property] public float AvoidObstacleInches { get; set; } = 420f;
	[Property] public float AvoidHoldSeconds { get; set; } = 0.7f;
	[Property] public float AvoidSteerStrong { get; set; } = 0.95f;
	[Property] public float RequiredFrontClearance { get; set; } = 98f;
	[Property] public float RequiredSideClearance { get; set; } = 135f;

	[Property] public float StuckSpeedInches { get; set; } = 22f;
	[Property] public float BlockedObstacleInches { get; set; } = 115f;
	[Property] public float BlockedTimeSeconds { get; set; } = 0.3f;
	[Property] public float FallbackBlockedTimeSeconds { get; set; } = 1.5f;
	[Property] public float UnstickBrakeSeconds { get; set; } = 0.18f;
	[Property] public float UnstickReverseMinSeconds { get; set; } = 0.3f;
	[Property] public float UnstickReverseSeconds { get; set; } = 1.25f;
	[Property] public int UnstickReverseMaxTicks { get; set; } = 70;
	[Property] public float MinSmartReverseDistance { get; set; } = 75f;
	[Property] public float UnstickReverseMaxDistance { get; set; } = 320f;
	[Property] public float ReverseDistanceExtra { get; set; } = 70f;
	[Property] public float ReverseObstacleClearDistance { get; set; } = 98f;
	[Property] public float RecoverForwardSeconds { get; set; } = 0.65f;
	[Property] public float RecoverForwardMaxSeconds { get; set; } = 2f;
	[Property] public float ReverseGas { get; set; } = 0.5f;

	private VeloxNeoChassis _chassis;
	private int _currentWaypointIndex;
	private List<RaceBotWaypoint> _waypoints = new();
	private TimeUntil _nextLog;
	private TimeUntil _engineStartDelay;
	private bool _engineStarted;

	private float _avoidBias;
	private TimeSince _blockedClock;
	private TimeSince _fallbackBlockedClock;
	private bool _checkingBlocked;
	private bool _checkingFallbackBlocked;
	private int _gearFixStep;
	private Vector3 _reverseStartPosition;
	private float _neededReverseDistance;
	private int _unstickAttemptCount;

	private enum DriveState
	{
		Driving,
		AvoidingObstacle,
		Braking,
		ReversingOut,
		RecoveringForward
	}

	private DriveState _state;
	private TimeSince _stateClock;
	private int _stateStepTicks;

	[Sync( SyncFlags.FromHost )] public bool IsDriving { get; private set; }
	[Sync( SyncFlags.FromHost )] public int DebugCurrentWaypointIndex { get; private set; } = -1;
	[Sync( SyncFlags.FromHost )] public Vector3 DebugCurrentWaypointPosition { get; private set; }
	[Sync( SyncFlags.FromHost )] public int DebugDriveStateId { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugFrontDistance { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugLeftClearance { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugRightClearance { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugRearClearance { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugReverseNeeded { get; private set; }
	[Sync( SyncFlags.FromHost )] public float DebugAvoidSide { get; private set; }
	public string DebugDriveState => IsDriving ? ((DriveState)DebugDriveStateId).ToString() : "Idle";
	public float DebugThrottle => _chassis.IsValid() ? _chassis.Throttle : 0f;
	public float DebugBrakes => _chassis.IsValid() ? _chassis.Brakes : 0f;
	public int DebugGear => _chassis.IsValid() ? _chassis.Transmission?.Gear ?? 0 : 0;
	public float DebugSpeedKmh => _chassis.IsValid() ? _chassis.TotalSpeed.InchToMeter() * 3.6f : 0f;

	protected override void OnStart()
	{
		FindChassis();
	}

	public void StartDriving()
	{
		if ( !Networking.IsHost ) return;

		IsDriving = true;
		_engineStarted = false;
		_currentWaypointIndex = 0;
		_engineStartDelay = 0.5f;
		_state = DriveState.Driving;
		_avoidBias = 0f;
		_checkingBlocked = false;
		_checkingFallbackBlocked = false;
		_gearFixStep = 0;
		_neededReverseDistance = MinSmartReverseDistance;
		_unstickAttemptCount = 0;

		FindChassis();
		UpdateWaypointsList();
		ResetWaypointDebugState();
		UpdateDebugState();

		Log.Info( $"[RaceBot] StartDriving. Chassis: {_chassis?.IsValid}, Waypoints: {_waypoints.Count}" );
	}

	public void StopDriving()
	{
		IsDriving = false;
		_state = DriveState.Driving;
		DebugCurrentWaypointIndex = -1;
		DebugCurrentWaypointPosition = Vector3.Zero;
		DebugReverseNeeded = 0f;
		DebugAvoidSide = 0f;
		UpdateDebugState();
		ApplyInput( 0, 0, 0.3f, 1 );
	}

	private void FindChassis()
	{
		if ( _chassis.IsValid() ) return;

		_chassis = Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( !_chassis.IsValid() && GameObject.Parent.IsValid() )
			_chassis = GameObject.Parent.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( !_chassis.IsValid() )
			_chassis = GameObject.Root.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );

		if ( _chassis.IsValid() )
		{
			_chassis.DriverId = Connection.Local.Id;
			_chassis.IsAiControlled = true;
		}
	}

	private GameObject VehicleRoot => _chassis.IsValid() ? _chassis.GameObject.Root : GameObject.Root;

	private Vector3 RayOrigin()
	{
		var pos = _chassis.IsValid() ? _chassis.GameObject.WorldPosition : WorldPosition;
		var fwd = ForwardFlat();
		return pos + fwd * RayStartForward + Vector3.Up * RayHeight;
	}

	private Vector3 ForwardFlat()
	{
		var f = WorldRotation.Forward;
		f = f.WithZ( 0 );
		return f.LengthSquared > 0.01f ? f.Normal : Vector3.Forward;
	}

	private Vector3 RightFlat()
	{
		var r = WorldRotation.Right;
		r = r.WithZ( 0 );
		return r.LengthSquared > 0.01f ? r.Normal : Vector3.Right;
	}

	private void UpdateWaypointsList()
	{
		var scene = Scene ?? Game.ActiveScene;
		if ( scene?.IsValid != true ) return;

		_waypoints = scene.GetAllComponents<RaceBotWaypoint>()
			.OrderBy( w => w.Index )
			.ToList();
	}

	private void ResetWaypointDebugState()
	{
		foreach ( var wp in _waypoints )
		{
			if ( wp.IsValid() )
				wp.WasPassed = false;
		}
	}

	private void UpdateDebugState()
	{
		DebugDriveStateId = (int)_state;

		if ( _currentWaypointIndex >= 0 && _currentWaypointIndex < _waypoints.Count && _waypoints[_currentWaypointIndex].IsValid() )
		{
			DebugCurrentWaypointIndex = _waypoints[_currentWaypointIndex].Index;
			DebugCurrentWaypointPosition = _waypoints[_currentWaypointIndex].WorldPosition;
			return;
		}

		DebugCurrentWaypointIndex = -1;
		DebugCurrentWaypointPosition = Vector3.Zero;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;

		if ( !IsDriving ) return;

		FindChassis();
		if ( !_chassis.IsValid() )
			return;

		if ( !_engineStarted )
		{
			if ( _engineStartDelay > 0 ) return;
			_chassis.EngineIgnition = true;
			_engineStarted = true;
		}

		UpdateWaypointsList();
		if ( _waypoints.Count == 0 )
		{
			UpdateDebugState();
			ApplyInput( 0, 0, 0.2f, 1 );
			return;
		}

		UpdateDebugState();

		if ( _state == DriveState.Driving && TryRecoverFromReverseGear() )
			return;

		var scan = ScanObstacles();
		UpdateDebugScan( scan );

		if ( (_state == DriveState.Driving || _state == DriveState.AvoidingObstacle) && IsBlockedByObstacle( scan ) )
			StartUnstick( scan );

		if ( _nextLog <= 0 )
		{
			var g = _chassis.Transmission?.Gear;
			Log.Info( $"[RaceBot] Wp {_currentWaypointIndex}/{_waypoints.Count} spd={_chassis.TotalSpeed:F0} gear={g} state={_state} front={scan.ClosestFrontDistance:F0} left={scan.LeftClearance:F0} right={scan.RightClearance:F0} rear={scan.RearClearance:F0}" );
			_nextLog = 1.2f;
		}

		if ( _state is not DriveState.Driving and not DriveState.AvoidingObstacle )
		{
			RunUnstick( scan );
			return;
		}

		DriveToWaypoint( scan );
	}

	private void UpdateDebugScan( ObstacleScan scan )
	{
		DebugFrontDistance = scan.ClosestFrontDistance;
		DebugLeftClearance = scan.LeftClearance;
		DebugRightClearance = scan.RightClearance;
		DebugRearClearance = scan.RearClearance;
		DebugReverseNeeded = _neededReverseDistance;
		DebugAvoidSide = _avoidBias;
	}

	/// <summary> If transmission is in R while AI is driving forward, force N then D (one frame each). </summary>
	private bool TryRecoverFromReverseGear()
	{
		var tr = _chassis.Transmission;
		if ( tr is not { IsValid: true } )
			return false;

		if ( tr.Gear >= 1 )
		{
			_gearFixStep = 0;
			return false;
		}

		ApplyInput( 0f, 0f, 0f, 0f );

		if ( tr.Gear < 0 )
		{
			tr.ShiftInto( 0, instant: true );
			_gearFixStep = 1;
			return true;
		}

		if ( _gearFixStep != 0 && tr.Gear == 0 )
		{
			tr.ShiftInto( 1, instant: true );
			_gearFixStep = 0;
			return true;
		}

		return false;
	}

	private bool IsBlockedByObstacle( ObstacleScan scan )
	{
		var frontBlocked = scan.FrontBlocked && scan.ClosestFrontDistance < BlockedObstacleInches;
		var lowSpeed = _chassis.TotalSpeed < StuckSpeedInches * 2f && Math.Abs( _chassis.ForwardSpeed ) < StuckSpeedInches;
		var pushingForward = _state == DriveState.AvoidingObstacle || _chassis.Throttle > 0.2f;

		if ( !lowSpeed || !pushingForward )
		{
			_checkingBlocked = false;
			_checkingFallbackBlocked = false;
			return false;
		}

		if ( frontBlocked )
		{
			if ( !_checkingBlocked )
			{
				_checkingBlocked = true;
				_blockedClock = 0;
			}

			if ( _blockedClock > BlockedTimeSeconds )
				return true;
		}
		else
		{
			_checkingBlocked = false;
		}

		if ( !_checkingFallbackBlocked )
		{
			_checkingFallbackBlocked = true;
			_fallbackBlockedClock = 0;
		}

		return _fallbackBlockedClock > FallbackBlockedTimeSeconds;
	}

	private void StartUnstick( ObstacleScan scan )
	{
		_avoidBias = PickSideSteer( scan );
		_unstickAttemptCount++;
		if ( _unstickAttemptCount % 3 == 0 )
			_avoidBias *= -1f;

		var frontShortfall = MathF.Max( 0f, RequiredFrontClearance - scan.ClosestFrontDistance );
		var sideBlockedBonus = HasClearanceForAvoidSide( scan ) ? 0f : RequiredSideClearance * 0.5f;
		_neededReverseDistance = MathX.Clamp( frontShortfall + ReverseDistanceExtra + sideBlockedBonus, MinSmartReverseDistance, UnstickReverseMaxDistance );
		_state = DriveState.Braking;
		_stateClock = 0;
		_stateStepTicks = 0;
		_checkingBlocked = false;
		_checkingFallbackBlocked = false;
		DebugReverseNeeded = _neededReverseDistance;
		DebugAvoidSide = _avoidBias;
		Log.Info( $"[RaceBot] Blocked — reverse out. side={_avoidBias:F2} need={_neededReverseDistance:F0}" );
	}

	private bool HasClearanceForAvoidSide( ObstacleScan scan )
	{
		if ( _avoidBias > 0f )
			return scan.LeftClearance >= RequiredSideClearance;
		if ( _avoidBias < 0f )
			return scan.RightClearance >= RequiredSideClearance;

		return scan.LeftClearance >= RequiredSideClearance || scan.RightClearance >= RequiredSideClearance;
	}

	private void RunUnstick( ObstacleScan scan )
	{
		var tr = _chassis.Transmission;
		if ( _avoidBias == 0f )
			_avoidBias = PickSideSteer( scan );

		switch ( _state )
		{
			case DriveState.Braking:
				ApplyInput( _avoidBias * 0.35f, 0f, 1f, 0f );
				if ( _stateClock > UnstickBrakeSeconds )
				{
					tr?.ShiftInto( -1, instant: true );
					_state = DriveState.ReversingOut;
					_stateStepTicks = 0;
					_stateClock = 0;
					_reverseStartPosition = WorldPosition;
					Log.Info( $"[RaceBot] Unstick: short reverse. gear={tr?.Gear}" );
				}
				break;

			case DriveState.ReversingOut:
				if ( tr is { IsValid: true } && tr.Gear >= 0 )
					tr.ShiftInto( -1, instant: true );

				ApplyReverseInput( _avoidBias, ReverseGas );
				_stateStepTicks++;
				var reverseDistance = (WorldPosition - _reverseStartPosition).WithZ( 0 ).Length;
				var canLeaveReverse = _stateClock > UnstickReverseMinSeconds;
				var hasEnoughReverseDistance = reverseDistance >= _neededReverseDistance;
				var hasFrontClearance = scan.ClosestFrontDistance >= RequiredFrontClearance;
				var hasSideClearance = HasClearanceForAvoidSide( scan );
				var hasRearRoom = scan.RearClearance > RequiredFrontClearance * 0.8f;
				if ( canLeaveReverse && (
					_stateClock > UnstickReverseSeconds
					|| _stateStepTicks >= UnstickReverseMaxTicks
					|| reverseDistance > UnstickReverseMaxDistance
					|| !hasRearRoom
					|| (hasEnoughReverseDistance && (hasFrontClearance || scan.ClosestFrontDistance > ReverseObstacleClearDistance) && hasSideClearance)
					|| _chassis.ForwardSpeed < -88f ) )
				{
					tr?.ShiftInto( 0, instant: true );
					tr?.ShiftInto( 1, instant: true );
					ApplyInput( _avoidBias, 0.25f, 0f, 0f );
					_state = DriveState.RecoveringForward;
					_stateStepTicks = 0;
					_stateClock = 0;
					Log.Info( $"[RaceBot] Unstick: D after short reverse. gear={tr?.Gear}" );
				}
				break;

			case DriveState.RecoveringForward:
				if ( tr is { IsValid: true } && tr.Gear < 1 )
				{
					ApplyInput( _avoidBias, 0.2f, 0f, 0f );
					tr.ShiftInto( 1, instant: true );
					break;
				}

				ApplyInput( _avoidBias, 0.45f, 0f, 0f );
				if ( _stateClock > RecoverForwardSeconds
					&& scan.ClosestFrontDistance >= RequiredFrontClearance
					&& HasClearanceForAvoidSide( scan ) )
				{
					_state = DriveState.Driving;
					_avoidBias = 0f;
					_unstickAttemptCount = 0;
					Log.Info( $"[RaceBot] Unstick done. gear={tr?.Gear}" );
				}
				else if ( _stateClock > RecoverForwardMaxSeconds )
				{
					if ( scan.ClosestFrontDistance < RequiredFrontClearance || !HasClearanceForAvoidSide( scan ) )
					{
						StartUnstick( scan );
						break;
					}

					_state = DriveState.Driving;
					_avoidBias = 0f;
				}
				break;
		}
	}

	private void ApplyReverseInput( float steer, float reverseGas )
	{
		if ( !_chassis.IsValid() ) return;
		_chassis.SteeringAngle = MathX.Clamp( steer, -1f, 1f );
		_chassis.Throttle = 0f;
		_chassis.Brakes = MathX.Clamp( reverseGas, 0f, 1f );
		_chassis.Handbrake = 0f;
	}

	private float PickSideSteer( ObstacleScan scan )
	{
		if ( scan.LeftClearance > scan.RightClearance + 40f ) return AvoidSteerStrong;
		if ( scan.RightClearance > scan.LeftClearance + 40f ) return -AvoidSteerStrong;
		return _avoidBias != 0 ? _avoidBias : (Random.Shared.Float() > 0.5f ? AvoidSteerStrong : -AvoidSteerStrong);
	}

	private void DriveToWaypoint( ObstacleScan scan )
	{
		if ( _currentWaypointIndex >= _waypoints.Count )
		{
			StopDriving();
			return;
		}

		var target = _waypoints[_currentWaypointIndex];
		if ( !target.IsValid() )
		{
			_currentWaypointIndex++;
			return;
		}

		var vehiclePos = WorldPosition;
		var targetPos = target.WorldPosition;
		var distance = (targetPos - vehiclePos).Length;

		if ( distance < StopDistance )
		{
			target.WasPassed = true;
			_currentWaypointIndex++;
			UpdateDebugState();
			return;
		}

		var toTarget = (targetPos - vehiclePos).WithZ( 0 ).Normal;
		var forward = ForwardFlat();
		var angle = MathF.Atan2( forward.Cross( toTarget ).z, forward.Dot( toTarget ) );
		var baseSteer = MathX.Clamp( angle / MathF.PI, -MaxSteerAngle, MaxSteerAngle );

		var close = scan.ClosestFrontDistance < CloseObstacleInches;
		var shouldAvoid = scan.FrontBlocked && scan.ClosestFrontDistance < AvoidObstacleInches;

		if ( shouldAvoid && _state == DriveState.Driving )
		{
			_avoidBias = PickSideSteer( scan );
			_state = DriveState.AvoidingObstacle;
			_stateClock = 0;
		}
		else if ( _state == DriveState.AvoidingObstacle
			&& _stateClock > AvoidHoldSeconds
			&& (!scan.FrontBlocked || scan.ClosestFrontDistance > AvoidObstacleInches * 1.15f) )
		{
			_state = DriveState.Driving;
			_avoidBias = 0f;
		}

		float steer;
		if ( _state == DriveState.AvoidingObstacle )
		{
			var targetSteer = MathX.Clamp( _avoidBias + baseSteer * 0.25f, -1f, 1f );
			var w = close ? MathX.Clamp( 1f - scan.ClosestFrontDistance / CloseObstacleInches, 0.45f, 1f ) : 0.7f;
			steer = MathX.Clamp( MathX.Lerp( baseSteer, targetSteer, w ), -1f, 1f );
		}
		else
			steer = baseSteer;

		var absAngle = MathF.Abs( angle );
		float throttle;
		float brake;

		if ( _state == DriveState.AvoidingObstacle )
		{
			brake = close ? MathX.Clamp( 0.15f + (1f - scan.ClosestFrontDistance / CloseObstacleInches) * 0.45f, 0f, 0.65f ) : 0f;
			throttle = MathX.Clamp( TurnThrottle + 0.1f - brake * 0.35f, 0.22f, MaxThrottle * 0.65f );
		}
		else if ( absAngle > 0.5f )
		{
			throttle = TurnThrottle;
			brake = _chassis.TotalSpeed > 300 ? 0.45f : 0f;
		}
		else if ( absAngle > 0.2f )
		{
			throttle = MaxThrottle * 0.72f;
			brake = 0f;
		}
		else
		{
			throttle = MaxThrottle;
			brake = 0f;
		}

		ApplyInput( steer, throttle, brake, 0f );
	}

	private readonly record struct ObstacleScan(
		bool FrontBlocked,
		float ClosestFrontDistance,
		float LeftClearance,
		float RightClearance,
		float RearClearance,
		float AvoidSteer,
		bool HitVehicleOrHardObstacle );

	private ObstacleScan ScanObstacles()
	{
		var scene = Scene;
		if ( scene?.IsValid != true )
			return new ObstacleScan( false, ObstacleRayDistance, SideRayDistance, SideRayDistance, SideRayDistance, 0f, false );

		var origin = RayOrigin();
		var forward = ForwardFlat();
		var right = RightFlat();
		var root = VehicleRoot;

		SceneTraceResult CastRay( Vector3 start, Vector3 dir, float len )
		{
			return scene.Trace.Ray( start, start + dir * len )
				.Size( RaySize )
				.WithoutTags( "trigger" )
				.IgnoreGameObjectHierarchy( root )
				.Run();
		}

		bool IsVehicleHit( SceneTraceResult hit )
		{
			var go = hit.GameObject;
			if ( !go.IsValid() )
				return false;

			var hitRoot = go.Root;
			return hitRoot.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants ).IsValid()
				|| hitRoot.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants ).IsValid();
		}

		bool IsObstacleHit( SceneTraceResult hit, out bool hardObstacle )
		{
			hardObstacle = false;
			if ( !hit.Hit )
				return false;

			if ( hit.StartedSolid )
			{
				hardObstacle = true;
				return true;
			}

			if ( IsVehicleHit( hit ) )
			{
				hardObstacle = true;
				return true;
			}

			var isWallLike = hit.Normal.z <= ObstacleMaxNormalZ;
			if ( isWallLike )
				hardObstacle = true;

			return isWallLike;
		}

		float ObstacleDistance( SceneTraceResult hit, float fallback, out bool hardObstacle )
		{
			return IsObstacleHit( hit, out hardObstacle ) ? hit.Distance : fallback;
		}

		var frontLeftOrigin = origin - right * BumperHalfWidth;
		var frontCenterOrigin = origin;
		var frontRightOrigin = origin + right * BumperHalfWidth;
		var midOrigin = origin - forward * RayStartForward * 0.55f;

		var frontLeft = CastRay( frontLeftOrigin, forward, ObstacleRayDistance );
		var frontCenter = CastRay( frontCenterOrigin, forward, ObstacleRayDistance );
		var frontRight = CastRay( frontRightOrigin, forward, ObstacleRayDistance );

		var yaw = WorldRotation.Angles().yaw;
		var leftForwardDir = Rotation.FromYaw( yaw + 24f ).Forward.WithZ( 0 ).Normal;
		var rightForwardDir = Rotation.FromYaw( yaw - 24f ).Forward.WithZ( 0 ).Normal;
		var leftForward = CastRay( frontLeftOrigin, leftForwardDir, ObstacleRayDistance * 0.9f );
		var rightForward = CastRay( frontRightOrigin, rightForwardDir, ObstacleRayDistance * 0.9f );

		var leftSide = CastRay( midOrigin - right * BumperHalfWidth * 0.8f, (forward - right * 0.7f).Normal, SideRayDistance );
		var rightSide = CastRay( midOrigin + right * BumperHalfWidth * 0.8f, (forward + right * 0.7f).Normal, SideRayDistance );

		var rearOrigin = origin - forward * (RayStartForward + 30f);
		var rearLeft = CastRay( rearOrigin - right * BumperHalfWidth, -forward, SideRayDistance );
		var rearCenter = CastRay( rearOrigin, -forward, SideRayDistance );
		var rearRight = CastRay( rearOrigin + right * BumperHalfWidth, -forward, SideRayDistance );

		var hard = false;
		var frontLeftDist = ObstacleDistance( frontLeft, ObstacleRayDistance, out var hardFrontLeft );
		var frontCenterDist = ObstacleDistance( frontCenter, ObstacleRayDistance, out var hardFrontCenter );
		var frontRightDist = ObstacleDistance( frontRight, ObstacleRayDistance, out var hardFrontRight );
		var leftForwardDist = ObstacleDistance( leftForward, ObstacleRayDistance, out var hardLeftForward );
		var rightForwardDist = ObstacleDistance( rightForward, ObstacleRayDistance, out var hardRightForward );
		var leftClearance = ObstacleDistance( leftSide, SideRayDistance, out var hardLeftSide );
		var rightClearance = ObstacleDistance( rightSide, SideRayDistance, out var hardRightSide );
		var rearClearance = MathF.Min(
			ObstacleDistance( rearLeft, SideRayDistance, out var hardRearLeft ),
			MathF.Min(
				ObstacleDistance( rearCenter, SideRayDistance, out var hardRearCenter ),
				ObstacleDistance( rearRight, SideRayDistance, out var hardRearRight ) ) );

		hard = hardFrontLeft
			|| hardFrontCenter
			|| hardFrontRight
			|| hardLeftForward
			|| hardRightForward
			|| hardLeftSide
			|| hardRightSide
			|| hardRearLeft
			|| hardRearCenter
			|| hardRearRight;

		var closestFront = MathF.Min( frontLeftDist, MathF.Min( frontCenterDist, frontRightDist ) );
		var closestForwardCone = MathF.Min( closestFront, MathF.Min( leftForwardDist, rightForwardDist ) );
		var frontBlocked = closestForwardCone < ObstacleRayDistance;

		float avoid = 0f;
		if ( frontBlocked )
		{
			if ( leftClearance > rightClearance + 35f ) avoid = AvoidSteerStrong;
			else if ( rightClearance > leftClearance + 35f ) avoid = -AvoidSteerStrong;
			else if ( leftForwardDist > rightForwardDist + 25f ) avoid = AvoidSteerStrong * 0.9f;
			else if ( rightForwardDist > leftForwardDist + 25f ) avoid = -AvoidSteerStrong * 0.9f;
			else if ( frontLeftDist > frontRightDist + 25f ) avoid = AvoidSteerStrong * 0.75f;
			else if ( frontRightDist > frontLeftDist + 25f ) avoid = -AvoidSteerStrong * 0.75f;
			else
				avoid = _avoidBias != 0f ? _avoidBias : (Random.Shared.Float() > 0.5f ? AvoidSteerStrong * 0.75f : -AvoidSteerStrong * 0.75f);
		}

		return new ObstacleScan( frontBlocked, closestForwardCone, leftClearance, rightClearance, rearClearance, avoid, hard );
	}

	private void ApplyInput( float steer, float throttle, float brake, float handbrake )
	{
		if ( !_chassis.IsValid() ) return;

		_chassis.SteeringAngle = steer;
		_chassis.Throttle = MathX.Clamp( throttle, 0, 1 );
		_chassis.Brakes = MathX.Clamp( brake, 0, 1 );
		_chassis.Handbrake = MathX.Clamp( handbrake, 0, 1 );
	}
}
