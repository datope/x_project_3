using Sandbox;
using System;

namespace VeloX;


public abstract partial class VeloXBase : Component, IGameObjectNetworkEvents, IScenePhysicsEvents
{
	[Sync, Change( nameof( OnEngineIgnitionChange ) )]
	public bool EngineIgnition { get; set; }

	protected override void OnStart()
	{
		base.OnStart();
		Collider.Friction = 0.3f;
	}
	private void OnEngineIgnitionChange( bool oldvalue, bool newvalue )
	{
		if ( newvalue )
			Engine?.StartEngine();
		else
			Engine?.StopEngine();
	}


	[Property] public Vector3 AngularDrag { get; set; } = new( -0.1f, -0.1f, -3 );
	[Property] public float Mass { get; set; } = 900;
	[Property] public Vector3 Dimensions { get; set; } = new( 2f, 4.5f, 1.5f );
	[Property, Range( 0.9f, 1.1f )] public float OffsetMass { get; set; } = 1;
	[Property, Range( -0.1f, 0.1f )] public float GripOffset { get; set; }
	[Property, Feature( "Steer" )] public virtual float Caster { get; set; }
	[Property, Group( "Components" )] public Rigidbody Body { get; protected set; }
	[Property, Group( "Components" )] public Collider Collider { get; protected set; }

	[Sync( SyncFlags.Interpolate )] public Angles SteerAngle { get; set; }
	[Sync( SyncFlags.Interpolate )] public Vector3 LocalVelocity { get; set; }
	[Sync( SyncFlags.Interpolate )] public Vector3 Velocity { get; set; }


	public float ForwardSpeed;
	public float TotalSpeed;
	public Vector3 InitMassCenter { get; private set; }

	public bool UseUserInput = true;

	protected override void OnAwake()
	{
		InitMassCenter = Body.MassCenterOverride;
		Body.CollisionEventsEnabled = true;
		Body.CollisionUpdateEventsEnabled = true;
		Body.RigidbodyFlags = RigidbodyFlags.DisableCollisionSounds;
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsProxy )
		{
			LocalVelocity = WorldTransform.PointToLocal( WorldPosition + Body.Velocity );
			Velocity = Body.Velocity;
		}
		ForwardSpeed = LocalVelocity.x;

		TotalSpeed = LocalVelocity.Length;

		if ( IsProxy )
			return;

		Body.MassOverride = Mass * OffsetMass.Clamp( 0.9f, 1.1f );
	}
	void IScenePhysicsEvents.PrePhysicsStep()
	{
		if ( IsProxy )
			return;

		FixedUpdate();
	}
	protected virtual void FixedUpdate()
	{
		if ( UseUserInput )
			UpdateInput();
		PhysicsSimulate();
	}

}
