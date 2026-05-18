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
	private const float FootprintForwardExtraInches = 60f;
	private const float SoftFootprintFanStepDegrees = 5f;
	private const float SoftFootprintFanMaxYawDegrees = 35f;
	private const float SoftFootprintTurnPulseSeconds = 0.1f;
	private const float FootprintFallbackAvoidSteer = 0.55f;
	private const float VehicleBaseHeightFromFloor = 40f;
	private const float VehicleRoofHeightFromFloor = 80f;
	private const float MaxClimbableObstacleHeight = 12f;
	private const float DrivableSurfaceMinNormalZ = 0.05f;
	private const float BodyScanHeightFromFloor = 42f;
	private const float LowObstacleScanHeightFromFloor = 18f;
	private const float LowObstacleRaySize = 4f;
	private const float RoofClearancePadding = 6f;
	private const float FanScanYawDegrees = 85f;
	private const float FanScanStepDegrees = 10f;
	private const float FanScanDistance = 1100f;
	private const float SpeedAvoidLookaheadDistance = 650f;
	private const float SpeedAvoidFullSpeedInches = 900f;
	private const float FanScanSideOriginFactor = 0.85f;
	private const float FanScanForwardDangerYaw = 20f;
	private const float AvoidExitDistanceMultiplier = 1.15f;
	private const float HillGradeProbeFarInches = 460f;
	private const float HillGroundProbeStartOffsetInches = 720f;
	private const float HillGroundProbeDownDistance = 3600f;
	private const float HillGradeMaxUpRisePerInch = 0.52f;
	private const float HillGradeMinRisePerInch = -0.24f;
	private const float HillSlopeHitHeightCoherenceInches = 115f;
	private const float HillGradeMinRayForwardDot = 0.52f;
	private const float MinSurfaceNormalZForDriveableSlopeOverride = 0.26f;
	private const float FlatTerrainMaxRiseInchesForVerticalFace = 6f;
	private const float AvoidSteerMagFarCap = 0.38f;
	private const float AvoidSteerMagSoftDistanceInches = 520f;
	private const float AvoidSteerMagFullDistanceInches = 165f;
	private const float AvoidSteerApproachSpeed = 6f;
	private const float AvoidSoftSteerMin = 0.18f;
	private const float AvoidRouteInfluenceClose = 0.12f;
	private const float AvoidRouteInfluenceFar = 0.42f;
	private const float AvoidBrakeBase = 0.15f;
	private const float AvoidBrakeCloseScale = 0.45f;
	private const float AvoidBrakeEarlyScale = 0.28f;
	private const float AvoidBrakeClampMax = 0.65f;
	private const float AvoidThrottleBump = 0.1f;
	private const float AvoidThrottleBrakeScale = 0.35f;
	private const float AvoidThrottleFloor = 0.22f;
	private const float AvoidThrottleCeilingRatio = 0.65f;
	private const float UnstickBrakingSteerScale = 0.35f;
	private const float UnstickStopSpeedInches = 12f;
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
	private const float SharpTurnFullBrakeReleaseAngle = 0.28f;
	private const float SharpTurnFullBrakeReleaseSpeed = 280f;
	private const float CruiseThrottleMidRatio = 0.72f;
	private const float RouteGuideSkipWidthMultiplier = 2.5f;
	private const float RepeatedObstacleMemoryDistance = 157.48f;
	private const float RepeatedObstacleReverseExtra = 80f;
	private const float WaypointBehindPassMaxDistance = 393.7f;
	private const float WaypointLosEndShrinkInches = 40f;
	private const float WaypointLosNoTargetForwardInches = 220f;
	private const float MaxVisibleWaypointHeightAboveVehicle = 100f;
	private const float LineOfSightCorridorVehicleWidthInches = 90f;

	[Property] public float MaxSteerAngle { get; set; } = 1f;
	[Property] public float MaxThrottle { get; set; } = 0.8f;
	[Property] public float TurnThrottle { get; set; } = 0.4f;
	[Property] public float StopDistance { get; set; } = 39.37f;
	[Property] public float PassedWaypointMissDistance { get; set; } = 157.48f;
	[Property] public int MaxWaypointSkipCount { get; set; } = 3;
	[Property] public float SkippedWaypointMissDistance { get; set; } = 393.7f;
	[Property] public int DriveLookaheadCount { get; set; } = 10;
	[Property] public int LineOfSightWaypointWindow { get; set; } = 15;

	[Property] public float ObstacleRayDistance { get; set; } = 720f;
	[Property] public float SideRayDistance { get; set; } = 420f;
	[Property] public float RayStartForward { get; set; } = 90f;
	[Property] public float RayHeight { get; set; } = BodyScanHeightFromFloor - VehicleBaseHeightFromFloor;
	[Property] public float RaySize { get; set; } = 32f;
	[Property] public float BumperHalfWidth { get; set; } = 78f;
	[Property] public float MaxObstacleHitHeight { get; set; } = VehicleRoofHeightFromFloor - VehicleBaseHeightFromFloor + RoofClearancePadding;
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
	public const int DebugDrawPoints = 1 << 0;
	public const int DebugDrawRays = 1 << 1;
	public const int DebugDrawArcs = 1 << 2;
	public const int DebugDrawSlope = 1 << 3;

	[Property] public int DebugDrawMode { get; set; } // Bitmask: 1=points, 2=rays, 4=arcs, 8=slope crawler

	private const float Wheelbase = 106f;
	private const float ArcCheckDistance = 600f;
	private const float ArcPlannerMaxDistance = 1800f;
	private const float ArcPlannerReactionSeconds = 0.75f;
	private const float ArcPlannerBrakeAcceleration = 650f;
	private const float ArcPlannerTraceSize = 18f;
	private const float ArcPlannerHardImpact = 0.72f;
	private const float ArcPlannerGrazingImpact = 0.25f;
	private const float ArcPlannerHardBrakeDistance = 330f;
	private const float ArcPlannerAvoidMaxDistance = 900f;
	private const float ArcPlannerPanicTimeSeconds = 0.55f;
	private const float ArcPlannerBrakeTimeSeconds = 1.15f;
	private const float ArcPlannerFarBrakeMax = 0.18f;
	private const float ArcPlannerNearBrakeMax = 0.42f;
	private const int ArcPlannerSegments = 18;
	private const int ArcSegments = 28;
	private const float ArcWidth = 40f;
	private const float SlopeCrawlerLength = 420f;
	private const int SlopeCrawlerSteps = 4;
	private const float SlopeCrawlerSideFactor = 0.72f;
	private const float SlopeCrawlerProbeUp = 90f;
	private const float SlopeCrawlerProbeDown = 160f;
	private const float SlopeCrawlerInitialMaxHeightDelta = 180f;
	private const float SlopeCrawlerStepMaxHeightDelta = 95f;
	private const float SlopeCrawlerMaxDriveableAngle = 50f;
	private const float SlopeCrawlerGroundMinNormalZ = 0.45f;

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
	private bool _softFootprintTurnActive;
	private float _softFootprintSteer;
	private TimeSince _softFootprintTurnClock;
	private bool _sharpTurnFullBrake;

	private enum DriveState
	{
		Driving,
		AvoidingObstacle,
		Braking,
		ReversingOut,
		StoppingAfterReverse,
		RecoveringForward
	}

	private DriveState _state;
	private TimeSince _stateClock;
	private int _stateStepTicks;

	/// <summary>Фокус wp за тик — нужен для дуги во время ReversingOut.</summary>
	private Vector3 _lastRouteFocusWorld;
	private float _surfaceCenterAngleDegrees;
	private bool _surfaceCenterDriveable = true;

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
	[Sync( SyncFlags.FromHost )] public int DebugNearestVisibleWaypointIndex { get; private set; } = -1;
	[Sync( SyncFlags.FromHost )] public Vector3 DebugNearestVisibleWaypointPosition { get; private set; }
	[Sync( SyncFlags.FromHost )] public int DebugDriveTargetWaypointIndex { get; private set; } = -1;
	[Sync( SyncFlags.FromHost )] public Vector3 DebugDriveTargetPosition { get; private set; }
	public string DebugDriveState => IsDriving ? ((DriveState)DebugDriveStateId).ToString() : "Idle";
	[Sync( SyncFlags.FromHost )] public string DebugBehaviorScript { get; private set; } = "Idle";
	[Sync( SyncFlags.FromHost )] public float DebugSurfaceAngleDegrees { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool DebugSurfaceDriveable { get; private set; } = true;
	public bool DebugShowPoints => HasDebugDraw( DebugDrawPoints );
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
		_sharpTurnFullBrake = false;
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
		_sharpTurnFullBrake = false;
		DebugCurrentWaypointIndex = -1;
		DebugCurrentWaypointPosition = Vector3.Zero;
		DebugReverseNeeded = 0f;
		DebugAvoidSide = 0f;
		UpdateDebugState();
		DebugBehaviorScript = "Idle";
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

	private static float HeightFromFloorToVehicleOffset( float heightFromFloor )
	{
		return heightFromFloor - VehicleBaseHeightFromFloor;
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

	private bool HasDebugDraw( int flag )
	{
		return (DebugDrawMode & flag) != 0;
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

	private void ClearNearestVisibleWaypointDebug()
	{
		DebugNearestVisibleWaypointIndex = -1;
		DebugNearestVisibleWaypointPosition = Vector3.Zero;
	}

	private void UpdateDriveTargetDebug( int waypointIndex, Vector3 targetWorld )
	{
		DebugDriveTargetWaypointIndex = waypointIndex;
		DebugDriveTargetPosition = targetWorld;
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
			if ( _engineStartDelay > 0 )
			{
				DebugBehaviorScript = "Engine start";
				return;
			}

			_chassis.EngineIgnition = true;
			_engineStarted = true;
		}

		UpdateWaypointsList();
		if ( _waypoints.Count == 0 )
		{
			UpdateDebugState();
			DebugBehaviorScript = "No waypoints";
			ApplyInput( 0, 0, 0.2f, 1 );
			return;
		}

		UpdateDebugState();

		if ( _state == DriveState.Driving && TryRecoverFromReverseGear() )
		{
			DebugBehaviorScript = "Gear fix";
			return;
		}

		var vehiclePos = VehiclePosition;
		var hasRouteFocus = TryPickFarthestVisibleWaypointWorld( vehiclePos, out var routeFocusWorld, out var routeFocusWaypointIndex );
		if ( !hasRouteFocus )
		{
			routeFocusWorld = GetCurrentWaypointTargetWorld( vehiclePos );
			routeFocusWaypointIndex = DebugCurrentWaypointIndex;
		}
		UpdateDriveTargetDebug( routeFocusWaypointIndex, routeFocusWorld );
		_lastRouteFocusWorld = routeFocusWorld;

		var scan = ScanObstacles( routeFocusWorld );
		UpdateDebugScan( scan );
		UpdateDebugSurfaceScan();

		if ( !SurfaceAllowsForwardDriving()
			&& (_state == DriveState.Driving || _state == DriveState.AvoidingObstacle)
			&& IsBlockedByObstacle( scan ) )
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
			UpdateDebugBehaviorScript( scan );
			return;
		}

		DriveToWaypoint( scan, routeFocusWorld, hasRouteFocus );
		UpdateDebugBehaviorScript( scan );
	}

	private void UpdateDebugBehaviorScript( ObstacleScan? scan )
	{
		if ( !_engineStarted && _engineStartDelay > 0f )
		{
			DebugBehaviorScript = "Engine start";
			return;
		}

		if ( _waypoints.Count == 0 )
		{
			DebugBehaviorScript = "No waypoints";
			return;
		}

		switch ( _state )
		{
			case DriveState.Driving:
				DebugBehaviorScript = _sharpTurnFullBrake ? "Hard cornering" : "Route driving";
				return;
			case DriveState.AvoidingObstacle:
				DebugBehaviorScript = scan is { } s && IsHeavyAvoid( s ) ? "Heavy avoid" : "Light avoid";
				return;
			case DriveState.Braking:
				DebugBehaviorScript = "Unstick braking";
				return;
			case DriveState.ReversingOut:
				DebugBehaviorScript = "Unstick reverse";
				return;
			case DriveState.StoppingAfterReverse:
				DebugBehaviorScript = "Unstick stop";
				return;
			case DriveState.RecoveringForward:
				DebugBehaviorScript = "Unstick recover";
				return;
			default:
				DebugBehaviorScript = "Unknown";
				return;
		}
	}

	private void UpdateDebugScan( ObstacleScan scan )
	{
		DebugFrontDistance = scan.ClosestFrontDistance;
		DebugLeftClearance = scan.LeftClearance;
		DebugRightClearance = scan.RightClearance;
		DebugRearClearance = scan.RearClearance;
		DebugReverseNeeded = _neededReverseDistance;
		DebugAvoidSide = _avoidBias != 0f ? _avoidBias : scan.BestClearPathSteer;
	}

	private void UpdateDebugSurfaceScan()
	{
		var scene = Scene;
		var root = VehicleRoot;
		DebugSurfaceAngleDegrees = 0f;
		DebugSurfaceDriveable = true;
		_surfaceCenterAngleDegrees = 0f;
		_surfaceCenterDriveable = true;

		if ( scene?.IsValid != true )
			return;

		var forward = ForwardFlat();
		var right = RightFlat();
		var origin = VehiclePosition;
		var side = BumperHalfWidth * SlopeCrawlerSideFactor;
		var laneOffsets = new[] { 0f, -side, side };
		var drawDebug = HasDebugDraw( DebugDrawSlope );
		var expectedGroundZ = VehiclePosition.z - VehicleBaseHeightFromFloor;

		foreach ( var laneOffset in laneOffsets )
		{
			var laneAngle = 0f;
			var laneDriveable = true;

			if ( !TrySampleCrawlerGround(
				scene,
				root,
				origin + right * laneOffset,
				expectedGroundZ,
				SlopeCrawlerInitialMaxHeightDelta,
				out var previous ) )
			{
				laneDriveable = false;
				laneAngle = 90f;
				ApplySlopeCrawlerLaneResult( laneOffset, laneAngle, laneDriveable );
				continue;
			}

			for ( var step = 1; step <= SlopeCrawlerSteps; step++ )
			{
				var dist = SlopeCrawlerLength * step / SlopeCrawlerSteps;
				var probe = origin + forward * dist + right * laneOffset;
				if ( TryTraceSlopeCrawlerWall( scene, root, previous, probe, out var wallHit ) )
				{
					laneAngle = 90f;
					laneDriveable = false;

					if ( drawDebug )
						DrawDebugSlopeCrawlerWall( previous, wallHit.HitPosition );

					break;
				}

				if ( !TrySampleCrawlerGround(
					scene,
					root,
					probe,
					previous.z,
					SlopeCrawlerStepMaxHeightDelta,
					out var current ) )
				{
					laneDriveable = false;
					break;
				}

				var horizontal = (current - previous).WithZ( 0f ).Length;
				var angle = horizontal > 1f
					? MathF.Atan2( current.z - previous.z, horizontal ) * 180f / MathF.PI
					: 0f;
				var absAngle = MathF.Abs( angle );
				if ( absAngle > MathF.Abs( laneAngle ) )
					laneAngle = angle;

				var driveable = absAngle <= SlopeCrawlerMaxDriveableAngle;
				laneDriveable &= driveable;

				if ( drawDebug )
					DrawDebugSlopeCrawlerSegment( previous, current, driveable );

				previous = current;
			}

			ApplySlopeCrawlerLaneResult( laneOffset, laneAngle, laneDriveable );
		}
	}

	private void ApplySlopeCrawlerLaneResult( float laneOffset, float laneAngle, bool laneDriveable )
	{
		if ( MathF.Abs( laneAngle ) > MathF.Abs( DebugSurfaceAngleDegrees ) )
			DebugSurfaceAngleDegrees = laneAngle;

		DebugSurfaceDriveable &= laneDriveable;

		if ( MathF.Abs( laneOffset ) > 0.01f )
			return;

		_surfaceCenterAngleDegrees = laneAngle;
		_surfaceCenterDriveable = laneDriveable;
	}

	private bool TrySampleCrawlerGround(
		Scene scene,
		GameObject root,
		Vector3 xyPosition,
		float expectedGroundZ,
		float maxHeightDelta,
		out Vector3 groundPosition )
	{
		var baseXY = xyPosition.WithZ( 0f );
		var start = baseXY.WithZ( expectedGroundZ + SlopeCrawlerProbeUp );
		var end = start + Vector3.Down * SlopeCrawlerProbeDown;
		var hit = scene.Trace.Ray( start, end )
			.Size( LowObstacleRaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll()
			.Where( h => SlopeCrawlerHitLooksLikeGround( h ) )
			.Where( h => MathF.Abs( h.HitPosition.z - expectedGroundZ ) <= maxHeightDelta )
			.OrderBy( h => MathF.Abs( h.HitPosition.z - expectedGroundZ ) )
			.FirstOrDefault();

		if ( !hit.Hit )
		{
			groundPosition = default;
			return false;
		}

		groundPosition = hit.HitPosition;
		return true;
	}

	private static bool SlopeCrawlerHitLooksLikeGround( SceneTraceResult hit )
	{
		if ( !hit.Hit || !hit.GameObject.IsValid() )
			return false;

		return hit.Normal.z >= SlopeCrawlerGroundMinNormalZ;
	}

	private bool TryTraceSlopeCrawlerWall( Scene scene, GameObject root, Vector3 previousGround, Vector3 nextProbe, out SceneTraceResult wallHit )
	{
		var start = previousGround + Vector3.Up * LowObstacleScanHeightFromFloor;
		var end = nextProbe.WithZ( previousGround.z ) + Vector3.Up * LowObstacleScanHeightFromFloor;
		var delta = end - start;
		var flat = delta.WithZ( 0f );
		var direction = flat.LengthSquared > 1f ? flat.Normal : ForwardFlat();

		var hits = scene.Trace.Ray( start, end )
			.Size( LowObstacleRaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		wallHit = hits
			.OrderBy( h => h.Distance )
			.FirstOrDefault( h =>
				!TraceHitIsOwnVehicle( h, root )
				&& h.Hit
				&& h.GameObject.IsValid()
				&& h.Normal.z < SlopeCrawlerGroundMinNormalZ );

		return wallHit.Hit;
	}

	private void DrawDebugSlopeCrawlerSegment( Vector3 from, Vector3 to, bool driveable )
	{
		var color = driveable ? Color.Green : Color.Red;
		DebugOverlay.Line( from + Vector3.Up * 8f, to + Vector3.Up * 8f, color );
		DebugOverlay.Sphere( new Sphere( to + Vector3.Up * 8f, 5f ), color );
	}

	private void DrawDebugSlopeCrawlerWall( Vector3 fromGround, Vector3 hitPosition )
	{
		var from = fromGround + Vector3.Up * LowObstacleScanHeightFromFloor;
		DebugOverlay.Line( from, hitPosition, Color.Red );
		DebugOverlay.Sphere( new Sphere( hitPosition, 7f ), Color.Red );
	}

	private bool SurfaceAllowsForwardDriving()
	{
		return _surfaceCenterDriveable
			&& MathF.Abs( _surfaceCenterAngleDegrees ) <= SlopeCrawlerMaxDriveableAngle;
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
		var frontTooClose = scan.FrontBlocked && (
			scan.ClosestFrontDistance < BlockedObstacleInches
			|| IsForwardDangerCloserThan( scan, BlockedObstacleInches ) );
		var forwardNearlyStopped = Math.Abs( _chassis.ForwardSpeed ) < StuckSpeedInches;
		var demandingForwardMotion = _state == DriveState.AvoidingObstacle || _chassis.Throttle > ThrottleStickThreshold;

		if ( frontTooClose && forwardNearlyStopped && demandingForwardMotion )
			return true;

		var lowSpeed = _chassis.TotalSpeed < StuckSpeedInches * StuckLowSpeedMultiplier && forwardNearlyStopped;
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

	private bool IsForwardDangerCloserThan( ObstacleScan scan, float distance )
	{
		if ( scan.ForwardDanger <= 0f )
			return false;

		var threshold = 1f - MathX.Clamp( distance / SpeedAvoidLookaheadDistance, 0f, 1f );
		return scan.ForwardDanger >= threshold;
	}

	private void StartUnstick( ObstacleScan scan )
	{
		var repeatedObstacleCount = RegisterObstacleHit( scan );
		_avoidBias = PickUnstickSteer( scan );
		_unstickAttemptCount++;
		if ( repeatedObstacleCount > 0 && repeatedObstacleCount % 2 == 1 && CanReverseTurnToSide( scan, -_avoidBias ) )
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
			case DriveState.StoppingAfterReverse:
				RunUnstickStopAfterReverse( tr );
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

		var revSteer = PickReverseSteerForWaypoint();
		ApplyReverseInput( revSteer, ReverseGas );

		var drawArcReverse = HasDebugDraw( DebugDrawArcs );
		if ( drawArcReverse )
		{
			var canMk = CanMakeTurnAtCurrentSpeed( revSteer );
			DrawDebugTurnArc( revSteer, canMk, _lastRouteFocusWorld, forceReversingVisualization: true );
		}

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

		ApplyInput( 0f, 0f, 1f, 0f );
		_state = DriveState.StoppingAfterReverse;
		_stateStepTicks = 0;
		_stateClock = 0;
		Log.Info( $"[RaceBot] Unstick: stop after reverse. gear={tr?.Gear}" );
	}

	private void RunUnstickStopAfterReverse( Transmission tr )
	{
		ApplyInput( 0f, 0f, 1f, 0f );
		if ( _stateClock < UnstickBrakeSeconds && _chassis.TotalSpeed > UnstickStopSpeedInches )
			return;

		tr?.ShiftInto( 0, instant: true );
		tr?.ShiftInto( 1, instant: true );
		ApplyInput( _avoidBias, 1f, 0f, 0f );
		_state = DriveState.RecoveringForward;
		_stateStepTicks = 0;
		_stateClock = 0;
		Log.Info( $"[RaceBot] Unstick: D after short reverse. gear={tr?.Gear}" );
	}

	private void RunUnstickRecovering( ObstacleScan scan, Transmission tr )
	{
		if ( tr is { IsValid: true } && tr.Gear < 1 )
		{
			ApplyInput( _avoidBias, 1f, 0f, 0f );
			tr.ShiftInto( 1, instant: true );
			return;
		}

		if ( SurfaceAllowsForwardDriving() )
		{
			ApplyInput( 0f, 1f, 0f, 0f );
			_state = DriveState.Driving;
			_avoidBias = 0f;
			_unstickAttemptCount = 0;
			_checkingBlocked = false;
			_checkingFallbackBlocked = false;
			Log.Info( $"[RaceBot] Unstick recover skipped: driveable slope. surf={DebugSurfaceAngleDegrees:F0}" );
			return;
		}

		ApplyInput( _avoidBias, 1f, 0f, 0f );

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

	private float PickReverseSteerForWaypoint()
	{
		var waypointSteer = PickWaypointSteerSide();
		if ( waypointSteer != 0f )
			return -waypointSteer * AvoidSteerStrong;

		return -_avoidBias;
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

	private float PickUnstickSteer( ObstacleScan scan )
	{
		var waypointSide = PickWaypointSteerSide();
		if ( waypointSide != 0f && CanReverseTurnToSide( scan, waypointSide ) )
			return waypointSide * AvoidSteerStrong;

		var clearanceSide = PickClearanceSteerSide( scan );
		if ( clearanceSide != 0f )
			return clearanceSide * AvoidSteerStrong;

		if ( waypointSide != 0f )
			return waypointSide * AvoidSteerStrong;

		return _avoidBias != 0f ? _avoidBias : AvoidSteerStrong;
	}

	private float PickWaypointSteerSide()
	{
		if ( _currentWaypointIndex < 0 || _currentWaypointIndex >= _waypoints.Count )
			return 0f;

		var waypoint = _waypoints[_currentWaypointIndex];
		if ( !waypoint.IsValid() )
			return 0f;

		var toWaypoint = (waypoint.WorldPosition - VehiclePosition).WithZ( 0 );
		if ( toWaypoint.LengthSquared <= 1f )
			return 0f;

		var side = toWaypoint.Normal.Dot( RightFlat() );
		if ( MathF.Abs( side ) < 0.12f )
			return 0f;

		return -MathF.Sign( side );
	}

	private float PickClearanceSteerSide( ObstacleScan scan )
	{
		if ( scan.LeftClearance > scan.RightClearance + SidePreferGapScanInches )
			return 1f;
		if ( scan.RightClearance > scan.LeftClearance + SidePreferGapScanInches )
			return -1f;

		return 0f;
	}

	private bool CanReverseTurnToSide( ObstacleScan scan, float side )
	{
		if ( side > 0f )
			return scan.LeftClearance >= RequiredSideClearance;
		if ( side < 0f )
			return scan.RightClearance >= RequiredSideClearance;

		return false;
	}

	private float PickDrivingAvoidSteer( ObstacleScan scan )
	{
		var steer = MathF.Abs( scan.BestAvoidSteer ) > AvoidSoftSteerMin
			? scan.BestAvoidSteer
			: scan.BestClearPathSteer;

		if ( MathF.Abs( steer ) <= AvoidSoftSteerMin )
			return PickSideSteer( scan );

		steer = MathX.Clamp( steer, -AvoidSteerStrong, AvoidSteerStrong );

		var d = scan.ClosestFrontDistance;
		var maxMag =
			d <= AvoidSteerMagFullDistanceInches ? AvoidSteerStrong
				: d >= AvoidSteerMagSoftDistanceInches ? AvoidSteerMagFarCap
				: MathX.Lerp(
					AvoidSteerStrong,
					AvoidSteerMagFarCap,
					(d - AvoidSteerMagFullDistanceInches)
					/ (AvoidSteerMagSoftDistanceInches - AvoidSteerMagFullDistanceInches) );
		maxMag = MathX.Clamp( maxMag, AvoidSteerMagFarCap, AvoidSteerStrong );

		var sign = steer >= 0f ? 1f : -1f;
		var abs = MathF.Abs( steer );
		if ( abs <= maxMag )
			return steer;

		return sign * maxMag;
	}

	private void DriveToWaypoint( ObstacleScan scan, Vector3 routeFocusWorld, bool hasRouteFocus )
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

		var targetPos = routeFocusWorld;
		var toTarget = (targetPos - vehiclePos).WithZ( 0 ).Normal;
		var forward = ForwardFlat();
		var angle = MathF.Atan2( forward.Cross( toTarget ).z, forward.Dot( toTarget ) );
		var baseSteer = MathX.Clamp( angle / MathF.PI, -MaxSteerAngle, MaxSteerAngle );

		var slopeOverride = SurfaceAllowsForwardDriving();
		var close = !slopeOverride && (scan.ClosestFrontDistance < CloseObstacleInches || IsForwardDangerCloserThan( scan, CloseObstacleInches ));
		var heavyAvoid = !slopeOverride && IsHeavyAvoid( scan );
		var legacyAvoidSteer = ComputeSteerForDriving( scan, baseSteer, close );
		var desiredSteer = heavyAvoid ? legacyAvoidSteer : baseSteer;
		var absAngle = MathF.Abs( angle );
		var arcPlan = PlanArcDrive( desiredSteer, baseSteer );
		var arcBlocked = arcPlan.Blocked && !slopeOverride;
		var steer = slopeOverride ? desiredSteer : arcPlan.Steer;

		if ( arcBlocked )
		{
			_avoidBias = steer;
			if ( _state == DriveState.Driving )
			{
				_state = DriveState.AvoidingObstacle;
				_stateClock = 0;
			}
		}
		else if ( _state == DriveState.AvoidingObstacle && (!heavyAvoid || slopeOverride) )
		{
			_state = DriveState.Driving;
			_avoidBias = 0f;
		}

		var emergencyBrake = 0f;
		if ( heavyAvoid && close )
		{
			var legacyBrake = ComputeThrottleBrakeForDriving( scan, absAngle, close ).Brake;
			emergencyBrake = scan.LowFrontBlocked
				? legacyBrake
				: MathF.Min( legacyBrake, ArcPlannerNearBrakeMax );
		}
		var throttle = 1f;
		var brake = slopeOverride
			? MathF.Min( arcPlan.Brake, ArcPlannerFarBrakeMax )
			: MathF.Max( arcPlan.Brake, emergencyBrake );

		DrawDebugTurnArc( steer, !arcBlocked && arcPlan.SpeedOk, routeFocusWorld, forceReversingVisualization: false );

		ApplyInput( steer, throttle, brake, 0f );
	}

	private int EffectiveRouteLookaheadCount( bool frontBlocked, float closestFront )
	{
		var nearBlock =
			frontBlocked
			&& closestFront < AvoidObstacleInches;

		if ( nearBlock || _state == DriveState.AvoidingObstacle )
			return 0;

		return DriveLookaheadCount;
	}

	private Vector3 GetCurrentWaypointTargetWorld( Vector3 vehiclePos )
	{
		if ( _currentWaypointIndex < 0 || _currentWaypointIndex >= _waypoints.Count )
			return vehiclePos + ForwardFlat() * WaypointLosNoTargetForwardInches;

		var waypoint = _waypoints[_currentWaypointIndex];
		return waypoint.IsValid()
			? waypoint.WorldPosition
			: vehiclePos + ForwardFlat() * WaypointLosNoTargetForwardInches;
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

			if ( !ShouldSkipWaypoint( vehiclePos, _currentWaypointIndex, waypoint, scan ) )
				break;

			waypoint.WasPassed = true;
			_currentWaypointIndex++;
			skipped = true;
		}

		return skipped;
	}

	private bool ShouldSkipWaypoint( Vector3 vehiclePos, int waypointListIndex, RaceBotWaypoint waypoint, ObstacleScan scan )
	{
		var waypointPos = waypoint.WorldPosition;
		var toWaypoint = (waypointPos - vehiclePos).WithZ( 0 );
		var forward = ForwardFlat();
		var right = RightFlat();
		var aheadDistance = toWaypoint.Dot( forward );
		var sideMiss = MathF.Abs( toWaypoint.Dot( right ) );

		if ( IsPastWaypointOnRoute( vehiclePos, waypointListIndex ) )
			return true;

		if ( aheadDistance < -StopDistance && sideMiss <= SkippedWaypointMissDistance )
			return true;

		if ( !scan.FrontBlocked || scan.ClosestFrontDistance > AvoidObstacleInches )
			return false;

		var targetIsNearObstacle = aheadDistance > 0f
			&& aheadDistance <= scan.ClosestFrontDistance + StopDistance
			&& sideMiss <= SkippedWaypointMissDistance;
		return targetIsNearObstacle;
	}

	private bool IsPastWaypointOnRoute( Vector3 vehiclePos, int waypointIndex )
	{
		if ( waypointIndex < 0 || waypointIndex >= _waypoints.Count - 1 )
			return false;

		var waypoint = _waypoints[waypointIndex];
		var nextWaypoint = _waypoints[waypointIndex + 1];
		if ( !waypoint.IsValid() || !nextWaypoint.IsValid() )
			return false;

		var route = (nextWaypoint.WorldPosition - waypoint.WorldPosition).WithZ( 0 );
		if ( route.LengthSquared <= 1f )
			return false;

		var routeDirection = route.Normal;
		var toVehicle = (vehiclePos - waypoint.WorldPosition).WithZ( 0 );
		var progress = toVehicle.Dot( routeDirection );
		if ( progress <= StopDistance )
			return false;

		var sideMiss = (toVehicle - routeDirection * progress).Length;
		return sideMiss <= SkippedWaypointMissDistance * RouteGuideSkipWidthMultiplier;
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
		var avoidDistance = ComputeAvoidEnterDistance();
		var shouldAvoid = scan.FrontBlocked && scan.ClosestFrontDistance < avoidDistance;

		if ( SurfaceAllowsForwardDriving() )
		{
			if ( _state == DriveState.AvoidingObstacle && _stateClock > AvoidHoldSeconds )
			{
				_state = DriveState.Driving;
				_avoidBias = 0f;
			}
			return;
		}

		if ( scan.FootprintForwardBlocked && scan.FootprintAvoidSteer != 0f )
		{
			_avoidBias = scan.FootprintAvoidSteer;
			if ( _state == DriveState.Driving )
			{
				_state = DriveState.AvoidingObstacle;
				_stateClock = 0;
			}
			return;
		}

		if ( shouldAvoid )
		{
			var desired = PickDrivingAvoidSteer( scan );
			var step = AvoidSteerApproachSpeed * Time.Delta;
			_avoidBias += MathX.Clamp( desired - _avoidBias, -step, step );
			if ( _state == DriveState.Driving )
			{
				_state = DriveState.AvoidingObstacle;
				_stateClock = 0;
			}
			return;
		}

		var shouldExitAvoid =
			_state == DriveState.AvoidingObstacle
			&& _stateClock > AvoidHoldSeconds
			&& (!scan.FrontBlocked || scan.ClosestFrontDistance > avoidDistance * AvoidExitDistanceMultiplier);

		if ( shouldExitAvoid )
		{
			_state = DriveState.Driving;
			_avoidBias = 0f;
		}
	}

	private bool IsHeavyAvoid( ObstacleScan scan )
	{
		if ( SurfaceAllowsForwardDriving() )
			return false;

		var close = scan.ClosestFrontDistance < CloseObstacleInches
			|| IsForwardDangerCloserThan( scan, CloseObstacleInches );
		return (scan.FootprintForwardBlocked && scan.FootprintAvoidSteer != 0f)
			|| (scan.LowFrontBlocked && close);
	}

	private float ComputeAvoidEnterDistance()
	{
		var speedFactor = MathX.Clamp( _chassis.TotalSpeed / SpeedAvoidFullSpeedInches, 0f, 1f );
		return MathX.Lerp( AvoidObstacleInches, SpeedAvoidLookaheadDistance, speedFactor );
	}

	private float ComputeSteerForDriving( ObstacleScan scan, float baseSteer, bool close )
	{
		if ( _state != DriveState.AvoidingObstacle )
			return baseSteer;

		if ( !IsHeavyAvoid( scan ) )
			return MathX.Clamp( _avoidBias, -1f, 1f );

		if ( scan.FootprintForwardBlocked && scan.FootprintAvoidSteer != 0f )
			return scan.FootprintAvoidSteer;

		if ( scan.LowFrontBlocked )
			return _avoidBias;

		var routeInfluence = close
			? AvoidRouteInfluenceClose
			: MathX.Lerp(
				AvoidRouteInfluenceClose,
				AvoidRouteInfluenceFar,
				MathX.Clamp( scan.ClosestFrontDistance / AvoidObstacleInches, 0f, 1f ) );

		return MathX.Clamp( MathX.Lerp( _avoidBias, baseSteer, routeInfluence ), -1f, 1f );
	}

	private (float Throttle, float Brake) ComputeThrottleBrakeForDriving( ObstacleScan scan, float absAngle, bool close )
	{
		if ( _state == DriveState.AvoidingObstacle )
		{
			_sharpTurnFullBrake = false;
			if ( !IsHeavyAvoid( scan ) )
				return (1f, 0f);

			if ( scan.LowFrontBlocked && close )
				return (1f, AvoidBrakeClampMax);

			var brake = close
				? MathX.Clamp(
					AvoidBrakeBase + (1f - scan.ClosestFrontDistance / CloseObstacleInches) * AvoidBrakeCloseScale,
					0f,
					AvoidBrakeClampMax )
				: MathX.Clamp( scan.ForwardDanger * AvoidBrakeEarlyScale, 0f, AvoidBrakeClampMax );
			return (1f, brake);
		}

		if ( _sharpTurnFullBrake )
		{
			if ( absAngle < SharpTurnFullBrakeReleaseAngle
				|| _chassis.TotalSpeed <= SharpTurnFullBrakeReleaseSpeed )
				_sharpTurnFullBrake = false;
		}
		else if ( absAngle > TurnAngleSharp && _chassis.TotalSpeed > SharpTurnFullBrakeReleaseSpeed )
		{
			_sharpTurnFullBrake = true;
		}

		if ( _sharpTurnFullBrake )
			return (1f, 1f);

		if ( absAngle > TurnAngleSharp )
		{
			var brake = _chassis.TotalSpeed > TurnSpeedBrakeThreshold ? TurnHardBrake : 0f;
			return (1f, brake);
		}

		if ( absAngle > TurnAngleMid )
			return (1f, 0f);

		return (1f, 0f);
	}

	private readonly record struct ObstacleScan(
		bool FrontBlocked,
		bool LowFrontBlocked,
		bool FootprintForwardBlocked,
		float ClosestFrontDistance,
		float LeftClearance,
		float RightClearance,
		float RearClearance,
		float BestAvoidSteer,
		float BestClearPathSteer,
		float FootprintAvoidSteer,
		float ForwardDanger );

	private readonly record struct FanScanResult(
		float BestAvoidSteer,
		float BestClearPathSteer,
		float ForwardDanger );

	private readonly record struct ArcTraceResult(
		bool Blocked,
		float HitDistance,
		float Impact );

	private readonly record struct ArcDrivePlan(
		float Steer,
		float Brake,
		bool Blocked,
		float HitDistance,
		float Impact,
		bool SpeedOk,
		float Score );

	private ObstacleScan ScanObstacles( Vector3 routeFocusWorld )
	{
		var scene = Scene;
		if ( scene?.IsValid != true )
		{
			return new ObstacleScan(
				false,
				false,
				false,
				ObstacleRayDistance,
				SideRayDistance,
				SideRayDistance,
				SideRayDistance,
				0f,
				0f,
				0f,
				0f );
		}

		var origin = RayOrigin();
		var lowOrigin = VehiclePosition
			+ ForwardFlat() * RayStartForward
			+ Vector3.Up * HeightFromFloorToVehicleOffset( LowObstacleScanHeightFromFloor );
		var forward = ForwardFlat();
		var right = RightFlat();
		var root = VehicleRoot;

		var frontLeftOrigin = origin - right * BumperHalfWidth;
		var frontRightOrigin = origin + right * BumperHalfWidth;
		var lowFrontLeftOrigin = lowOrigin - right * BumperHalfWidth;
		var lowFrontRightOrigin = lowOrigin + right * BumperHalfWidth;
		var midOrigin = origin - forward * (RayStartForward * MidOriginBehindFactor);

		var yaw = WorldRotation.Angles().yaw;
		var leftForwardDir = Rotation.FromYaw( yaw + ForwardConeYawDegrees ).Forward.WithZ( 0 ).Normal;
		var rightForwardDir = Rotation.FromYaw( yaw - ForwardConeYawDegrees ).Forward.WithZ( 0 ).Normal;

		var frontLeft = TraceObstacleRay( scene, root, frontLeftOrigin, forward, ObstacleRayDistance );
		var frontCenter = TraceObstacleRay( scene, root, origin, forward, ObstacleRayDistance );
		var frontRight = TraceObstacleRay( scene, root, frontRightOrigin, forward, ObstacleRayDistance );
		var lowFrontLeft = TraceObstacleRay( scene, root, lowFrontLeftOrigin, forward, ObstacleRayDistance, LowObstacleRaySize );
		var lowFrontCenter = TraceObstacleRay( scene, root, lowOrigin, forward, ObstacleRayDistance, LowObstacleRaySize );
		var lowFrontRight = TraceObstacleRay( scene, root, lowFrontRightOrigin, forward, ObstacleRayDistance, LowObstacleRaySize );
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
		var footprintForwardLength = RayStartForward + RearOriginExtraForward + FootprintForwardExtraInches;
		var footprintLeft = TraceFootprintRay( scene, root, rearOrigin - right * BumperHalfWidth, forward, footprintForwardLength );
		var footprintCenter = TraceFootprintRay( scene, root, rearOrigin, forward, footprintForwardLength );
		var footprintRight = TraceFootprintRay( scene, root, rearOrigin + right * BumperHalfWidth, forward, footprintForwardLength );

		var frontLeftDist = ObstacleRayBlockedDistance( scene, root, frontLeft, ObstacleRayDistance, forward );
		var frontCenterDist = ObstacleRayBlockedDistance( scene, root, frontCenter, ObstacleRayDistance, forward );
		var frontRightDist = ObstacleRayBlockedDistance( scene, root, frontRight, ObstacleRayDistance, forward );
		var lowFrontLeftDist = ObstacleRayBlockedDistance( scene, root, lowFrontLeft, ObstacleRayDistance, forward );
		var lowFrontCenterDist = ObstacleRayBlockedDistance( scene, root, lowFrontCenter, ObstacleRayDistance, forward );
		var lowFrontRightDist = ObstacleRayBlockedDistance( scene, root, lowFrontRight, ObstacleRayDistance, forward );
		var leftForwardDist = ObstacleRayBlockedDistance( scene, root, leftForward, ObstacleRayDistance * ForwardConeLengthFactor, leftForwardDir );
		var rightForwardDist = ObstacleRayBlockedDistance( scene, root, rightForward, ObstacleRayDistance * ForwardConeLengthFactor, rightForwardDir );
		var leftClearance = ObstacleRayBlockedDistance( scene, root, leftSide, SideRayDistance, leftSideDir );
		var rightClearance = ObstacleRayBlockedDistance( scene, root, rightSide, SideRayDistance, rightSideDir );
		var rearClearance = MathF.Min(
			ObstacleRayBlockedDistance( scene, root, rearLeft, SideRayDistance, -forward ),
			MathF.Min(
				ObstacleRayBlockedDistance( scene, root, rearCenter, SideRayDistance, -forward ),
				ObstacleRayBlockedDistance( scene, root, rearRight, SideRayDistance, -forward ) ) );
		var footprintLeftDist = ObstacleRayBlockedDistance( scene, root, footprintLeft, footprintForwardLength, forward );
		var footprintCenterDist = ObstacleRayBlockedDistance( scene, root, footprintCenter, footprintForwardLength, forward );
		var footprintRightDist = ObstacleRayBlockedDistance( scene, root, footprintRight, footprintForwardLength, forward );

		var closestBodyFront = MathF.Min( frontLeftDist, MathF.Min( frontCenterDist, frontRightDist ) );
		var closestLowFront = MathF.Min( lowFrontLeftDist, MathF.Min( lowFrontCenterDist, lowFrontRightDist ) );
		var closestFront = MathF.Min( closestBodyFront, closestLowFront );
		var frontBlocked = closestFront < ObstacleRayDistance;
		var lowFrontBlocked = closestLowFront < ObstacleRayDistance;
		var footprintForwardBlocked =
			footprintLeftDist < footprintForwardLength
			|| footprintCenterDist < footprintForwardLength
			|| footprintRightDist < footprintForwardLength;
		var footprintAvoidSteer = ComputeFootprintAvoidSteer(
			scene,
			root,
			rearOrigin,
			forward,
			right,
			footprintLeftDist,
			footprintCenterDist,
			footprintRightDist,
			footprintForwardLength );
		var toFocus = (routeFocusWorld - VehiclePosition).WithZ( 0 );
		var routeDirection = toFocus.LengthSquared > 4f
			? toFocus.Normal
			: ComputeRouteGuideDirection(
				forward,
				EffectiveRouteLookaheadCount( frontBlocked, closestFront ) );
		var fan = ScanForwardFan( scene, root, origin, lowOrigin, forward, right, routeDirection, closestFront );
		leftClearance = MathF.Min( leftClearance, leftForwardDist );
		rightClearance = MathF.Min( rightClearance, rightForwardDist );

		return new ObstacleScan(
			frontBlocked,
			lowFrontBlocked,
			footprintForwardBlocked,
			closestFront,
			leftClearance,
			rightClearance,
			rearClearance,
			fan.BestAvoidSteer,
			fan.BestClearPathSteer,
			footprintAvoidSteer,
			fan.ForwardDanger );
	}

	private Vector3 ComputeRouteGuideDirection( Vector3 fallbackDirection, int lookaheadCount )
	{
		if ( _currentWaypointIndex < 0 || _currentWaypointIndex >= _waypoints.Count )
			return fallbackDirection;

		var maxIndex = Math.Min(
			_currentWaypointIndex + Math.Max( 0, lookaheadCount ),
			_waypoints.Count - 1 );
		var vehiclePos = VehiclePosition;
		var directionSum = Vector3.Zero;
		var totalWeight = 0f;

		for ( var i = _currentWaypointIndex; i <= maxIndex; i++ )
		{
			var waypoint = _waypoints[i];
			if ( !waypoint.IsValid() )
				continue;

			var toWaypoint = (waypoint.WorldPosition - vehiclePos).WithZ( 0 );
			if ( toWaypoint.LengthSquared <= 1f )
				continue;

			var step = i - _currentWaypointIndex;
			var weight = 1f + step;
			directionSum += toWaypoint.Normal * weight;
			totalWeight += weight;
		}

		if ( totalWeight <= 0f || directionSum.LengthSquared <= 0.01f )
			return fallbackDirection;

		return directionSum.Normal;
	}

	private float ComputeFootprintAvoidSteer(
		Scene scene,
		GameObject root,
		Vector3 rearOrigin,
		Vector3 forward,
		Vector3 right,
		float leftDistance,
		float centerDistance,
		float rightDistance,
		float clearDistance )
	{
		var leftBlocked = leftDistance < clearDistance;
		var centerBlocked = centerDistance < clearDistance;
		var rightBlocked = rightDistance < clearDistance;

		if ( !leftBlocked && !centerBlocked && !rightBlocked )
		{
			ClearSoftFootprintTurn();
			return 0f;
		}

		if ( _softFootprintTurnActive )
		{
			if ( _softFootprintTurnClock >= SoftFootprintTurnPulseSeconds )
				ClearSoftFootprintTurn();
			else
				return _softFootprintSteer;
		}

		if ( TryFindSoftFootprintYaw( scene, root, rearOrigin, forward, right, clearDistance, out var softYaw ) )
		{
			StartSoftFootprintTurn( forward, right, softYaw );
			return _softFootprintSteer;
		}

		if ( leftBlocked && !rightBlocked )
			return -FootprintFallbackAvoidSteer;
		if ( rightBlocked && !leftBlocked )
			return FootprintFallbackAvoidSteer;

		if ( centerBlocked )
			return leftDistance > rightDistance ? FootprintFallbackAvoidSteer : -FootprintFallbackAvoidSteer;

		return 0f;
	}

	private void StartSoftFootprintTurn( Vector3 forward, Vector3 right, float yawDegrees )
	{
		_softFootprintTurnActive = true;
		_softFootprintSteer = yawDegrees >= 0f ? MaxSteerAngle : -MaxSteerAngle;
		_softFootprintTurnClock = 0;
	}

	private void ClearSoftFootprintTurn()
	{
		_softFootprintTurnActive = false;
		_softFootprintSteer = 0f;
	}

	private bool TryFindSoftFootprintYaw(
		Scene scene,
		GameObject root,
		Vector3 rearOrigin,
		Vector3 forward,
		Vector3 right,
		float clearDistance,
		out float yawDegrees )
	{
		yawDegrees = 0f;

		for ( var yaw = SoftFootprintFanStepDegrees; yaw <= SoftFootprintFanMaxYawDegrees + 0.01f; yaw += SoftFootprintFanStepDegrees )
		{
			if ( FootprintDirectionIsClear( scene, root, rearOrigin, forward, right, clearDistance, yaw ) )
			{
				yawDegrees = yaw;
				return true;
			}

			var negativeYaw = -yaw;
			if ( FootprintDirectionIsClear( scene, root, rearOrigin, forward, right, clearDistance, negativeYaw ) )
			{
				yawDegrees = negativeYaw;
				return true;
			}
		}

		return false;
	}

	private bool FootprintDirectionIsClear(
		Scene scene,
		GameObject root,
		Vector3 rearOrigin,
		Vector3 forward,
		Vector3 right,
		float clearDistance,
		float yawDegrees )
	{
		var direction = DirectionFromYawOffset( forward, right, yawDegrees );
		var left = TraceFootprintRay( scene, root, rearOrigin - right * BumperHalfWidth, direction, clearDistance, drawDebug: false );
		var center = TraceFootprintRay( scene, root, rearOrigin, direction, clearDistance, drawDebug: false );
		var rightHit = TraceFootprintRay( scene, root, rearOrigin + right * BumperHalfWidth, direction, clearDistance, drawDebug: false );

		return !left.Hit && !center.Hit && !rightHit.Hit;
	}

	private Vector3 LineOfSightLowRayStart( Vector3 vehiclePos ) =>
		vehiclePos
		+ ForwardFlat() * RayStartForward;

	private bool TryPickFarthestVisibleWaypointWorld( Vector3 vehiclePos, out Vector3 waypointWorld, out int waypointIndex )
	{
		waypointWorld = vehiclePos;
		waypointIndex = -1;
		var scene = Scene ?? Game.ActiveScene;
		var root = VehicleRoot;

		if ( _currentWaypointIndex < 0 || _currentWaypointIndex >= _waypoints.Count )
			return false;

		if ( scene?.IsValid != true || !root.IsValid() )
			return false;

		var window = Math.Max( 1, LineOfSightWaypointWindow );
		var maxI = Math.Min( _currentWaypointIndex + window - 1, _waypoints.Count - 1 );
		ClearNearestVisibleWaypointDebug();

		for ( var i = maxI; i >= _currentWaypointIndex; i-- )
		{
			var wp = _waypoints[i];
			if ( !wp.IsValid() || wp.WasPassed )
				continue;

			var p = wp.WorldPosition;
			if ( p.z - vehiclePos.z > MaxVisibleWaypointHeightAboveVehicle )
				continue;

			if ( !HasClearLineOfSightToPoint( scene, root, vehiclePos, p ) )
				continue;

			UpdateNearestVisibleWaypointDebug( wp.Index, vehiclePos, p );
			waypointWorld = p;
			waypointIndex = wp.Index;
			return true;
		}

		return false;
	}

	private void UpdateNearestVisibleWaypointDebug( int waypointIndex, Vector3 vehiclePos, Vector3 waypointWorld )
	{
		DebugNearestVisibleWaypointIndex = waypointIndex;
		DebugNearestVisibleWaypointPosition = waypointWorld;
		DrawDebugThickLineOfSight( LineOfSightLowRayStart( vehiclePos ), waypointWorld, Color.Blue );
	}

	private bool HasClearLineOfSightToPoint( Scene scene, GameObject root, Vector3 vehiclePos, Vector3 targetWorld )
	{
		var lowStart = LineOfSightLowRayStart( vehiclePos );
		if ( !LosSegmentFreeOfBlockingHits( scene, root, lowStart, targetWorld ) )
			return false;

		return LosCorridorSideSegmentsClear( scene, root, lowStart, targetWorld );
	}

	private bool LosCorridorSideSegmentsClear( Scene scene, GameObject root, Vector3 start, Vector3 targetWorld )
	{
		var delta = targetWorld - start;
		var len = delta.Length;
		if ( len < 6f )
			return true;

		var flat = delta.WithZ( 0 );
		Vector3 side;
		if ( flat.LengthSquared < 1f )
			side = RightFlat();
		else
			side = Vector3.Cross( flat.Normal, Vector3.Up ).Normal;

		var halfWidth = LineOfSightCorridorVehicleWidthInches * 0.5f;

		var leftStart = start + side * halfWidth;
		var leftEnd = targetWorld + side * halfWidth;
		if ( !LosSegmentFreeOfBlockingHits( scene, root, leftStart, leftEnd ) )
			return false;

		var rightStart = start - side * halfWidth;
		var rightEnd = targetWorld - side * halfWidth;
		return LosSegmentFreeOfBlockingHits( scene, root, rightStart, rightEnd );
	}

	private bool LosSegmentFreeOfBlockingHits(
		Scene scene,
		GameObject root,
		Vector3 start,
		Vector3 targetWorld,
		bool drawDebug = true )
	{
		if ( drawDebug && HasDebugDraw( DebugDrawPoints ) )
			drawDebug = false;

		var delta = targetWorld - start;
		var len = delta.Length;
		if ( len < 6f )
			return true;

		var dir = delta / len;
		var hits = scene.Trace.Ray( start, start + delta )
			.Size( RaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		foreach ( var hit in hits.OrderBy( h => h.Distance ) )
		{
			if ( TraceHitSkipsLineOfSightTest( hit ) )
				continue;

			if ( !LineOfSightHitBlocks( hit ) )
				continue;

			if ( hit.Distance < len - WaypointLosEndShrinkInches )
			{
				if ( drawDebug )
					DrawDebugRay( start, dir, len, hit, Color.Red );
				return false;
			}

			break;
		}

		if ( drawDebug )
			DrawDebugRay( start, dir, len, default, Color.Green );
		return true;
	}

	private static bool LineOfSightHitBlocks( SceneTraceResult hit )
	{
		if ( !hit.Hit || !hit.GameObject.IsValid() )
			return false;

		return true;
	}

	private static bool TraceHitSkipsLineOfSightTest( SceneTraceResult hit )
	{
		if ( !hit.GameObject.IsValid() )
			return true;

		return hit.GameObject.Components.Get<RaceBotWaypoint>( FindMode.EverythingInSelfAndAncestors ).IsValid()
			|| hit.GameObject.Components.Get<RaceBotWaypoint>( FindMode.EverythingInSelfAndDescendants ).IsValid();
	}

	private FanScanResult ScanForwardFan(
		Scene scene,
		GameObject root,
		Vector3 origin,
		Vector3 lowOrigin,
		Vector3 forward,
		Vector3 right,
		Vector3 routeDirection,
		float closestFront )
	{
		var bestAvoidScore = float.MinValue;
		var bestClearScore = float.MinValue;
		var bestAvoidSteer = 0f;
		var bestClearSteer = 0f;
		var closestForward = closestFront < ObstacleRayDistance ? closestFront : FanScanDistance;
		var sideOffset = right * BumperHalfWidth * FanScanSideOriginFactor;

		for ( var yaw = -FanScanYawDegrees; yaw <= FanScanYawDegrees + 0.01f; yaw += FanScanStepDegrees )
		{
			var direction = DirectionFromYawOffset( forward, right, yaw );
			var steer = MathX.Clamp( yaw / FanScanYawDegrees, -1f, 1f );
			var distance = TraceFanDirectionDistance( scene, root, origin, lowOrigin, sideOffset, direction );

			if ( MathF.Abs( yaw ) <= FanScanForwardDangerYaw )
				closestForward = MathF.Min( closestForward, distance );

			var distanceRatio = MathX.Clamp( distance / FanScanDistance, 0f, 1f );
			var routeAlignment = MathX.Clamp( (direction.Dot( routeDirection ) + 1f) * 0.5f, 0f, 1f );
			var forwardAlignment = MathX.Clamp( direction.Dot( forward ), 0f, 1f );
			var steerPenalty = MathF.Abs( steer ) * 0.12f;
			var clearScore = distanceRatio * 2f + routeAlignment * 0.9f + forwardAlignment * 0.55f - steerPenalty;
			var avoidScore = distanceRatio * 3f + routeAlignment * 0.3f + forwardAlignment * 0.2f - steerPenalty * 0.5f;

			if ( clearScore > bestClearScore )
			{
				bestClearScore = clearScore;
				bestClearSteer = steer;
			}

			if ( avoidScore > bestAvoidScore )
			{
				bestAvoidScore = avoidScore;
				bestAvoidSteer = steer;
			}
		}

		var forwardDanger = MathX.Clamp( 1f - closestForward / SpeedAvoidLookaheadDistance, 0f, 1f );
		return new FanScanResult( bestAvoidSteer, bestClearSteer, forwardDanger );
	}

	private float TraceFanDirectionDistance( Scene scene, GameObject root, Vector3 origin, Vector3 lowOrigin, Vector3 sideOffset, Vector3 direction )
	{
		var center = TraceObstacleRay( scene, root, origin, direction, FanScanDistance );
		var left = TraceObstacleRay( scene, root, origin - sideOffset, direction, FanScanDistance );
		var right = TraceObstacleRay( scene, root, origin + sideOffset, direction, FanScanDistance );
		var lowCenter = TraceObstacleRay( scene, root, lowOrigin, direction, FanScanDistance, LowObstacleRaySize );
		var lowLeft = TraceObstacleRay( scene, root, lowOrigin - sideOffset, direction, FanScanDistance, LowObstacleRaySize );
		var lowRight = TraceObstacleRay( scene, root, lowOrigin + sideOffset, direction, FanScanDistance, LowObstacleRaySize );

		return MathF.Min(
			MathF.Min(
				ObstacleRayBlockedDistance( scene, root, center, FanScanDistance, direction ),
				MathF.Min(
					ObstacleRayBlockedDistance( scene, root, left, FanScanDistance, direction ),
					ObstacleRayBlockedDistance( scene, root, right, FanScanDistance, direction ) ) ),
			MathF.Min(
				ObstacleRayBlockedDistance( scene, root, lowCenter, FanScanDistance, direction ),
				MathF.Min(
					ObstacleRayBlockedDistance( scene, root, lowLeft, FanScanDistance, direction ),
					ObstacleRayBlockedDistance( scene, root, lowRight, FanScanDistance, direction ) ) ) );
	}

	private static Vector3 DirectionFromYawOffset( Vector3 forward, Vector3 right, float yawDegrees )
	{
		var yaw = yawDegrees.DegreeToRadian();
		return (forward * MathF.Cos( yaw ) - right * MathF.Sin( yaw )).Normal;
	}

	private SceneTraceResult TraceObstacleRay( Scene scene, GameObject root, Vector3 start, Vector3 direction, float length )
	{
		return TraceObstacleRay( scene, root, start, direction, length, RaySize );
	}

	private SceneTraceResult TraceObstacleRay( Scene scene, GameObject root, Vector3 start, Vector3 direction, float length, float raySize )
	{
		var hits = scene.Trace.Ray( start, start + direction * length )
			.Size( raySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		var hit = hits.FirstOrDefault( h => ClassifyObstacleHit( scene, root, h, direction, out _ ) );
		if ( HasDebugDraw( DebugDrawRays ) )
			DrawDebugRay( start, direction, length, hit, hit.Hit ? Color.Red : Color.Green );
		return hit;
	}

	private SceneTraceResult TraceFootprintRay( Scene scene, GameObject root, Vector3 start, Vector3 direction, float length, bool drawDebug = true )
	{
		var hits = scene.Trace.Ray( start, start + direction * length )
			.Size( LowObstacleRaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		var hit = hits.FirstOrDefault( h => ClassifyObstacleHit( scene, root, h, direction, out _ ) );
		if ( drawDebug && HasDebugDraw( DebugDrawRays ) )
			DrawDebugRay( start, direction, length, hit, hit.Hit ? Color.Red : Color.Yellow );
		return hit;
	}

	private void DrawDebugRay( Vector3 start, Vector3 direction, float length, SceneTraceResult hit, Color clearColor )
	{
		var end = hit.Hit
			? hit.HitPosition
			: start + direction * length;
		var color = hit.Hit ? Color.Red : clearColor;

		DebugOverlay.Line( start, end, color );
		if ( hit.Hit )
			DebugOverlay.Sphere( new Sphere( hit.HitPosition, 7f ), Color.Red );
	}

	private void DrawDebugThickLineOfSight( Vector3 start, Vector3 targetWorld, Color color )
	{
		if ( !HasDebugDraw( DebugDrawPoints ) )
			return;

		var end = targetWorld;
		var right = RightFlat() * 4f;
		var up = Vector3.Up * 4f;
		DebugOverlay.Line( start, end, color );
		DebugOverlay.Line( start + right, end + right, color );
		DebugOverlay.Line( start - right, end - right, color );
		DebugOverlay.Line( start + up, end + up, color );
		DebugOverlay.Line( start - up, end - up, color );
		DebugOverlay.Sphere( new Sphere( end, 10f ), color );
	}

	private ArcDrivePlan PlanArcDrive( float desiredSteer, float baseSteer )
	{
		var lookahead = ComputeArcLookaheadDistance();
		var current = BuildArcDrivePlan( MathX.Clamp( desiredSteer, -1f, 1f ), desiredSteer, baseSteer, lookahead );
		if ( !current.Blocked )
			return current;

		var searchSide = PickArcSearchSide( desiredSteer, baseSteer );
		var best = current;
		var offsets = new[] { 0.22f, 0.45f, 0.7f, 1f, -0.3f, -0.58f, -0.88f, -1f };

		foreach ( var offset in offsets )
		{
			var steer = MathX.Clamp( desiredSteer + searchSide * offset, -1f, 1f );
			if ( MathF.Abs( steer - best.Steer ) < 0.01f )
				continue;

			var candidate = BuildArcDrivePlan( steer, desiredSteer, baseSteer, lookahead );
			if ( !candidate.Blocked )
				return candidate;

			if ( candidate.Score > best.Score )
				best = candidate;
		}

		return best;
	}

	private ArcDrivePlan BuildArcDrivePlan( float steer, float desiredSteer, float baseSteer, float lookahead )
	{
		var trace = TraceSteerArc( steer, reversing: false, lookahead, ArcPlannerSegments );
		var curvatureBrake = ComputeRacingCurvatureBrake( steer );
		var speedOk = curvatureBrake <= 0f;

		if ( !trace.Blocked )
		{
			var clearScore = 10000f
				- MathF.Abs( steer - desiredSteer ) * 120f
				- MathF.Abs( steer - baseSteer ) * 35f
				- MathF.Abs( steer ) * 8f;
			return new ArcDrivePlan( steer, curvatureBrake, false, lookahead, 0f, speedOk, clearScore );
		}

		var distanceRisk = 1f - MathX.Clamp( trace.HitDistance / lookahead, 0f, 1f );
		var speed = MathF.Max( _chassis.TotalSpeed, MathF.Abs( _chassis.ForwardSpeed ) );
		var timeToHit = speed > 25f ? trace.HitDistance / speed : 99f;
		var timeRisk = 1f - MathX.Clamp(
			(timeToHit - ArcPlannerPanicTimeSeconds) / (ArcPlannerBrakeTimeSeconds - ArcPlannerPanicTimeSeconds),
			0f,
			1f );
		var brake = MathX.Clamp( timeRisk * trace.Impact * 0.42f + distanceRisk * 0.12f, 0f, ArcPlannerNearBrakeMax );
		var hardBrakeDistance = MathF.Max( ArcPlannerHardBrakeDistance, _chassis.TotalSpeed * ArcPlannerReactionSeconds );
		var avoidDistance = ComputeArcAvoidDistance();
		var shouldAvoidNow = trace.HitDistance <= avoidDistance;

		if ( trace.Impact >= ArcPlannerHardImpact
			&& trace.HitDistance <= hardBrakeDistance
			&& timeToHit <= ArcPlannerPanicTimeSeconds )
			brake = 1f;
		else if ( trace.Impact <= ArcPlannerGrazingImpact && trace.HitDistance > CloseObstacleInches )
			brake = MathF.Min( brake, 0.15f );

		brake = MathF.Max( brake, curvatureBrake );

		if ( !shouldAvoidNow )
		{
			brake = MathF.Min( brake, ArcPlannerFarBrakeMax );
			var farScore = 9000f
				+ trace.HitDistance * 0.1f
				- MathF.Abs( steer - desiredSteer ) * 120f
				- MathF.Abs( steer - baseSteer ) * 35f;
			return new ArcDrivePlan( steer, brake, false, trace.HitDistance, trace.Impact, speedOk, farScore );
		}

		var score = trace.HitDistance
			- trace.Impact * 320f
			- MathF.Abs( steer - desiredSteer ) * 90f
			- MathF.Abs( steer - baseSteer ) * 25f
			- brake * 80f;

		return new ArcDrivePlan( steer, brake, true, trace.HitDistance, trace.Impact, speedOk, score );
	}

	private float PickArcSearchSide( float desiredSteer, float baseSteer )
	{
		if ( MathF.Abs( desiredSteer ) > 0.05f )
			return MathF.Sign( desiredSteer );
		if ( MathF.Abs( baseSteer ) > 0.05f )
			return MathF.Sign( baseSteer );
		if ( _avoidBias != 0f )
			return MathF.Sign( _avoidBias );
		return 1f;
	}

	private float ComputeArcLookaheadDistance()
	{
		if ( !_chassis.IsValid() )
			return ArcCheckDistance;

		var speed = MathF.Max( _chassis.TotalSpeed, MathF.Abs( _chassis.ForwardSpeed ) );
		var brakingDistance = speed * speed / (2f * ArcPlannerBrakeAcceleration);
		var lookahead = ArcCheckDistance + speed * ArcPlannerReactionSeconds + brakingDistance * 0.35f;
		return MathX.Clamp( lookahead, ArcCheckDistance, ArcPlannerMaxDistance );
	}

	private float ComputeArcAvoidDistance()
	{
		if ( !_chassis.IsValid() )
			return AvoidObstacleInches;

		var speed = MathF.Max( _chassis.TotalSpeed, MathF.Abs( _chassis.ForwardSpeed ) );
		var brakingDistance = speed * speed / (2f * ArcPlannerBrakeAcceleration);
		var actionDistance = AvoidObstacleInches + speed * 0.35f + brakingDistance * 0.2f;
		return MathX.Clamp( actionDistance, AvoidObstacleInches, ArcPlannerAvoidMaxDistance );
	}

	private float ComputeRacingCurvatureBrake( float steer )
	{
		if ( !_chassis.IsValid() )
			return 0f;

		var maxWheelDeg = _chassis.MaxSteerAngle;
		var steerAngleDeg = steer * maxWheelDeg;
		if ( MathF.Abs( steerAngleDeg ) < 2f )
			return 0f;

		var steerAngleRad = steerAngleDeg * MathF.PI / 180f;
		var turnRadius = Wheelbase / MathF.Tan( MathF.Abs( steerAngleRad ) );
		var maxSpeed = MathF.Sqrt( turnRadius * 0.7f * 386.22f );
		var speedRatio = _chassis.TotalSpeed / MathF.Max( maxSpeed, 1f );

		if ( speedRatio <= 1.08f )
			return 0f;
		if ( speedRatio <= 1.25f )
			return MathX.Lerp( 0f, 0.12f, (speedRatio - 1.08f) / 0.17f );

		return MathX.Clamp( 0.12f + (speedRatio - 1.25f) * 0.35f, 0.12f, 0.28f );
	}

	private ArcTraceResult TraceSteerArc( float steerInput, bool reversing, float lookahead, int segments )
	{
		var scene = Scene;
		if ( scene?.IsValid != true )
			return new ArcTraceResult( false, lookahead, 0f );

		var root = VehicleRoot;
		var centerPoints = new Vector3[segments + 1];
		var leftPoints = new Vector3[segments + 1];
		var rightPoints = new Vector3[segments + 1];
		BuildTurnArcPoints( steerInput, reversing, lookahead, segments, centerPoints, leftPoints, rightPoints );

		var traveled = 0f;
		for ( var i = 0; i < segments; i++ )
		{
			var from = centerPoints[i];
			var to = centerPoints[i + 1];
			var seg = (to - from).WithZ( 0f );
			var segLength = seg.Length;
			if ( segLength <= 0.01f )
				continue;

			var dir = seg / segLength;
			if ( TryTraceArcSegmentSet( scene, root, centerPoints[i], centerPoints[i + 1], leftPoints[i], leftPoints[i + 1], rightPoints[i], rightPoints[i + 1], dir, out var hit ) )
			{
				var impact = ComputeArcImpact( dir, hit.Normal );
				return new ArcTraceResult( true, traveled + hit.Distance, impact );
			}

			traveled += segLength;
		}

		return new ArcTraceResult( false, lookahead, 0f );
	}

	private bool TryTraceArcSegmentSet(
		Scene scene,
		GameObject root,
		Vector3 centerFrom,
		Vector3 centerTo,
		Vector3 leftFrom,
		Vector3 leftTo,
		Vector3 rightFrom,
		Vector3 rightTo,
		Vector3 direction,
		out SceneTraceResult bestHit )
	{
		bestHit = default;
		var closestHit = default( SceneTraceResult );
		var hasHit = false;

		void pick( Vector3 from, Vector3 to, float zOffset, float size )
		{
			if ( !TryTraceArcSegment( scene, root, from + Vector3.Up * zOffset, to + Vector3.Up * zOffset, direction, size, out var hit ) )
				return;

			if ( !hasHit || hit.Distance < closestHit.Distance )
			{
				closestHit = hit;
				hasHit = true;
			}
		}

		var lowOffset = HeightFromFloorToVehicleOffset( LowObstacleScanHeightFromFloor );
		pick( centerFrom, centerTo, RayHeight, ArcPlannerTraceSize );
		pick( leftFrom, leftTo, RayHeight, ArcPlannerTraceSize );
		pick( rightFrom, rightTo, RayHeight, ArcPlannerTraceSize );
		pick( centerFrom, centerTo, lowOffset, LowObstacleRaySize );
		pick( leftFrom, leftTo, lowOffset, LowObstacleRaySize );
		pick( rightFrom, rightTo, lowOffset, LowObstacleRaySize );

		bestHit = closestHit;
		return hasHit;
	}

	private bool TryTraceArcSegment(
		Scene scene,
		GameObject root,
		Vector3 start,
		Vector3 end,
		Vector3 direction,
		float size,
		out SceneTraceResult hit )
	{
		var hits = scene.Trace.Ray( start, end )
			.Size( size )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.RunAll();

		hit = hits.FirstOrDefault( h =>
			!TraceHitIsOwnVehicle( h, root )
			&& ClassifyObstacleHit( scene, root, h, direction, out _ ) );
		return hit.Hit;
	}

	private bool TraceHitIsOwnVehicle( SceneTraceResult hit, GameObject root )
	{
		if ( !hit.Hit || !hit.GameObject.IsValid() )
			return false;

		if ( root.IsValid() && hit.GameObject.Root == root )
			return true;

		var hitChassis = hit.GameObject.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndAncestors );
		return _chassis.IsValid() && hitChassis.IsValid() && hitChassis == _chassis;
	}

	private static float ComputeArcImpact( Vector3 direction, Vector3 normal )
	{
		var normalFlat = normal.WithZ( 0f );
		if ( normalFlat.LengthSquared <= 0.001f )
			return 1f;

		return MathX.Clamp( -direction.Dot( normalFlat.Normal ), 0f, 1f );
	}

	private bool IsRaceBotTravelReverse()
	{
		if ( !_chassis.IsValid() )
			return false;
		var tr = _chassis.Transmission;
		if ( tr is { IsValid: true, Gear: < 0 } )
			return true;
		return !(tr is { IsValid: true }) && _chassis.ForwardSpeed < -20f;
	}

	private Vector3 ArcDebugAnchorWorld( bool reversing )
	{
		var pos = VehiclePosition;
		var fwd = ForwardFlat();
		var rearOffset = RayStartForward + RearOriginExtraForward;
		// Rear: body -forward — path preview must start behind the vehicle when reversing.
		return reversing ? pos - fwd * rearOffset : pos + fwd * RayStartForward;
	}

	private void BuildTurnArcPoints(
		float steerInput,
		bool reversing,
		float arcDistance,
		int segments,
		Vector3[] centerPoints,
		Vector3[] leftPoints,
		Vector3[] rightPoints )
	{
		var forward = ForwardFlat();
		var anchor = ArcDebugAnchorWorld( reversing );
		var maxWheelDeg = _chassis.IsValid() ? _chassis.MaxSteerAngle : 40f;
		var travelTangent = reversing ? -forward : forward;
		var arcSteer = reversing ? -steerInput : steerInput;
		var steerAngleDeg = arcSteer * maxWheelDeg;

		// Up × tangent = geometric left (+SteeringAngle = nose left in Velox).
		var planeLeftDir = Vector3.Cross( Vector3.Up, travelTangent ).Normal;

		if ( MathF.Abs( steerAngleDeg ) < 2f )
		{
			for ( var i = 0; i <= segments; i++ )
			{
				var dist = arcDistance * i / segments;
				var point = anchor + travelTangent * dist;
				centerPoints[i] = point;
				leftPoints[i] = point + planeLeftDir * ArcWidth;
				rightPoints[i] = point - planeLeftDir * ArcWidth;
			}
			return;
		}

		var steerAngleRad = steerAngleDeg * MathF.PI / 180f;
		var tanDelta = MathF.Tan( MathF.Abs( steerAngleRad ) );
		if ( tanDelta < 0.004f )
			tanDelta = 0.004f;

		var turnRadius = Wheelbase / tanDelta;
		var iccAlongLeft = MathF.Abs( arcSteer ) < 0.002f ? 1f : MathF.Sign( steerAngleDeg );
		var turnCenter = anchor + planeLeftDir * iccAlongLeft * turnRadius;
		var radialFlat = (anchor - turnCenter).WithZ( 0 );
		if ( radialFlat.LengthSquared < 25f )
			radialFlat = (-planeLeftDir * iccAlongLeft * turnRadius).WithZ( 0 );

		var radialN = radialFlat.Normal;
		var tangentForPositiveSweep = Vector3.Cross( radialN, Vector3.Up ).Normal;
		var sweepSign = Vector3.Dot( tangentForPositiveSweep, travelTangent ) >= 0f ? 1f : -1f;
		var arcSweep = sweepSign * arcDistance / turnRadius;
		var toCenter = anchor - turnCenter;

		void fillArcPoints( float sweep )
		{
			for ( var i = 0; i <= segments; i++ )
			{
				var angle = sweep * i / segments;
				var rot = Rotation.FromAxis( Vector3.Up, angle * 180f / MathF.PI );
				var basePoint = turnCenter + rot * toCenter;
				var planar = (basePoint - turnCenter).WithZ( 0 );
				var radialOut = planar.LengthSquared > 9f ? planar.Normal : radialN;
				leftPoints[i] = basePoint + radialOut * ArcWidth;
				rightPoints[i] = basePoint - radialOut * ArcWidth;
				centerPoints[i] = basePoint;
			}
		}

		fillArcPoints( arcSweep );
		var firstStep = (centerPoints[1] - anchor).WithZ( 0 );
		if ( firstStep.LengthSquared > 4f && Vector3.Dot( firstStep.Normal, travelTangent ) < 0f )
			fillArcPoints( -arcSweep );
	}

	private void DrawDebugTurnArc( float steerInput, bool speedOkForCurvatureRough, Vector3 routeFocusWorld, bool forceReversingVisualization )
	{
		if ( !HasDebugDraw( DebugDrawArcs ) )
			return;

		_ = routeFocusWorld;

		// Cyan/Yellow — эвристика скорости из DriveToWaypoint; изгиб по знаку руля (Velox: + = влево).
		var arcColor = speedOkForCurvatureRough ? Color.Cyan : Color.Yellow;
		var reversing = forceReversingVisualization || IsRaceBotTravelReverse();
		var centerPoints = new Vector3[ArcSegments + 1];
		var leftPoints = new Vector3[ArcSegments + 1];
		var rightPoints = new Vector3[ArcSegments + 1];
		BuildTurnArcPoints( steerInput, reversing, ComputeArcLookaheadDistance(), ArcSegments, centerPoints, leftPoints, rightPoints );

		for ( var i = 0; i < ArcSegments; i++ )
		{
			DebugOverlay.Line( centerPoints[i], centerPoints[i + 1], arcColor );
			DebugOverlay.Line( leftPoints[i], leftPoints[i + 1], arcColor );
			DebugOverlay.Line( rightPoints[i], rightPoints[i + 1], arcColor );
		}
	}

	private bool CanMakeTurnAtCurrentSpeed( float steer )
	{
		if ( !_chassis.IsValid() )
			return true;

		var maxWheelDeg = _chassis.MaxSteerAngle;
		var steerAngleDeg = steer * maxWheelDeg;
		if ( MathF.Abs( steerAngleDeg ) < 2f )
			return true;

		var steerAngleRad = steerAngleDeg * MathF.PI / 180f;
		var turnRadius = Wheelbase / MathF.Tan( MathF.Abs( steerAngleRad ) );

		// Максимальная скорость для этого радиуса (0.7g lateral)
		var maxSpeed = MathF.Sqrt( turnRadius * 0.7f * 386.22f );
		var currentSpeed = _chassis.TotalSpeed;

		return currentSpeed < maxSpeed * 0.9f;
	}

	private float ObstacleRayBlockedDistance( Scene scene, GameObject root, SceneTraceResult hit, float fallbackLength, Vector3 rayDirectionWorld )
	{
		return ClassifyObstacleHit( scene, root, hit, rayDirectionWorld, out _ )
			? hit.Distance
			: fallbackLength;
	}

	private bool TrySampleGroundHeightBelow(
		Scene scene,
		GameObject root,
		Vector3 xyPosition,
		float startZAbove,
		out float groundZWorld )
	{
		groundZWorld = 0f;
		if ( scene?.IsValid != true )
			return false;

		var baseXY = xyPosition.WithZ( 0f );
		var start = baseXY.WithZ( startZAbove );
		var end = start + Vector3.Down * HillGroundProbeDownDistance;
		var hit = scene.Trace.Ray( start, end )
			.Size( LowObstacleRaySize )
			.UseHitPosition( true )
			.WithoutTags( "trigger" )
			.IgnoreGameObjectHierarchy( root )
			.Run();

		if ( !hit.Hit )
			return false;

		groundZWorld = hit.HitPosition.z;
		return true;
	}

	private bool IsLikelyDriveableSlopeAlongRay(
		Scene scene,
		GameObject root,
		Vector3 rayDirFlatNorm,
		SceneTraceResult hit )
	{
		if ( !hit.Hit )
			return false;

		var forwardness = rayDirFlatNorm.Dot( ForwardFlat() );
		if ( forwardness < HillGradeMinRayForwardDot )
			return false;

		var pos = VehiclePosition;
		var zProbe = pos.z + HillGroundProbeStartOffsetInches;
		var offsetFlat = (rayDirFlatNorm * HillGradeProbeFarInches).WithZ( 0 );
		var posAheadFlat = pos + offsetFlat;

		if ( !TrySampleGroundHeightBelow( scene, root, pos, zProbe, out var gVehicle ) )
			return false;
		if ( !TrySampleGroundHeightBelow( scene, root, posAheadFlat, zProbe, out var gAhead ) )
			return false;

		var denom = HillGradeProbeFarInches;

		var rise = gAhead - gVehicle;
		var risePerInch = rise / denom;
		if ( risePerInch > HillGradeMaxUpRisePerInch || risePerInch < HillGradeMinRisePerInch )
			return false;

		if (
			MathF.Abs( rise ) < FlatTerrainMaxRiseInchesForVerticalFace
			&& hit.Normal.z < MinSurfaceNormalZForDriveableSlopeOverride )
			return false;

		var t = MathX.Clamp( hit.Distance / HillGradeProbeFarInches, 0f, 1f );
		var expectedZ = MathX.Lerp( gVehicle, gAhead, t );
		return MathF.Abs( hit.HitPosition.z - expectedZ ) <= HillSlopeHitHeightCoherenceInches;
	}

	private bool ClassifyObstacleHit(
		Scene scene,
		GameObject root,
		SceneTraceResult hit,
		Vector3 rayDirectionWorld,
		out bool hardObstacle )
	{
		hardObstacle = false;
		if ( !hit.Hit )
			return false;

		var rayFlat = rayDirectionWorld.WithZ( 0f );
		var rayDirFlatNorm =
			rayFlat.LengthSquared > 0.001f ? rayFlat.Normal : Vector3.Zero;

		if ( ObstacleHitIsVehicle( hit ) )
		{
			hardObstacle = true;
			return true;
		}

		var hitHeightFromFloor = hit.HitPosition.z - (VehiclePosition.z - VehicleBaseHeightFromFloor);
		// Low strike height is only ignored for shallow bumps/curb tops — not vertical faces (low walls read as "tiny climb").
		if ( hitHeightFromFloor <= MaxClimbableObstacleHeight && hit.Normal.z > ObstacleMaxNormalZ )
			return false;

		if ( hit.Normal.z >= DrivableSurfaceMinNormalZ )
			return false;

		if ( hit.HitPosition.z - VehiclePosition.z > MaxObstacleHitHeight )
			return false;

		if ( hit.Normal.z < -ObstacleMaxNormalZ )
			return false;

		var wallLike = hit.Normal.z <= ObstacleMaxNormalZ;

		if ( wallLike )
		{
			hardObstacle = true;
			if (
				scene?.IsValid == true
				&& rayDirFlatNorm.LengthSquared > 0.001f
				&& IsLikelyDriveableSlopeAlongRay( scene, root, rayDirFlatNorm, hit )
			)
			{
				hardObstacle = false;
				return false;
			}

			return true;
		}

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
