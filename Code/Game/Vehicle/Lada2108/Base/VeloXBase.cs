using System;

namespace Lada2108;


public abstract partial class Lada2108Base : Component, IGameObjectNetworkEvents, IScenePhysicsEvents
{
	[Sync, Change( nameof( OnEngineIgnitionChange ) )]
	public bool EngineIgnition { get; set; }

	protected override void OnStart()
	{
		base.OnStart();

		Body.InertiaTensor = Lada2108Tune.Chassis.BodyInertiaTensor;
		Collider.Friction = Lada2108Tune.Chassis.ColliderFriction;
		Body.EnhancedCcd = true;
		if ( Body.PhysicsBody is not null && Body.PhysicsBody.IsValid() )
			Body.PhysicsBody.EnhancedCcd = true;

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


	[Property] public Vector3 AngularDrag { get; set; } = Lada2108Tune.Chassis.AngularDrag;
	[Property] public float Mass { get; set; } = Lada2108Tune.Chassis.MassKg;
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
		Body ??= Components.Get<Rigidbody>();
		Collider ??= Components.Get<Collider>();

		if ( Body.IsValid() )
		{
			InitMassCenter = Body.MassCenterOverride;
			Body.CollisionEventsEnabled = true;
			Body.CollisionUpdateEventsEnabled = true;
			Body.RigidbodyFlags = RigidbodyFlags.DisableCollisionSounds;
			// Вкл/выкл; по API s&box CCD в первую очередь помогает против *динамических* тел, не статического мира.
			Body.EnhancedCcd = true;
			if ( Body.PhysicsBody is not null && Body.PhysicsBody.IsValid() )
				Body.PhysicsBody.EnhancedCcd = true;
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsProxy && Body.IsValid() && Body.PhysicsBody.IsValid() )
		{
			// Как velox2114/VeloXBase: одна цепочка с коробкой, TCS, ассистами и префабами под эту ось.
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
