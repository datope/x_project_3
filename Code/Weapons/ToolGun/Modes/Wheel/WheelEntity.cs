public class WheelEntity : Component, IPlayerControllable
{
	[Property, Range( 0, 1 ), ClientEditable]
	public bool Reversed { get; set; } = false;

	[Property, Range( 0, 1 ), ClientEditable]
	public float Speed { get; set; } = 0.5f;

	[Property, Range( 0, 1 ), ClientEditable]
	public float Power { get; set; } = 0.5f;

	/// <summary> If false, throttle/brake still apply but steering is skipped (rear axle). </summary>
	[Property, Sync, ClientEditable]
	public bool ApplySteering { get; set; } = true;

	/// <summary> Flip left/right steering (some wheel layouts need it after axis tweaks). </summary>
	[Property, Sync, ClientEditable, Range( 0, 1 )]
	public bool InvertSteering { get; set; } = false;

	/// <summary> Applied to <see cref="WheelJoint.TargetSteeringAngle"/>; use <c>-1</c> on the right-side steered wheels so both fronts yaw the same way in world space (joint local axis is mirrored per side). </summary>
	[Property, Sync, ClientEditable]
	public float SteeringAngleMultiplier { get; set; } = 1f;

	/// <summary> Multiplies spin motor torque (raise on heavy chassis). </summary>
	[Property, Sync, ClientEditable, Range( 0.1f, 20f )]
	public float MotorTorqueScale { get; set; } = 1f;

	/// <summary> Multiplies spin motor angular speed target. </summary>
	[Property, Sync, ClientEditable, Range( 0.1f, 5f )]
	public float MotorSpeedScale { get; set; } = 1f;

	/// <summary> Multiplies steering assist torque. </summary>
	[Property, Sync, ClientEditable, Range( 0.1f, 20f )]
	public float SteeringTorqueScale { get; set; } = 1f;

	/// <summary> Max steer angle in degrees (each direction). </summary>
	[Property, Sync, ClientEditable, Range( 5f, 60f )]
	public float MaxSteerAngleDegrees { get; set; } = 30f;

	[Property, Sync, ClientEditable]
	public ClientInput Forward { get; set; }

	[Property, Sync, ClientEditable]
	public ClientInput Reverse { get; set; }

	[Property, Sync, ClientEditable]
	public ClientInput Break { get; set; }

	[Property, Sync, ClientEditable]
	public ClientInput TurnLeft { get; set; }

	[Property, Sync, ClientEditable]
	public ClientInput TurnRight { get; set; }

	protected override void OnEnabled()
	{
		base.OnEnabled();
	}

	public void OnStartControl()
	{
	}

	public void OnEndControl()
	{
	}

	public void OnControl()
	{
		var joint = GetComponentInChildren<WheelJoint>();
		if ( !joint.IsValid() ) return;

		var forward = Forward.GetAnalog();
		var reverse = Reverse.GetAnalog();
		var speed = (forward - reverse).Clamp( -1, 1 );

		var motorTorque = MotorTorqueScale * Power;
		var motorSpeed = MotorSpeedScale * Speed;

		if ( Break.GetAnalog() > 0.1f )
		{
			joint.EnableSpinMotor = true;
			joint.SpinMotorSpeed = 0;
			joint.MaxSpinTorque = 500000f * motorTorque;
		}
		else if ( speed.AlmostEqual( 0.0f ) )
		{
			joint.EnableSpinMotor = false;
		}
		else
		{
			if ( Reversed ) speed = -speed;

			joint.EnableSpinMotor = true;
			joint.SpinMotorSpeed = -2000f * speed * motorSpeed;
			joint.MaxSpinTorque = 200000f * motorTorque;
		}

		if ( ApplySteering )
		{
			var left = TurnLeft.GetAnalog();
			var right = TurnRight.GetAnalog();
			var dir = (right - left).Clamp( -1, 1 );
			if ( InvertSteering )
				dir = -dir;

			if ( !dir.AlmostEqual( 0.0f ) )
			{
				joint.EnableSteering = true;
				// With limits off, the steering servo often loses to tire friction on the ground; in air it still rotates.
				joint.EnableSteeringLimit = true;
				joint.SteeringDampingRatio = 1.0f;
				// Heavy cars need much more than light tool wheels to twist the tire against ground contact.
				joint.MaxSteeringTorque = 125_000_000f * SteeringTorqueScale;
				var lim = Math.Clamp( MaxSteerAngleDegrees, 5f, 60f );
				joint.SteeringLimits = new Vector2( -lim, lim );
				joint.TargetSteeringAngle = MaxSteerAngleDegrees * dir * SteeringAngleMultiplier;
			}
			else
			{
				joint.TargetSteeringAngle = 0;
			}
		}
		else
		{
			joint.TargetSteeringAngle = 0;
		}

	}
}

