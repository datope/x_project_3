using System;

namespace SimDrive;


public abstract partial class DriveChassisBase : Component, IGameObjectNetworkEvents, IScenePhysicsEvents
{
	[Sync, Change( nameof( OnEngineIgnitionChange ) )]
	public bool EngineIgnition { get; set; }

	protected override void OnStart()
	{
		base.OnStart();
		if ( !Body.IsValid() || !Collider.IsValid() )
			return;
		Body.InertiaTensor = new Vector3( 800000, 6000000, 4000000 );
		Collider.Friction = 0.3f;

		if ( !IsProxy )
		{
			EngineIgnition = false;
			Handbrake = 1;
		}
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
	[Property] public float GripOffset { get; set; }
	[Property, Group( "Components" )] public Rigidbody Body { get; protected set; }
	[Property, Group( "Components" )] public Collider Collider { get; protected set; }

	[Sync( SyncFlags.Interpolate )] public Angles SteerAngle { get; set; }

	[Sync( SyncFlags.Interpolate )] public Vector3 LocalVelocity { get; set; }
	[Sync( SyncFlags.Interpolate )] public Vector3 Velocity { get; set; }
	public float ForwardSpeed;
	public float TotalSpeed;
	public Vector3 InitMassCenter { get; private set; }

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
			Body.PhysicsBody.Mass = Mass;
		}
		ForwardSpeed = LocalVelocity.x;

		TotalSpeed = LocalVelocity.Length;

	}
	void IScenePhysicsEvents.PrePhysicsStep()
	{
		if ( IsProxy )
			return;
		FixedUpdate();
	}
	protected virtual void FixedUpdate()
	{
		UpdateInput();
		PhysicsSimulate();
	}

}
