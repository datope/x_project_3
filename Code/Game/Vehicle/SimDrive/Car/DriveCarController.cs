using Sandbox;
using System;
using System.Collections.Generic;

namespace SimDrive;

[Group( "VehicleSim" )]
[Title( "Car" )]
public partial class DriveCarController : DriveChassisBase
{
	protected override void OnStart()
	{
		base.OnStart();
		if ( Wheels is null || Wheels.Count == 0 )
			SetupWheels();
		if ( MotorWheels is null || MotorWheels.Count == 0 )
			MotorWheels = new List<DriveWheel>( Wheels );
		if ( Engine is null || !Engine.IsValid() )
			CreatePowertrain();
		// ICE otherwise runs StarterCoroutine (async); sandbox cars feel dead until it finishes.
		if ( Engine.IsValid() && Engine.Type == Engine.EngineType.ICE )
			Engine.FlyingStartEnabled = true;
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( IsProxy )
			return;
		UpdateABS();
		UpdateESC();
		UpdateTCS();
		var dt = Time.Delta;
		SimulateAerodinamics( dt );
		UpdateSteering( dt );
		UpdateUnflip( dt );
		UpdateDrift( dt );
	}

	private void UpdateUnflip( float dt )
	{
		if ( Math.Abs( SteeringAngle ) < 0.1f )
			return;

		if ( IsOnGround || Math.Abs( WorldRotation.Roll() ) < 60 )
			return;

		var angVel = Body.WorldTransform.PointToLocal( WorldPosition + Body.AngularVelocity );


		float maxAngularVelocity = 2.0f;

		float velocityFactor = 1.0f - Math.Clamp( Math.Abs( angVel.x ) / maxAngularVelocity, 0f, 1f );

		if ( velocityFactor <= 0.01f )
			return;

		var force = SteeringAngle * velocityFactor * 150;

		Body.AngularVelocity -= Body.WorldRotation.Forward * force * dt;
	}
}
