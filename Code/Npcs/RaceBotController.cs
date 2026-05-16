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
	private const float SidePreferGapDrivingInches = 40f;
	private const float SidePreferGapScanInches = 35f;
	private const float ForwardRayPreferGapInches = 25f;
	private const float ForwardConeYawDegrees = 24f;
	private const float ForwardConeLengthFactor = 0.9f;
	private const float MidOriginBehindFactor = 0.55f;
	private const float MidOriginSideFactor = 0.8f;
	private const float SideRayForwardMix = 0.7f;
	private const float RearOriginExtraForward = 30f;
	private const float AvoidWaypointSteerBlend = 1f;
	private const float AvoidFarBlendWeight = 0.4f;
	private const float AvoidExitDistanceMultiplier = 1.15f;
	private const float AvoidCloseBlendClampMin = 0.2f;
	private const float AvoidCloseBlendClampMax = 1f;
	private const float AvoidSoftSteerMin = 0.18f;
	private const float AvoidSoftSteerMax = 0.7f;
	private const float AvoidSoftSideFullBiasInches = 240f;
	private const float AvoidBrakeBase = 0.15f;
	private const float AvoidBrakeCloseScale = 0.45f;
	private const float AvoidBrakeClampMax = 0.65f;
	private const float AvoidThrottleBump = 0.1f;
	private const float AvoidThrottleBrakeScale = 0.35f;
	private const float AvoidThrottleFloor = 0.22f;
	private const float AvoidThrottleCeilingRatio = 0.65f;
	private const float UnstickBrakingSteerScale = 0.35f;
	private const float RecoverForwardThrottleAfterShift = 0.25f;
	private const float RecoverForwardThrottleWhileShifting = 0.2f;
	private const float RecoverForwardThrottleCruise = 0.45f;
	private const float RearClearanceRequiredFactor = 0.8f;
	private const float ThrottleStickThreshold = 0.2f;
	private const float StuckLowSpeedMultiplier = 2f;
	private const float TurnAngleSharp = 0.5f;
	private const float TurnAngleMid = 0.2f;
	private const float TurnSpeedBrakeThreshold = 300f;
	private const float TurnHardBrake = 0.45f;
	private const float CruiseThrottleMidRatio = 0.72f;
	private const float RepeatedObstacleMemoryDistance = 157.48f;
	private const float RepeatedObstacleReverseExtra = 80f;
	private const float WaypointBehindPassMaxDistance = 393.7f;

	[Property] public float MaxSteerAngle { get; set; } = 1f;
	[Property] public float MaxThrottle { get; set; } = 0.8f;
	[Property] public float TurnThrottle { get; set; } = 0.4f;
	[Property] public float StopDistance { get; set; } = 39.37f;
	[Property] public float PassedWaypointMissDistance { get; set; } = 157.48f;
	[Property] public int MaxWaypointSkipCount { get; set; } = 3;
	[Property] public float SkippedWaypointMissDistance { get; set; } = 393.7f;
	[Property] public int MaxWaypointLookaheadCount { get; set; } = 3;

	[Property] public float ObstacleRayDistance { get; set; } = 720f;
	[Property] public float SideRayDistance { get; set; } = 420f;
	[Property] public float RayStartForward { get; set; } = 90f;
	[Property] public float RayHeight { get; set; } = 85f;
	[Property] public float RaySize { get; set; } = 32f;
	[Property] public float BumperHalfWidth { get; set; } = 78f;
	[Property] public float MaxObstacleHitHeight { get; set; } = 105f;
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
	private Vector3 _lastWaypointCheckPosition;
	private Vector3 _lastObstacleHitPosition;
	private float _neededReverseDistance;
	private int _unstickAttemptCount;
	private int _repeatedObstacleHitCount;
	private bool _hasLastObstacleHitPosition;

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
		_lastWaypointCheckPosition = VehiclePosition;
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
	private Vector3 VehiclePosition => _chassis.IsValid() ? _chassis.GameObject.WorldPosition : WorldPosition;

	private Vector3 RayOrigin()
	{
		var pos = VehiclePosition;
		var fwd = ForwardFlat();
		return pos + fwd * RayStartForward + Vector3.Up * RayHeight;
	}

	private Vector3 ForwardFlat()
	{
		var rotation = _chassis.IsValid() ? _chassis.GameObject.WorldRotation : WorldRotation;
		var f = rotation.Forward;
		f = f.WithZ( 0 );
		return f.LengthSquared > 0.01f ? f.Normal : Vector3.Forward;
	}

	private Vector3 RightFlat()
	{
		var rotation = _chassis.IsValid() ? _chassis.GameObject.WorldRotation : WorldRotation;
		var r = rotation.Right;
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
		var frontTooClose = scan.FrontBlocked && scan.ClosestFrontDistance < BlockedObstacleInches;
		var lowSpeed = _chassis.TotalSpeed < StuckSpeedInches * StuckLowSpeedMultiplier
			&& Math.Abs( _chassis.ForwardSpeed ) < StuckSpeedInches;
		var demandingForwardMotion = _state == DriveState.AvoidingObstacle || _chassis.Throttle > ThrottleStickThreshold;

		if ( !lowSpeed || !demandingForwardMotion )
		{
			_checkingBlocked = false;
			_checkingFallbackBlocked = false;
			return false;
		}

		if ( frontTooClose )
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
		var repeatedObstacleCount = RegisterObstacleHit( scan );
		_avoidBias = PickSideSteer( scan );
		_unstickAttemptCount++;
		if ( _unstickAttemptCount % 3 == 0 || repeatedObstacleCount % 2 == 1 )
			_avoidBias *= -1f;

		var frontShortfall = MathF.Max( 0f, RequiredFrontClearance - scan.ClosestFrontDistance );
		var sideBlockedBonus = HasClearanceForAvoidSide( scan ) ? 0f : RequiredSideClearance * 0.5f;
		_neededReverseDistance = MathX.Clamp(
			frontShortfall + ReverseDistanceExtra + sideBlockedBonus + repeatedObstacleCount * RepeatedObstacleReverseExtra,
			MinSmartReverseDistance,
			UnstickReverseMaxDistance );
		_state = DriveState.Braking;
		_stateClock = 0;
		_stateStepTicks = 0;
		_checkingBlocked = false;
		_checkingFallbackBlocked = false;
		DebugReverseNeeded = _neededReverseDistance;
		DebugAvoidSide = _avoidBias;
		Log.Info( $"[RaceBot] Blocked — reverse out. side={_avoidBias:F2} need={_neededReverseDistance:F0}" );
	}

	private int RegisterObstacleHit( ObstacleScan scan )
	{
		var hitDistance = MathX.Clamp( scan.ClosestFrontDistance, 0f, ObstacleRayDistance );
		var hitPosition = VehiclePosition + ForwardFlat() * hitDistance;
		var isSameObstacle = _hasLastObstacleHitPosition
			&& (hitPosition - _lastObstacleHitPosition).WithZ( 0 ).Length <= RepeatedObstacleMemoryDistance;

		_repeatedObstacleHitCount = isSameObstacle ? _repeatedObstacleHitCount + 1 : 0;
		_lastObstacleHitPosition = hitPosition;
		_hasLastObstacleHitPosition = true;
		return _repeatedObstacleHitCount;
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
				RunUnstickBraking( tr );
				break;
			case DriveState.ReversingOut:
				RunUnstickReversing( scan, tr );
				break;
			case DriveState.RecoveringForward:
				RunUnstickRecovering( scan, tr );
				break;
		}
	}

	private void RunUnstickBraking( Transmission tr )
	{
		ApplyInput( _avoidBias * UnstickBrakingSteerScale, 0f, 1f, 0f );
		if ( _stateClock > UnstickBrakeSeconds )
		{
			tr?.ShiftInto( -1, instant: true );
			_state = DriveState.ReversingOut;
			_stateStepTicks = 0;
			_stateClock = 0;
			_reverseStartPosition = VehiclePosition;
			Log.Info( $"[RaceBot] Unstick: short reverse. gear={tr?.Gear}" );
		}
	}

	private void RunUnstickReversing( ObstacleScan scan, Transmission tr )
	{
		if ( tr is { IsValid: true } && tr.Gear >= 0 )
			tr.ShiftInto( -1, instant: true );

		ApplyReverseInput( -_avoidBias, ReverseGas );
		_stateStepTicks++;

		var reverseDistance = (VehiclePosition - _reverseStartPosition).WithZ( 0 ).Length;
		var canLeaveReverse = _stateClock > UnstickReverseMinSeconds;
		var hasEnoughReverseDistance = reverseDistance >= _neededReverseDistance;
		var hasFrontClearance = scan.ClosestFrontDistance >= RequiredFrontClearance;
		var hasSideClearance = HasClearanceForAvoidSide( scan );
		var hasRearRoom = scan.RearClearance > RequiredFrontClearance * RearClearanceRequiredFactor;
		var frontOkForExit = hasFrontClearance || scan.ClosestFrontDistance > ReverseObstacleClearDistance;
		var shouldLeaveReverse = canLeaveReverse && (
			_stateClock > UnstickReverseSeconds
			|| _stateStepTicks >= UnstickReverseMaxTicks
			|| reverseDistance > UnstickReverseMaxDistance
			|| !hasRearRoom
			|| (hasEnoughReverseDistance && frontOkForExit && hasSideClearance) );

		if ( !shouldLeaveReverse )
			return;

		tr?.ShiftInto( 0, instant: true );
		tr?.ShiftInto( 1, instant: true );
		ApplyInput( _avoidBias, RecoverForwardThrottleAfterShift, 0f, 0f );
		_state = DriveState.RecoveringForward;
		_stateStepTicks = 0;
		_stateClock = 0;
		Log.Info( $"[RaceBot] Unstick: D after short reverse. gear={tr?.Gear}" );
	}

	private void RunUnstickRecovering( ObstacleScan scan, Transmission tr )
	{
		if ( tr is { IsValid: true } && tr.Gear < 1 )
		{
			ApplyInput( _avoidBias, RecoverForwardThrottleWhileShifting, 0f, 0f );
			tr.ShiftInto( 1, instant: true );
			return;
		}

		ApplyInput( _avoidBias, RecoverForwardThrottleCruise, 0f, 0f );

		var clearEnough = scan.ClosestFrontDistance >= RequiredFrontClearance && HasClearanceForAvoidSide( scan );
		if ( _stateClock > RecoverForwardSeconds && clearEnough )
		{
			_state = DriveState.Driving;
			_avoidBias = 0f;
			_unstickAttemptCount = 0;
			Log.Info( $"[RaceBot] Unstick done. gear={tr?.Gear}" );
			return;
		}

		if ( _stateClock <= RecoverForwardMaxSeconds )
			return;

		if ( scan.ClosestFrontDistance < RequiredFrontClearance || !HasClearanceForAvoidSide( scan ) )
		{
			StartUnstick( scan );
			return;
		}

		_state = DriveState.Driving;
		_avoidBias = 0f;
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
		if ( scan.LeftClearance > scan.RightClearance + SidePreferGapDrivingInches )
			return AvoidSteerStrong;
		if ( scan.RightClearance > scan.LeftClearance + SidePreferGapDrivingInches )
			return -AvoidSteerStrong;

		return _avoidBias != 0
			? _avoidBias
			: (Random.Shared.Float() > 0.5f ? AvoidSteerStrong : -AvoidSteerStrong);
	}

	private float PickDrivingAvoidSteer( ObstacleScan scan )
	{
		var sideDelta = scan.LeftClearance - scan.RightClearance;
		float direction = MathF.Abs( sideDelta ) > SidePreferGapDrivingInches
			? MathF.Sign( sideDelta )
			: MathF.Sign( _avoidBias );
		if ( direction == 0f )
			direction = Random.Shared.Float() > 0.5f ? 1f : -1f;

		var sideNeed = MathX.Clamp(
			(MathF.Abs( sideDelta ) - SidePreferGapDrivingInches) / AvoidSoftSideFullBiasInches,
			0f,
			1f );
		var closeNeed = MathX.Clamp( 1f - scan.ClosestFrontDistance / AvoidObstacleInches, 0f, 1f );
		var strength = MathX.Lerp( AvoidSoftSteerMin, AvoidSoftSteerMax, MathF.Max( sideNeed, closeNeed ) );
		return direction * strength;
	}

	private void DriveToWaypoint( ObstacleScan scan )
	{
		if ( _currentWaypointIndex >= _waypoints.Count )
		{
			StopDriving();
			return;
		}

		var progressTarget = _waypoints[_currentWaypointIndex];
		if ( !progressTarget.IsValid() )
		{
			_currentWaypointIndex++;
			return;
		}

		var previousVehiclePos = _lastWaypointCheckPosition;
		var vehiclePos = VehiclePosition;
		var progressTargetPos = progressTarget.WorldPosition;

		if ( HasPassedWaypoint( previousVehiclePos, vehiclePos, progressTargetPos ) )
		{
			progressTarget.WasPassed = true;
			_currentWaypointIndex++;
			_lastWaypointCheckPosition = vehiclePos;
			UpdateDebugState();
			return;
		}

		if ( TrySkipMissedWaypoints( vehiclePos, scan ) )
		{
			_lastWaypointCheckPosition = vehiclePos;
			UpdateDebugState();
			return;
		}
		_lastWaypointCheckPosition = vehiclePos;

		UpdateAvoidStateForScan( scan );

		var driveTargetIndex = PickDriveTargetWaypointIndex( scan, vehiclePos );
		var driveTarget = _waypoints[driveTargetIndex];
		var targetPos = driveTarget.IsValid() ? driveTarget.WorldPosition : progressTargetPos;
		var toTarget = (targetPos - vehiclePos).WithZ( 0 ).Normal;
		var forward = ForwardFlat();
		var angle = MathF.Atan2( forward.Cross( toTarget ).z, forward.Dot( toTarget ) );
		var baseSteer = MathX.Clamp( angle / MathF.PI, -MaxSteerAngle, MaxSteerAngle );

		var close = scan.ClosestFrontDistance < CloseObstacleInches;
		var steer = ComputeSteerForDriving( scan, baseSteer, close );
		var absAngle = MathF.Abs( angle );
		var (throttle, brake) = ComputeThrottleBrakeForDriving( scan, absAngle, close );

		ApplyInput( steer, throttle, brake, 0f );
	}

	private int PickDriveTargetWaypointIndex( ObstacleScan scan, Vector3 vehiclePos )
	{
		if ( !scan.FrontBlocked || scan.ClosestFrontDistance > AvoidObstacleInches )
			return _currentWaypointIndex;

		var maxIndex = Math.Min(
			_currentWaypointIndex + Math.Max( 0, MaxWaypointLookaheadCount ),
			_waypoints.Count - 1 );
		if ( maxIndex <= _currentWaypointIndex )
			return _currentWaypointIndex;

		var forward = ForwardFlat();
		var right = RightFlat();
		var avoidSide = MathF.Sign( _avoidBias );
		var bestIndex = _currentWaypointIndex;
		var bestScore = float.MaxValue;

		for ( var i = _currentWaypointIndex; i <= maxIndex; i++ )
		{
			var waypoint = _waypoints[i];
			if ( !waypoint.IsValid() )
				continue;

			var toWaypoint = (waypoint.WorldPosition - vehiclePos).WithZ( 0 );
			var distance = toWaypoint.Length;
			if ( distance <= 1f )
				continue;

			var direction = toWaypoint.Normal;
			var ahead = direction.Dot( forward );
			if ( ahead < -0.2f )
				continue;

			var side = direction.Dot( right );
			var sideMatchesAvoid = avoidSide == 0f || MathF.Sign( side ) == avoidSide;
			var angleCost = MathF.Abs( MathF.Atan2( forward.Cross( direction ).z, ahead ) );
			var skipCost = (i - _currentWaypointIndex) * 0.08f;
			var sideCost = sideMatchesAvoid ? -0.25f : 0.25f;
			var score = angleCost + skipCost + sideCost;

			if ( score >= bestScore )
				continue;

			bestScore = score;
			bestIndex = i;
		}

		return bestIndex;
	}

	private bool TrySkipMissedWaypoints( Vector3 vehiclePos, ObstacleScan scan )
	{
		var skipped = false;
		var maxSkipIndex = Math.Min( _currentWaypointIndex + Math.Max( 0, MaxWaypointSkipCount ), _waypoints.Count - 1 );

		while ( _currentWaypointIndex <= maxSkipIndex && _currentWaypointIndex < _waypoints.Count )
		{
			var waypoint = _waypoints[_currentWaypointIndex];
			if ( !waypoint.IsValid() )
			{
				_currentWaypointIndex++;
				skipped = true;
				continue;
			}

			if ( !ShouldSkipWaypoint( vehiclePos, waypoint.WorldPosition, scan ) )
				break;

			waypoint.WasPassed = true;
			_currentWaypointIndex++;
			skipped = true;
		}

		return skipped;
	}

	private bool ShouldSkipWaypoint( Vector3 vehiclePos, Vector3 waypointPos, ObstacleScan scan )
	{
		var toWaypoint = (waypointPos - vehiclePos).WithZ( 0 );
		var forward = ForwardFlat();
		var right = RightFlat();
		var aheadDistance = toWaypoint.Dot( forward );
		var sideMiss = MathF.Abs( toWaypoint.Dot( right ) );

		if ( aheadDistance < -StopDistance && sideMiss <= SkippedWaypointMissDistance )
			return true;

		if ( !scan.FrontBlocked || scan.ClosestFrontDistance > AvoidObstacleInches )
			return false;

		var targetIsNearObstacle = aheadDistance > 0f
			&& aheadDistance <= scan.ClosestFrontDistance + StopDistance
			&& sideMiss <= SkippedWaypointMissDistance;
		return targetIsNearObstacle;
	}

	private bool HasPassedWaypoint( Vector3 previousPos, Vector3 currentPos, Vector3 waypointPos )
	{
		var previousFlat = previousPos.WithZ( 0 );
		var currentFlat = currentPos.WithZ( 0 );
		var waypointFlat = waypointPos.WithZ( 0 );
		var movement = currentFlat - previousFlat;

		if ( (waypointFlat - currentFlat).Length <= StopDistance )
			return true;

		var moveLengthSquared = movement.LengthSquared;
		if ( moveLengthSquared <= 0.01f )
			return false;

		var t = MathX.Clamp( (waypointFlat - previousFlat).Dot( movement ) / moveLengthSquared, 0f, 1f );
		var closestPoint = previousFlat + movement * t;
		if ( (waypointFlat - closestPoint).Length <= StopDistance )
			return true;

		var toWaypoint = waypointFlat - currentFlat;
		var forward = ForwardFlat();
		var right = RightFlat();
		var behindDistance = -toWaypoint.Dot( forward );
		var sideMiss = MathF.Abs( toWaypoint.Dot( right ) );
		return behindDistance > 0f
			&& behindDistance <= WaypointBehindPassMaxDistance
			&& sideMiss <= PassedWaypointMissDistance;
	}

	private void UpdateAvoidStateForScan( ObstacleScan scan )
	{
		var shouldAvoid = scan.FrontBlocked && scan.ClosestFrontDistance < AvoidObstacleInches;

		if ( shouldAvoid && _state == DriveState.Driving )
		{
			_avoidBias = PickDrivingAvoidSteer( scan );
			_state = DriveState.AvoidingObstacle;
			_stateClock = 0;
			return;
		}

		var shouldExitAvoid =
			_state == DriveState.AvoidingObstacle
			&& _stateClock > AvoidHoldSeconds
			&& (!scan.FrontBlocked || scan.ClosestFrontDistance > AvoidObstacleInches * AvoidExitDistanceMultiplier);

		if ( shouldExitAvoid )
		{
			_state = DriveState.Driving;
			_avoidBias = 0f;
		}
	}

	private float ComputeSteerForDriving( ObstacleScan scan, float baseSteer, bool close )
	{
		if ( _state != DriveState.AvoidingObstacle )
			return baseSteer;

		var blendedTarget = MathX.Clamp(
			_avoidBias + baseSteer * AvoidWaypointSteerBlend,
			-1f,
			1f );

		var closeWeight = MathX.Clamp(
			1f - scan.ClosestFrontDistance / CloseObstacleInches,
			AvoidCloseBlendClampMin,
			AvoidCloseBlendClampMax );
		var blendWeight = close ? closeWeight : AvoidFarBlendWeight;

		return MathX.Clamp( MathX.Lerp( baseSteer, blendedTarget, blendWeight ), -1f, 1f );
	}

	private (float Throttle, float Brake) ComputeThrottleBrakeForDriving( ObstacleScan scan, float absAngle, bool close )
	{
		if ( _state == DriveState.AvoidingObstacle )
		{
			var brake = close
				? MathX.Clamp(
					AvoidBrakeBase + (1f - scan.ClosestFrontDistance / CloseObstacleInches) * AvoidBrakeCloseScale,
					0f,
					AvoidBrakeClampMax )
				: 0f;
			var throttle = MathX.Clamp(
				TurnThrottle + AvoidThrottleBump - brake * AvoidThrottleBrakeScale,
				AvoidThrottleFloor,
				MaxThrottle * AvoidThrottleCeilingRatio );
			return (throttle, brake);
		}

		if ( absAngle > TurnAngleSharp )
		{
			var brake = _chassis.TotalSpeed > TurnSpeedBrakeThreshold ? TurnHardBrake : 0f;
			return (TurnThrottle, brake);
		}

		if ( absAngle > TurnAngleMid )
			return (MaxThrottle * CruiseThrottleMidRatio, 0f);

		return (MaxThrottle, 0f);
	}

	private readonly record struct ObstacleScan(
		bool FrontBlocked,
		float ClosestFrontDistance,
		float LeftClearance,
		float RightClearance,
		float RearClearance );

	private ObstacleScan ScanObstacles()
	{
		var scene = Scene;
		if ( scene?.IsValid != true )
		{
			return new ObstacleScan(
				false,
				ObstacleRayDistance,
				SideRayDistance,
				SideRayDistance,
				SideRayDistance );
		}

		var origin = RayOrigin();
		var forward = ForwardFlat();
		var right = RightFlat();
		var root = VehicleRoot;

		var frontLeftOrigin = origin - right * BumperHalfWidth;
		var frontRightOrigin = origin + right * BumperHalfWidth;
		var midOrigin = origin - forward * (RayStartForward * MidOriginBehindFactor);

		var yaw = WorldRotation.Angles().yaw;
		var leftForwardDir = Rotation.FromYaw( yaw + ForwardConeYawDegrees ).Forward.WithZ( 0 ).Normal;
		var rightForwardDir = Rotation.FromYaw( yaw - ForwardConeYawDegrees ).Forward.WithZ( 0 ).Normal;

		var frontLeft = TraceObstacleRay( scene, root, frontLeftOrigin, forward, ObstacleRayDistance );
		var frontCenter = TraceObstacleRay( scene, root, origin, forward, ObstacleRayDistance );
		var frontRight = TraceObstacleRay( scene, root, frontRightOrigin, forward, ObstacleRayDistance );
		var leftForward = TraceObstacleRay( scene, root, frontLeftOrigin, leftForwardDir, ObstacleRayDistance * ForwardConeLengthFactor );
		var rightForward = TraceObstacleRay( scene, root, frontRightOrigin, rightForwardDir, ObstacleRayDistance * ForwardConeLengthFactor );

		var leftSideDir = (forward - right * SideRayForwardMix).Normal;
		var rightSideDir = (forward + right * SideRayForwardMix).Normal;
		var leftSide = TraceObstacleRay(
			scene,
			root,
			midOrigin - right * (BumperHalfWidth * MidOriginSideFactor),
			leftSideDir,
			SideRayDistance );
		var rightSide = TraceObstacleRay(
			scene,
			root,
			midOrigin + right * (BumperHalfWidth * MidOriginSideFactor),
			rightSideDir,
			SideRayDistance );

		var rearOrigin = origin - forward * (RayStartForward + RearOriginExtraForward);
		var rearLeft = TraceObstacleRay( scene, root, rearOrigin - right * BumperHalfWidth, -forward, SideRayDistance );
		var rearCenter = TraceObstacleRay( scene, root, rearOrigin, -forward, SideRayDistance );
		var rearRight = TraceObstacleRay( scene, root, rearOrigin + right * BumperHalfWidth, -forward, SideRayDistance );

		var frontLeftDist = ObstacleHitDistance( frontLeft, ObstacleRayDistance );
		var frontCenterDist = ObstacleHitDistance( frontCenter, ObstacleRayDistance );
		var frontRightDist = ObstacleHitDistance( frontRight, ObstacleRayDistance );
		var leftForwardDist = ObstacleHitDistance( leftForward, ObstacleRayDistance );
		var rightForwardDist = ObstacleHitDistance( rightForward, ObstacleRayDistance );
		var leftClearance = ObstacleHitDistance( leftSide, SideRayDistance );
		var rightClearance = ObstacleHitDistance( rightSide, SideRayDistance );
		var rearClearance = MathF.Min(
			ObstacleHitDistance( rearLeft, SideRayDistance ),
			MathF.Min(
				ObstacleHitDistance( rearCenter, SideRayDistance ),
				ObstacleHitDistance( rearRight, SideRayDistance ) ) );

		var closestFront = MathF.Min( frontLeftDist, MathF.Min( frontCenterDist, frontRightDist ) );
		var closestForwardCone = MathF.Min( closestFront, MathF.Min( leftForwardDist, rightForwardDist ) );
		var frontBlocked = closestForwardCone < ObstacleRayDistance;

		return new ObstacleScan( frontBlocked, closestForwardCone, leftClearance, rightClearance, rearClearance );
	}

	private SceneTraceResult TraceObstacleRay( Scene scene, GameObject root, Vector3 start, Vector3 direction, float length )
	{
		var hits = scene.Trace.Ray( start, start + direction * length )
			.Size( RaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		return hits.FirstOrDefault( hit => ClassifyObstacleHit( hit, out _ ) );
	}

	private float ObstacleHitDistance( SceneTraceResult hit, float fallbackLength )
	{
		return ClassifyObstacleHit( hit, out _ ) ? hit.Distance : fallbackLength;
	}

	private bool ClassifyObstacleHit( SceneTraceResult hit, out bool hardObstacle )
	{
		hardObstacle = false;
		if ( !hit.Hit )
			return false;

		if ( hit.HitPosition.z - VehiclePosition.z > MaxObstacleHitHeight )
			return false;

		if ( ObstacleHitIsVehicle( hit ) )
		{
			hardObstacle = true;
			return true;
		}

		var wallLike = hit.Normal.z <= ObstacleMaxNormalZ;
		if ( wallLike )
			hardObstacle = true;

		return wallLike;
	}

	private static bool ObstacleHitIsVehicle( SceneTraceResult hit )
	{
		var go = hit.GameObject;
		if ( !go.IsValid() )
			return false;

		return go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndAncestors ).IsValid()
			|| go.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndAncestors ).IsValid()
			|| go.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants ).IsValid()
			|| go.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants ).IsValid();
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
