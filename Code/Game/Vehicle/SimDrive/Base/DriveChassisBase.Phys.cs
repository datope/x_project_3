using Sandbox;
using System;

namespace SimDrive;

public abstract partial class DriveChassisBase
{

	protected const float BrakeForce = 4500f;
	protected const float HandbrakeForce = 35000f;
	private float _timeDelta;
	[Property] protected Vector3 InertiaOffset { get; set; } = new( 1, 1, 1 );
	private Vector3 _inertia = new( 800, 3000, 6000 );
	protected void PhysicsSimulate()
	{
		if ( !Body.IsValid() || Wheels is null || Wheels.Count == 0 )
			return;
		Body.PhysicsBody.SetInertiaTensor( _inertia * InertiaOffset * Body.PhysicsBody.Mass, Rotation.Identity );
		_timeDelta = Time.Delta;

		if ( TotalSpeed < 10 && !AnyInput )
			Body.Velocity = 0;

		CombinedLoad = 0;

		foreach ( var v in Wheels )
			CombinedLoad += v.Fz;
		foreach ( var v in Wheels )
			UpdateWheel( v );

		Engine?.UpdateEngine( _timeDelta );
		foreach ( var v in Wheels )
			v.UpdateForce();
	}

	private void UpdateWheel( DriveWheel wheel )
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

		if ( TotalSpeed < 25 && !AnyInput )
		{
			wheel.BrakeTorque = HandbrakeForce;
		}
		wheel.DoPhysics( _timeDelta );
	}
}
