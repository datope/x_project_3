using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace VeloxNeo.Driving;

[Group( "VeloxNeo" )]
[Title( "Vehicle Rescue Assist" )]
public sealed class VehicleRescueAssist : Component
{
	[Property, Group( "Water" )]
	public float WaterLevelZ { get; set; } = -393.2f;

	[Property, Group( "Water" )]
	public float WaterMarginExtra { get; set; } = 15f;

	[Property, Group( "Hint" )]
	public float UnsafeHintDelaySeconds { get; set; } = 3f;

	[Property, Group( "Safe" )]
	public float SafeSampleSeconds { get; set; } = 0.35f;

	[Property, Group( "Suspension" )]
	public float SafeCompressionRatio { get; set; } = 0.8f;

	[Property, Group( "Suspension" )]
	public float StuckCompressionRatio { get; set; } = 0.9f;

	[Property, Group( "Stuck" )]
	public float StuckSpeedKmh { get; set; } = 3f;

	private VeloxNeoVehicle _vehicle;
	private VeloxNeoChassis _chassis;
	private Transform _lastSafeTransform;
	private bool _hasLastSafeTransform;
	private float _safeSeconds;
	private float _unsafeSeconds;
	private GameObject _hintGo;
	private VehicleRescueHint _hint;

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

		if ( !TryEvaluateState( out _, out _, out _, out _, out _, out var unsafeNow ) )
		{
			DestroyHint();
			return;
		}

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		bool showHint = unsafeNow && !hideHud;

		if ( showHint )
		{
			_unsafeSeconds += Time.Delta;
			if ( _unsafeSeconds >= UnsafeHintDelaySeconds )
				EnsureHint();
			else
				DestroyHint();
		}
		else
		{
			_unsafeSeconds = 0f;
			DestroyHint();
		}

		if ( showHint && Input.Pressed( "TuneshopTune" ) )
		{
			if ( Networking.IsHost )
				TryRescue();
			else
				RequestRescue();
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost )
			return;

		if ( !TryEvaluateState( out var validWheelCount, out var allWheelsGrounded, out var averageCompressionRatio, out _, out _, out var unsafeNow ) )
			return;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return;

		bool safeNow = validWheelCount >= 4
			&& allWheelsGrounded
			&& !unsafeNow
			&& averageCompressionRatio <= SafeCompressionRatio;

		if ( safeNow )
		{
			_safeSeconds += Time.Delta;
			if ( _safeSeconds >= SafeSampleSeconds )
			{
				_lastSafeTransform = root.WorldTransform;
				_hasLastSafeTransform = true;
			}
		}
		else
		{
			_safeSeconds = 0f;
		}
	}

	[Rpc.Host]
	public void RequestRescue()
	{
		if ( Rpc.Caller != GetLocalDriverConnection() )
			return;

		TryRescue();
	}

	private void TryRescue()
	{
		if ( !TryEvaluateState( out _, out _, out _, out _, out _, out var unsafeNow ) )
			return;

		if ( !_hasLastSafeTransform || !unsafeNow )
			return;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return;

		root.WorldTransform = _lastSafeTransform;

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

		_safeSeconds = 0f;
		_unsafeSeconds = 0f;
		DestroyHint();
	}

	private bool IsLocalDriver()
	{
		var driver = _vehicle?.Driver;
		if ( !driver.IsValid() )
			return false;

		return driver.Network?.Owner == Connection.Local;
	}

	private Connection GetLocalDriverConnection()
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

	private bool TryEvaluateState(
		out int validWheelCount,
		out bool allWheelsGrounded,
		out float averageCompressionRatio,
		out float maxCompressionRatio,
		out float maxWheelRadiusMeters,
		out bool unsafeNow )
	{
		validWheelCount = 0;
		allWheelsGrounded = true;
		averageCompressionRatio = 0f;
		maxCompressionRatio = 0f;
		maxWheelRadiusMeters = 0f;
		unsafeNow = false;

		if ( !_chassis.IsValid() || _chassis.Wheels is null || _chassis.Wheels.Count == 0 )
			return false;

		float compressionSum = 0f;

		foreach ( var wheel in _chassis.Wheels )
		{
			if ( !wheel.IsValid() )
				continue;

			validWheelCount++;
			allWheelsGrounded &= wheel.IsOnGround;
			maxWheelRadiusMeters = MathF.Max( maxWheelRadiusMeters, wheel.Radius );

			float compressionRatio = 0f;
			if ( wheel.RestLength > 0f )
			{
				// Доля сжатия считается от текущего тюна колеса.
				// 0 = полностью разжато, 1 = сжато в упор.
				compressionRatio = 1f - Math.Clamp( wheel.LastLength / wheel.RestLength, 0f, 1f );
			}

			compressionSum += compressionRatio;
			maxCompressionRatio = MathF.Max( maxCompressionRatio, compressionRatio );
		}

		if ( validWheelCount == 0 )
			return false;

		averageCompressionRatio = compressionSum / validWheelCount;

		var root = GameObject.Root;
		if ( !root.IsValid() )
			return false;

		float waterMargin = maxWheelRadiusMeters.MeterToInch() + WaterMarginExtra;
		float lowestZ = root.GetBounds().Mins.z;
		bool waterUnsafe = lowestZ <= WaterLevelZ + waterMargin;
		float speedKmh = _chassis.TotalSpeed.InchToMeter() * 3.6f;
		bool stuckUnsafe = validWheelCount >= 4
			&& allWheelsGrounded
			&& _chassis.AnyInput
			&& speedKmh <= StuckSpeedKmh
			&& averageCompressionRatio >= StuckCompressionRatio;

		unsafeNow = waterUnsafe || stuckUnsafe;
		return true;
	}
}
