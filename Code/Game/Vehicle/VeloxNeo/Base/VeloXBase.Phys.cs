using Sandbox;
using System;

namespace VeloxNeo;

public abstract partial class VeloxNeoBase
{

	protected const float BrakeForce = VeloxNeoTune.Brakes.BrakeForce;
	protected const float HandbrakeForce = VeloxNeoTune.Brakes.HandbrakeForce;
	private float _timeDelta;
	[Property] protected Vector3 InertiaOffset { get; set; } = VeloxNeoTune.PhysInertia.Offset;
	private Vector3 _inertia = VeloxNeoTune.PhysInertia.Diagonal;
	protected void PhysicsSimulate()
	{
		if ( !Body.IsValid() || !Body.PhysicsBody.IsValid() )
			return;

		Body.PhysicsBody.SetInertiaTensor( _inertia * InertiaOffset * Body.PhysicsBody.Mass, Rotation.Identity );
		_timeDelta = Time.Delta;
		Wheels ??= FindWheels();
		if ( Wheels is null || Wheels.Count == 0 )
			return;

		if ( TotalSpeed < 10 && !AnyInput )
		{
			Body.Velocity = 0;
			Body.AngularVelocity = Vector3.Zero;
		}

		CombinedLoad = 0;

		foreach ( var v in Wheels )
			CombinedLoad += v.Fz;
		foreach ( var v in Wheels )
			UpdateWheel( v );

		Engine?.UpdateEngine( _timeDelta );
		foreach ( var v in Wheels )
			v.UpdateForce();
	}

	private void UpdateWheel( VeloxNeoWheel wheel )
	{
		GripOffset = Math.Clamp( GripOffset, -1, 1 ); // property sync bug fixing
		if ( wheel.IsFront )
		{
			wheel.BrakeTorque = SwappedBrakes * BrakeForce * 1.3f;
			wheel.GripOffset = GripOffset;
		}
		else
		{
			wheel.BrakeTorque = SwappedBrakes * BrakeForce * 0.7f;
			wheel.BrakeTorque += Handbrake * HandbrakeForce;
			wheel.GripOffset = -GripOffset;
		}

		// s_2114_4k: СѓРґРµСЂР¶Р°РЅРёРµ РЅР° РјРµСЃС‚Рµ Р±РµР· РіР°Р·Р°/С‚РѕСЂРјРѕР·Р° РЅР° РјР°Р»РѕР№ СЃРєРѕСЂРѕСЃС‚Рё.
		if ( TotalSpeed < 25 && !AnyInput )
		{
			wheel.BrakeTorque = HandbrakeForce;
		}
		wheel.DoPhysics( _timeDelta );
	}
}
