using Sandbox;
using System;

namespace VeloxNeo;


public partial class VeloxNeoChassis
{
	public bool TCSActive { get; private set; } = true;
	public static bool UseTCS = true;

	private void UpdateTCS()
	{
		TCSActive = false;

		if ( !UseTCS )
			return;

		if ( TotalSpeed < 50 || CarDirection != 1 )
			return;

		var tractionWheels = MotorWheels is { Count: > 0 } ? MotorWheels : Wheels;
		if ( tractionWheels is null || tractionWheels.Count == 0 )
			return;

		float vehicleSpeed = TotalSpeed.InchToMeter();

		foreach ( var wheel in tractionWheels )
		{
			if ( wheel is null || !wheel.IsValid() || !wheel.IsOnGround )
				continue;

			float wheelLinearSpeed = wheel.AngularVelocity * wheel.Radius;
			float wheelSlip = wheelLinearSpeed - vehicleSpeed;

			if ( wheelSlip > 2.0f )
			{
				TCSActive = true;
				wheel.BrakeTorque = wheelSlip * 1000;
			}
		}
	}
}
