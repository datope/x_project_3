using Sandbox;

namespace VeloX;

public abstract partial class VeloXBase
{

	protected const float BrakeForce = 4500f;
	protected const float HandbrakeForce = 35000f;
	private float _timeDelta;
	[Property] protected Vector3 InertiaOffset { get; set; } = new( 1, 1, 1 );
	[Property, Range( 0, 1 )] public float FrontBrakeBias { get; set; } = 0.65f;
	protected void PhysicsSimulate()
	{
		float m = Body.PhysicsBody.Mass;
		const float mToInSq = 39.37f * 39.37f;
		float dx = Dimensions.x, dy = Dimensions.y, dz = Dimensions.z;
		var tensor = new Vector3(
			(1f / 12f) * m * (dy * dy + dz * dz) * mToInSq,
			(1f / 12f) * m * (dx * dx + dz * dz) * mToInSq,
			(1f / 12f) * m * (dx * dx + dy * dy) * mToInSq
		);
		Body.PhysicsBody.SetInertiaTensor( tensor * InertiaOffset, Rotation.Identity );
		_timeDelta = Time.Delta;

		if ( Wheels.Count > 0 )
		{


			if ( TotalSpeed < 10 && !AnyInput )
				Body.Velocity = 0;

			CombinedLoad = 0;

			foreach ( var v in Wheels )
				CombinedLoad += v.Fz;
			foreach ( var item in Wheels )
				UpdateWheel( item );

			
			Engine.UpdateEngine( _timeDelta );
			foreach ( var v in Wheels )
				v.UpdateForce();



		}
	}

	private void UpdateWheel( VeloXWheel wheel )
	{
		if ( wheel.IsFront )
		{
			wheel.BrakeTorque = SwappedBrakes * BrakeForce * FrontBrakeBias * 2f;
			wheel.GripOffset = GripOffset;
		}
		else
		{
			wheel.BrakeTorque = SwappedBrakes * BrakeForce * (1f - FrontBrakeBias) * 2f;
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
