using Sandbox;
using System;

namespace VeloxNeo;

public partial class VeloxNeoChassis
{
	[Property, Feature( "Downforce" ), Range( 0f, 100f )] public float Downforce { get; set; } = VeloxNeoTune.Downforce.Strength;
	[Property, Feature( "Downforce" )] public bool AntiRollBarEnabled { get; set; } = VeloxNeoTune.Downforce.AntiRollBarEnabled;
	[Property, Feature( "Downforce" )] public bool CurbAssistEnabled { get; set; } = VeloxNeoTune.Downforce.CurbAssistEnabled;
	[Property, Feature( "Downforce" ), Range( 0f, 90f )] public float MaxRollDegrees { get; set; } = VeloxNeoTune.Downforce.MaxRollDegrees;
	[Property, Feature( "Downforce" ), Range( 0f, 90f )] public float MaxPitchDegrees { get; set; } = VeloxNeoTune.Downforce.MaxPitchDegrees;

	private TimeSince _sinceCurbAssistGrounded = 10f;
	private Vector3 _lastCurbAssistNormal = Vector3.Up;

	private void SimulateDownforce()
	{
		if ( Downforce <= 0f || !Body.IsValid() || Wheels is null || Wheels.Count == 0 )
			return;

		var normalSum = Vector3.Zero;
		int groundedCount = 0;
		foreach ( var wheel in Wheels )
		{
			if ( wheel is not { IsValid: true, IsOnGround: true } )
				continue;

			normalSum += wheel.ContactNormal;
			groundedCount++;
		}

		if ( groundedCount == 0 )
			return;

		float t = Math.Clamp( Downforce / 100f, 0f, 1f );
		float speed = TotalSpeed.InchToMeter();
		float speed01 = Math.Clamp( speed / 70f, 0f, 1f );
		float forceN = Mass * 9.81f * MathX.Lerp( 0f, 4f, t ) * (0.25f + speed01 * speed01);

		Body.ApplyForce( -normalSum.Normal * forceN.MeterToInch() );
	}

	private void SimulateCurbAssist()
	{
		if ( !AntiRollBarEnabled || !CurbAssistEnabled || !Body.IsValid() || Wheels is null || Wheels.Count == 0 )
			return;

		var normalSum = Vector3.Zero;
		int groundedCount = 0;
		foreach ( var wheel in Wheels )
		{
			if ( wheel is not { IsValid: true, IsOnGround: true } )
				continue;

			normalSum += wheel.ContactNormal;
			groundedCount++;
		}

		if ( groundedCount > 0 )
		{
			_lastCurbAssistNormal = normalSum.Normal;
			_sinceCurbAssistGrounded = 0f;
		}
		else if ( _sinceCurbAssistGrounded > 0.35f )
		{
			return;
		}

		var normal = _lastCurbAssistNormal.IsNearZeroLength ? Vector3.Up : _lastCurbAssistNormal.Normal;
		float upwardSpeed = Body.Velocity.Dot( normal );
		float maxUpwardSpeed = 90f;
		if ( upwardSpeed > maxUpwardSpeed )
			Body.Velocity -= normal * (upwardSpeed - maxUpwardSpeed);

		if ( upwardSpeed > 0f )
		{
			float speed01 = Math.Clamp( TotalSpeed.InchToMeter() / 45f, 0f, 1f );
			float forceN = Mass * 9.81f * MathX.Lerp( 1.5f, 3.0f, speed01 );
			Body.ApplyForce( -normal * forceN.MeterToInch() );
		}
	}

	private void SimulateAntiRollBarLimit()
	{
		if ( !AntiRollBarEnabled || !Body.IsValid() )
			return;

		var angles = WorldRotation.Angles();
		ApplyAngleLimitTorque( angles.roll.NormalizeDegrees(), MaxRollDegrees, WorldRotation.Forward );
		ApplyAngleLimitTorque( angles.pitch.NormalizeDegrees(), MaxPitchDegrees, WorldRotation.Right );

		if ( !IsOnGround )
			DampenAirRollAndPitch();
	}

	private void ApplyAngleLimitTorque( float angleDegrees, float limitDegrees, Vector3 axis )
	{
		float limit = Math.Clamp( limitDegrees, 0f, 90f );
		float absAngle = Math.Abs( angleDegrees );
		if ( absAngle <= limit )
			return;

		float excess = (absAngle - limit).DegreeToRadian();
		float angularVelocity = Body.AngularVelocity.Dot( axis );
		float torque = -Math.Sign( angleDegrees ) * excess * 120000f - angularVelocity * 22000f;

		Body.ApplyTorque( axis * Math.Clamp( torque, -160000f, 160000f ) );
	}

	private void DampenAirRollAndPitch()
	{
		var angularVelocity = Body.AngularVelocity;
		var yaw = WorldRotation.Up * angularVelocity.Dot( WorldRotation.Up );
		var pitch = WorldRotation.Right * angularVelocity.Dot( WorldRotation.Right );
		var roll = WorldRotation.Forward * angularVelocity.Dot( WorldRotation.Forward );

		Body.AngularVelocity = yaw + pitch * 0.82f + roll * 0.55f;
	}
}
