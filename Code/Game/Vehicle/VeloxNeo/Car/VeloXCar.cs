using Sandbox;
using System;
using System.Collections.Generic;

namespace VeloxNeo;

[Group( "VeloxNeo" )]
[Title( "Lada 2108 - Car" )]
public partial class VeloxNeoChassis : VeloxNeoBase
{
	/// <summary>Р•СЃР»Рё РІРєР» вЂ” <see cref="WheelPowertrain"/> РїРѕРґСЃС‚Р°РІР»СЏРµС‚ РЅР° РєРѕР»РµСЃРѕ Р·Р°РґР°РЅРЅС‹Р№ <see cref="DebugDriveTorqueNm"/> РІРјРµСЃС‚Рѕ РјРѕРјРµРЅС‚Р° СЃ РјРѕС‚РѕСЂР° (С‚РѕР»СЊРєРѕ РѕС‚Р»Р°РґРєР° С‚СЂРµРЅРёСЏ/С€Р°СЃСЃРё).</summary>
	[Property, Group( "Debug" )] public bool DebugDriveTorqueOverride { get; set; }

	/// <summary>РњРѕРјРµРЅС‚ РїСЂРёРІРѕРґР° РЅР° РєР°Р¶РґРѕРµ РјРѕС‚РѕСЂРЅРѕРµ РєРѕР»РµСЃРѕ (РќВ·Рј), РєРѕРіРґР° РІРєР»СЋС‡С‘РЅ <see cref="DebugDriveTorqueOverride"/>.</summary>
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
