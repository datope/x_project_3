using Sandbox;
using System;
namespace SimDrive;

public abstract partial class DriveChassisBase
{
	internal readonly DriveInputResolver Input = new();

	public Guid DriverId { get; set; }

	/// <summary> Seated player connection, or <see cref="GameObject.Network.Owner"/> when nobody is in the chair (spawn / sandbox control). </summary>
	public Connection Driver
	{
		get
		{
			if ( DriverId != Guid.Empty )
			{
				var byId = Connection.Find( DriverId );
				if ( byId is not null && byId.IsActive )
					return byId;
			}
			return GameObject.Network?.Owner;
		}
	}

	public bool IsDriver => Connection.Local == Driver;
	protected bool IsDriverActive => Driver is not null;

	public Vector2 MouseDelta => IsDriverActive ? Input.MouseDelta : default;
	public Vector2 MouseWheel => IsDriverActive ? Input.MouseWheel : default;
	public Angles AnalogLook => IsDriverActive ? Input.AnalogLook : default;
	public Vector3 AnalogMove => IsDriverActive ? Input.AnalogMove : default;

	private float throttle;
	private float brakes;
	private float steerAngle;
	private float handbrake;

	public bool CanInputSwapping { get; set; } = true;
	public bool IsInputSwapped => CanInputSwapping && Transmission is not null && Transmission.IsValid() && Transmission.Gear < 0;

	public bool IsShiftingDown { get; private set; }


	public bool IsShiftingUp { get; private set; }

	public float IsClutching { get; private set; }

	public float SwappedThrottle => IsInputSwapped ? Brakes : Throttle;
	public float SwappedBrakes => IsInputSwapped ? Throttle : Brakes;


	public bool AnyInput => Throttle > 0 || Brakes > 0;

	[Sync]
	public float VerticalInput
	{
		get => throttle - brakes;
		set
		{
			float clampedValue = Math.Clamp( value, -1, 1 );

			if ( value > 0 )
			{
				throttle = clampedValue;
				brakes = 0;
			}
			else
			{
				throttle = 0;
				brakes = -clampedValue;
			}
		}
	}

	/// <summary>
	///     Throttle axis.
	///     For combined throttle/brake input use 'VerticalInput' instead.
	/// </summary>
	[Sync( SyncFlags.Interpolate ), Range( 0, 1 ), Property, ReadOnly]
	public float Throttle
	{
		get => throttle;
		set => throttle = Math.Clamp( value, 0, 1 );
	}

	/// <summary>
	///     Brake axis.
	///     For combined throttle/brake input use 'VerticalInput' instead.
	/// </summary>
	[Range( 0, 1 ), Property, ReadOnly]
	public float Brakes
	{
		get => brakes;
		set => brakes = Math.Clamp( value, 0, 1 );
	}

	[Sync( SyncFlags.Interpolate ), Range( 0, 1 ), Property, ReadOnly]
	public float SteeringAngle
	{
		get => steerAngle;
		set => steerAngle = Math.Clamp( value, -1, 1 );
	}

	[Sync]
	public float Handbrake
	{
		get => handbrake;
		set => handbrake = Math.Clamp( value, 0, 1 );
	}


	public void ResetInput()
	{
		VerticalInput = 0;
		Handbrake = 0;

		SteeringAngle = 0;

		IsClutching = 0;

		IsShiftingUp = false;
		IsShiftingDown = false;
	}
	protected void UpdateInput()
	{
		if ( IsDriverActive )
		{

			Brakes = Driver.Down( "Backward" ) ? 1 : 0;
			Throttle = Driver.Down( "Forward" ) ? 1 : 0;

			Handbrake = Driver.Down( "Jump" ) ? 1 : 0;

			SteeringAngle = (Driver.Down( "Left" ) ? 1 : 0) - (Driver.Down( "Right" ) ? 1 : 0);
		}
		else
		{
			ResetInput();
		}

		if ( TotalSpeed < 150 && Driver is null )
			Handbrake = 1;

	}


	public bool Down( string action )
	{
		return IsDriverActive && Input.Down( action );
	}

	public bool Pressed( string action )
	{
		return IsDriverActive && Input.Pressed( action );
	}

	public bool Released( string action )
	{
		return IsDriverActive && Input.Released( action );
	}

	public void TriggerHaptics( float leftMotor, float rightMotor, float leftTrigger = 0f, float rightTrigger = 0f, int duration = 500 )
	{
		if ( IsDriverActive )
		{
			Input.TriggerHaptics( leftMotor, rightMotor, leftTrigger, rightTrigger, duration );
		}
	}
	public void TriggerHaptics( HapticEffect effect, float lengthScale = 1, float frequencyScale = 1, float amplitudeScale = 1 )
	{
		if ( IsDriverActive )
		{
			Input.TriggerHaptics( effect, lengthScale, frequencyScale, amplitudeScale );
		}
	}

	public void StopAllHaptics()
	{
		if ( IsDriverActive )
			Input.StopAllHaptics();
	}

}
