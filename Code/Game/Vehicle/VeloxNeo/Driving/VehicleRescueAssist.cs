using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace VeloxNeo.Driving;

[Group( "VeloxNeo" )]
[Title( "Vehicle Rescue Assist" )]
public sealed class VehicleRescueAssist : Component
{
	private const float WaterUnsafeHintDelaySeconds = 3f;
	private const float StackUnsafeHintDelaySeconds = 0.5f;
	private const float StackSpinThresholdKmh = 10f;
	private const float WaterCeilingRayLengthMeters = 6f;

	[Property, Group( "Water" )]
	public float WaterLevelZ { get; set; } = -393.2f;

	[Property, Group( "Water" )]
	public float WaterMarginExtra { get; set; } = 15f;

	[Property, Group( "Hint" )]
	public float UnsafeHintDelaySeconds { get; set; } = 3f;

	private VeloxNeoVehicle _vehicle;
	private VeloxNeoChassis _chassis;
	private Transform _lastWaterSafeTransform;
	private bool _hasLastWaterSafeTransform;
	private float _waterUnsafeSeconds;
	private float _stackUnsafeSeconds;
	private bool _waterRescueLatched;
	private bool _stackRescueLatched;
	private GameObject _hintGo;
	private VehicleRescueHint _hint;
	private RescueReason _currentReason;

	public static bool IsRescueHintVisible { get; private set; }

	public enum RescueReason
	{
		None = 0,
		Water = 1,
		Stack = 2
	}

	public static bool IsEventRescueActive()
	{
		return DragSession.IsActive
			|| TimeTrial1Session.IsActive
			|| TimeTrial2Session.IsActive
			|| TimeTrial3Session.IsActive;
	}

	public static bool IsEventRescueCountdownActive()
	{
		return RaceStartCountdown.IsActive
			&& RaceStartCountdown.Mode is RaceStartCountdown.CountdownMode.Drag
				or RaceStartCountdown.CountdownMode.TimeTrial1
				or RaceStartCountdown.CountdownMode.TimeTrial2
				or RaceStartCountdown.CountdownMode.TimeTrial3;
	}

	private static bool UseHornStyleRescueBinding()
	{
		return IsEventRescueActive() || TruckJobSession.IsActive;
	}

	public static string GetRescueButtonLabel()
	{
		if ( UseHornStyleRescueBinding() )
		{
			var key = Input.GetButtonOrigin( "VehicleHorn" );
			return string.IsNullOrWhiteSpace( key ) ? "F" : key;
		}

		var fallback = Input.GetButtonOrigin( "TuneshopTune" );
		return string.IsNullOrWhiteSpace( fallback ) ? "T" : fallback;
	}

	protected override void OnStart()
	{
		_vehicle = Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );
		_chassis = Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );

		if ( _chassis.IsValid() && ( _chassis.Wheels is null || _chassis.Wheels.Count == 0 ) )
			_chassis.SetupWheels();
	}

	protected override void OnUpdate()
	{
		if ( !IsLocalDriver() )
		{
			DestroyHint();
			return;
		}

		if ( !TryEvaluateState( out var waterUnsafe, out _, out var stackUnsafe, out var speedKmh ) )
		{
			DestroyHint();
			return;
		}

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		var countdownBlocksRescue = IsEventRescueCountdownActive();

		if ( _waterRescueLatched && !waterUnsafe )
		{
			_waterRescueLatched = false;
			_waterUnsafeSeconds = 0f;
		}

		if ( _stackRescueLatched && speedKmh > 1f )
		{
			_stackRescueLatched = false;
			_stackUnsafeSeconds = 0f;
		}

		if ( waterUnsafe )
			_waterUnsafeSeconds += Time.Delta;
		else
			_waterUnsafeSeconds = _waterRescueLatched ? _waterUnsafeSeconds : 0f;

		if ( !_waterRescueLatched && _waterUnsafeSeconds >= WaterUnsafeHintDelaySeconds )
			_waterRescueLatched = true;

		if ( stackUnsafe )
			_stackUnsafeSeconds += Time.Delta;
		else
			_stackUnsafeSeconds = _stackRescueLatched ? _stackUnsafeSeconds : 0f;

		if ( !_stackRescueLatched && _stackUnsafeSeconds >= StackUnsafeHintDelaySeconds )
			_stackRescueLatched = true;

		_currentReason = _waterRescueLatched ? RescueReason.Water : _stackRescueLatched ? RescueReason.Stack : RescueReason.None;

		bool showHint = !hideHud && !countdownBlocksRescue && _currentReason switch
		{
			RescueReason.Water => true,
			RescueReason.Stack => true,
			_ => false
		};

		IsRescueHintVisible = showHint;

		if ( showHint )
		{
			EnsureHint();
		}
		else
		{
			DestroyHint();
		}

		if ( showHint && IsRescueButtonPressed() )
		{
			if ( Networking.IsHost )
				TryRescue( _currentReason );
			else
				RequestRescue( _currentReason );
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost && !IsLocalDriver() )
			return;

		if ( !TryEvaluateState( out _, out var belowWaterPlaneByDepth, out _, out _ ) )
			return;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return;

		if ( !belowWaterPlaneByDepth )
		{
			if ( AreAllFourWheelsOnGround() )
			{
				_lastWaterSafeTransform = root.WorldTransform;
				_hasLastWaterSafeTransform = true;
			}
		}
	}

	[Rpc.Host]
	public void RequestRescue( RescueReason reason )
	{
		if ( Rpc.Caller != GetDriverConnection() )
			return;

		ApplyRescueOnOwner( reason );
	}

	[Rpc.Owner]
	private void ApplyRescueOnOwner( RescueReason reason )
	{
		TryRescue( reason );
	}

	private void TryRescue( RescueReason reason )
	{
		var root = GameObject.Root;
		if ( !root.IsValid() )
			return;

		Transform rescueTransform;
		switch ( reason )
		{
			case RescueReason.Water:
				if ( !_hasLastWaterSafeTransform )
					return;
				rescueTransform = _lastWaterSafeTransform;
				break;
			case RescueReason.Stack:
				if ( !TryFindNearbyStackRescueTransform( out rescueTransform ) )
					return;
				break;
			default:
				return;
		}

		root.WorldTransform = MakeUpright( rescueTransform );

		if ( _chassis.IsValid() )
		{
			if ( _chassis.Body.IsValid() )
			{
				_chassis.Body.Velocity = Vector3.Zero;
				_chassis.Body.AngularVelocity = Vector3.Zero;
			}

			_chassis.LocalVelocity = Vector3.Zero;
			_chassis.Velocity = Vector3.Zero;
			_chassis.ForwardSpeed = 0f;
			_chassis.TotalSpeed = 0f;
		}

		_waterUnsafeSeconds = 0f;
		_stackUnsafeSeconds = 0f;
		_waterRescueLatched = false;
		_stackRescueLatched = false;
		DestroyHint();
	}

	private bool IsLocalDriver()
	{
		var driver = _vehicle?.Driver;
		if ( !driver.IsValid() )
			return false;

		return driver.Network?.Owner == Connection.Local;
	}

	private Connection GetDriverConnection()
	{
		var driver = _vehicle?.Driver;
		if ( !driver.IsValid() )
			return null;

		return driver.Network?.Owner;
	}

	private void EnsureHint()
	{
		if ( _hint.IsValid() )
			return;

		var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x is { IsValid: true } );
		if ( !screenPanel.IsValid() )
			return;

		_hintGo = new GameObject( true, "vehicle_rescue_hint" );
		_hintGo.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_hintGo.Parent = screenPanel.GameObject;
		_hint = _hintGo.Components.Create<VehicleRescueHint>();
	}

	private void DestroyHint()
	{
		if ( _hintGo.IsValid() )
			_hintGo.Destroy();

		_hintGo = null;
		_hint = null;
	}

	private bool TryEvaluateState( out bool waterUnsafe, out bool belowWaterPlaneByDepth, out bool stackUnsafe, out float speedKmh )
	{
		waterUnsafe = false;
		belowWaterPlaneByDepth = false;
		stackUnsafe = false;
		speedKmh = 0f;

		if ( !_chassis.IsValid() || _chassis.Wheels is null || _chassis.Wheels.Count == 0 )
			return false;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return false;

		float maxWheelRadiusMeters = 0f;
		float maxWheelSpinKmh = 0f;

		foreach ( var wheel in _chassis.Wheels )
		{
			if ( !wheel.IsValid() )
				continue;

			maxWheelRadiusMeters = MathF.Max( maxWheelRadiusMeters, wheel.Radius );
			maxWheelSpinKmh = MathF.Max( maxWheelSpinKmh, MathF.Abs( wheel.AngularVelocity ) * wheel.Radius * 3.6f );
		}

		speedKmh = _chassis.TotalSpeed.InchToMeter() * 3.6f;
		float waterMargin = maxWheelRadiusMeters.MeterToInch() + WaterMarginExtra;
		var worldBounds = root.GetBounds();
		float lowestZ = worldBounds.Mins.z;
		var depthOkForWater = lowestZ <= WaterLevelZ + waterMargin;
		belowWaterPlaneByDepth = depthOkForWater;
		var blockedAbove = false;
		if ( depthOkForWater )
		{
			var rayReach = WaterCeilingRayLengthMeters.MeterToInch();
			var from = worldBounds.Center;
			var ceilingTrace = Scene.Trace.Ray( from, from + Vector3.Up * rayReach )
				.IgnoreGameObjectHierarchy( root )
				.Run();
			blockedAbove = ceilingTrace.Hit;
		}

		waterUnsafe = depthOkForWater && !blockedAbove;
		stackUnsafe = speedKmh <= 0.5f && maxWheelSpinKmh >= StackSpinThresholdKmh;

		return true;
	}

	private bool TryFindNearbyStackRescueTransform( out Transform rescueTransform )
	{
		rescueTransform = default;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return false;

		var currentTransform = root.WorldTransform;
		var bounds = root.GetBounds();
		var basePos = currentTransform.Position;
		var horizontalRadius = MathF.Max( bounds.Extents.x, bounds.Extents.y );
		var searchRadii = new[]
		{
			horizontalRadius * 0.75f,
			horizontalRadius * 1.25f,
			horizontalRadius * 1.75f,
			horizontalRadius * 2.25f,
			horizontalRadius * 3.0f
		};
		var directions = new[]
		{
			Vector3.Forward,
			( Vector3.Forward + Vector3.Right ).Normal,
			Vector3.Right,
			( Vector3.Backward + Vector3.Right ).Normal,
			Vector3.Backward,
			( Vector3.Backward + Vector3.Left ).Normal,
			Vector3.Left,
			( Vector3.Forward + Vector3.Left ).Normal
		};
		var candidateRotation = Rotation.FromYaw( currentTransform.Rotation.Angles().yaw );
		Transform bestTransform = default;
		float bestHorizontalDistanceSq = float.MaxValue;

		foreach ( var radius in searchRadii )
		{
			foreach ( var dir in directions )
			{
				var offset = dir.WithZ( 0f ).Normal * radius;
				var candidatePos = new Vector3( basePos.x + offset.x, basePos.y + offset.y, basePos.z );
				var candidateTransform = new Transform( candidatePos, candidateRotation, currentTransform.Scale );
				float horizontalDistanceSq = offset.LengthSquared;

				if ( horizontalDistanceSq >= bestHorizontalDistanceSq )
					continue;

				if ( IsTransformFree( root, bounds, candidateTransform ) )
				{
					bestHorizontalDistanceSq = horizontalDistanceSq;
					bestTransform = candidateTransform;
				}
			}
		}

		if ( bestHorizontalDistanceSq < float.MaxValue )
		{
			rescueTransform = bestTransform;
			return true;
		}

		return false;
	}

	private static Transform MakeUpright( Transform transform )
	{
		return new Transform( transform.Position, Rotation.FromYaw( transform.Rotation.Angles().yaw ), transform.Scale );
	}

	private static bool IsRescueButtonPressed()
	{
		return UseHornStyleRescueBinding()
			? Sandbox.Input.Pressed( "VehicleHorn" )
			: Sandbox.Input.Pressed( "TuneshopTune" );
	}

	private bool AreAllFourWheelsOnGround()
	{
		if ( !_chassis.IsValid() || _chassis.Wheels is null || _chassis.Wheels.Count < 4 )
			return false;

		foreach ( var wheel in _chassis.Wheels )
		{
			if ( !wheel.IsValid() || !wheel.IsOnGround )
				return false;
		}

		return true;
	}

	private bool IsTransformFree( GameObject root, BBox bounds, Transform candidateTransform )
	{
		var trace = Scene.Trace
			.Box( bounds, candidateTransform.Position, candidateTransform.Position )
			.Rotated( candidateTransform.Rotation )
			.IgnoreGameObjectHierarchy( root )
			.Run();

		return !trace.Hit && !trace.StartedSolid;
	}
}
