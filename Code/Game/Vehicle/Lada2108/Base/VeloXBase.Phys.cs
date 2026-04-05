using Sandbox;
using System;

namespace Lada2108;

public abstract partial class Lada2108Base
{

	protected const float BrakeForce = Lada2108Tune.Brakes.BrakeForce;
	protected const float HandbrakeForce = Lada2108Tune.Brakes.HandbrakeForce;
	private float _timeDelta;
	[Property] protected Vector3 InertiaOffset { get; set; } = Lada2108Tune.PhysInertia.Offset;
	private Vector3 _inertia = Lada2108Tune.PhysInertia.Diagonal;
	protected void PhysicsSimulate()
	{
		if ( !Body.IsValid() || !Body.PhysicsBody.IsValid() )
			return;

		Body.PhysicsBody.SetInertiaTensor( _inertia * InertiaOffset * Body.PhysicsBody.Mass, Rotation.Identity );
		_timeDelta = Time.Delta;
		Wheels ??= FindWheels();
		if ( Wheels is null || Wheels.Count == 0 )
			return;

		// Как meteorlab.s_2114_4k Base/VeloXBase.Phys.cs (стоп кроллингу без ввода).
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

	private void UpdateWheel( Lada2108Wheel wheel )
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

		// s_2114_4k: удержание на месте без газа/тормоза на малой скорости.
		if ( TotalSpeed < 25 && !AnyInput )
		{
			wheel.BrakeTorque = HandbrakeForce;
		}
		wheel.DoPhysics( _timeDelta );
	}
}
