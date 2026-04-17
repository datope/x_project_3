using System;
using Lada2108;
using SimDrive.Utils;

namespace SimDrive;

public partial class DriveCarController
{
	public static float ExpDecay( float a, float b, float decay, float dt ) => b + (a - b) * MathF.Exp( -decay * dt );
	[Property, Feature( "Steer" )] public float MaxSteerAngle { get; set; } = 40f;
	[Property, Feature( "Steer" )] public float SteerAngleOffset { get; set; }
	[Property, Feature( "Steer" )] public float Caster { get; set; } = 25;

	// ConVars зарегистрированы на Lada2108Chassis (один глобальный набор имён).
	private static float SteerReturnSpeed => Lada2108Chassis.SteerReturnSpeed;
	private static float SteerInputResponse => Lada2108Chassis.SteerInputResponse;
	private static float MaxSteerAngleMultiplier => Lada2108Chassis.MaxSteerAngleMultiplier;
	public int CarDirection { get { return ForwardSpeed < 1 ? 0 : (VelocityAngle < 90 && VelocityAngle > -90 ? 1 : -1); } }
	public float VelocityAngle { get; private set; }


	private float currentSteerAngle;
	private void UpdateSteering( float dt )
	{
		var maxsteer = SteerAngleOffset + MaxSteerAngle;
		float targetSteerAngle = SteeringAngle * maxsteer;

		if ( !Input.Down( "Jump" ) )
			targetSteerAngle *= Math.Clamp( 1 - Math.Clamp( TotalSpeed / 3000, 0f, 0.85f ), -1, 1 );

		VelocityAngle = -Body.Velocity.SignedAngle( WorldRotation.Forward, WorldRotation.Up );

		float targetAngle = 0;

		if ( CarDirection > 0 && IsOnGround )
			targetAngle = VelocityAngle * MaxSteerAngleMultiplier * Math.Min( 1, TotalSpeed / 150 );

		float lerpSpeed = Math.Abs( SteeringAngle ) < 0.1f ? SteerReturnSpeed * 2 : SteerInputResponse * 2;

		currentSteerAngle = ExpDecay( currentSteerAngle, targetSteerAngle, lerpSpeed, Time.Delta );
		SteerAngle = new( 0, Math.Clamp( currentSteerAngle + targetAngle, -maxsteer, maxsteer ), 0 );
	}
}
