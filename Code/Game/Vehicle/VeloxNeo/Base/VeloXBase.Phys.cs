using Sandbox;
using System;

namespace VeloxNeo;

public abstract partial class VeloxNeoBase
{

	private float _timeDelta;
	[Property] protected Vector3 InertiaOffset { get; set; } = VeloxNeoTune.PhysInertia.Offset;
	private Vector3 _inertia = VeloxNeoTune.PhysInertia.Diagonal;

	/// <summary> Сток-тюн под конкретное ТС: диагональ тензора в <see cref="PhysicsSimulate"/> (масштабируется на массу узла). </summary>
	public void SetRollingInertiaFromBaseline( Vector3 diagonal, Vector3 offset )
	{
		_inertia = diagonal;
		InertiaOffset = offset;
	}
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

		// s_2114_4k: удержание на месте без газа/тормоза на малой скорости.
		if ( TotalSpeed < 25 && !AnyInput )
		{
			wheel.BrakeTorque = HandbrakeForce;
		}
		wheel.DoPhysics( _timeDelta );
	}
}
