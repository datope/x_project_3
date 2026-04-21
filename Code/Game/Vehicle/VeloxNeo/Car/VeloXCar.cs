using Sandbox;
using System;
using System.Collections.Generic;

namespace VeloxNeo;

[Group( "VeloxNeo" )]
[Title( "Lada 2108 - Car" )]
public partial class VeloxNeoChassis : VeloxNeoBase
{
	/// <summary>Если вкл — <see cref="WheelPowertrain"/> подставляет на колесо заданный <see cref="DebugDriveTorqueNm"/> вместо момента с мотора (только отладка трения/шасси).</summary>
	[Property, Group( "Debug" )] public bool DebugDriveTorqueOverride { get; set; }

	/// <summary>Момент привода на каждое моторное колесо (Н·м), когда включён <see cref="DebugDriveTorqueOverride"/>.</summary>
	[Property, Group( "Debug" )] public float DebugDriveTorqueNm { get; set; }

	protected override void OnStart()
	{
		base.OnStart();
		_sinceSpawn = 0;
		if ( Wheels is null || Wheels.Count == 0 )
			SetupWheels();
		if ( Wheels is null || Wheels.Count == 0 )
			return;

		if ( MotorWheels is null || MotorWheels.Count == 0 )
			MotorWheels = new List<VeloxNeoWheel>( Wheels );
		
		CreatePowertrain();

		Vehicles.Lada2107.Lada2107Tune.ApplyBaselineIfLada2107( this );

		ApplyWheelTuneFromInspector();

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
		if ( !Body.IsValid() )
			return;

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
