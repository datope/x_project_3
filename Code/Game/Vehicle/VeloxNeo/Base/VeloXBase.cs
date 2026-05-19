using System;

namespace VeloxNeo;


public abstract partial class VeloxNeoBase : Component, IGameObjectNetworkEvents, IScenePhysicsEvents
{
	[ConVar( "xcphydebug", Help = "Включить усиленное логирование при столкновениях (1 - вкл, 0 - выкл)" )]
	public static bool XcPhyDebug { get; set; }

	[Sync, Change( nameof( OnEngineIgnitionChange ) )]
	public bool EngineIgnition { get; set; }

	protected override void OnAwake()
	{
		Body ??= Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		Collider ??= Components.Get<Collider>( FindMode.EverythingInSelfAndDescendants );

		var wheels = Components.GetAll<VeloxNeoWheel>( FindMode.EverythingInSelfAndDescendants );
		foreach ( var w in wheels )
		{
			w.Vehicle = this;
		}

		if ( Body.IsValid() )
		{
			InitMassCenter = Body.MassCenterOverride;
			Body.CollisionEventsEnabled = true;
			Body.CollisionUpdateEventsEnabled = true;
			Body.RigidbodyFlags = RigidbodyFlags.DisableCollisionSounds;
		}
	}


	protected override void OnStart()
	{
		base.OnStart();

		if ( Body.IsValid() )
		{
			if ( !IsProxy )
			{
				Body.InertiaTensor = VeloxNeoTune.Chassis.BodyInertiaTensor;
			}
			Collider.Friction = VeloxNeoTune.Chassis.ColliderFriction;
		}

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

	[Rpc.Broadcast]
	public static void ApplyCollisionImpulse( Rigidbody rb, Vector3 point, Vector3 impulse )
	{
		if ( !rb.IsValid() ) return;
		if ( rb.Network.Owner is null ) return;
		if ( !rb.Network.Owner.Id.Equals( Connection.Local.Id ) ) return;

		rb.ApplyImpulseAt( point, impulse );
	}

	[Property] public Vector3 AngularDrag { get; set; } = VeloxNeoTune.Chassis.AngularDrag;
	[Property] public float Mass { get; set; } = VeloxNeoTune.Chassis.MassKg;
	[Property, Group( "Drift" )] public float GripOffset { get; set; }
	[Property, Group( "Drift" )] public float BrakeForce { get; set; } = VeloxNeoTune.Brakes.BrakeForce;
	[Property, Group( "Drift" )] public float HandbrakeForce { get; set; } = VeloxNeoTune.Brakes.HandbrakeForce;
	[Property, Group( "Components" )] public Rigidbody Body { get; protected set; }
	[Property, Group( "Components" )] public Collider Collider { get; protected set; }

	[Sync( SyncFlags.Interpolate )] public Angles SteerAngle { get; set; }

	[Sync( SyncFlags.Interpolate )] public Vector3 LocalVelocity { get; set; }
	[Sync( SyncFlags.Interpolate )] public Vector3 Velocity { get; set; }

	public float ForwardSpeed;
	public float TotalSpeed;
	public Vector3 InitMassCenter { get; private set; }


	protected override void OnFixedUpdate()
	{
		if ( !IsProxy && Body.IsValid() && Body.PhysicsBody.IsValid() )
		{
			LocalVelocity = WorldTransform.PointToLocal( WorldPosition + Body.Velocity );
			Velocity = Body.Velocity;
			Body.PhysicsBody.Mass = Mass > 0 ? Mass : VeloxNeoTune.Chassis.MassKg;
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
	/// <summary>Вызывается из <see cref="FixedUpdate"/> перед физикой, когда <see cref="IsAiControlled"/>.</summary>
	public Action AiApplyDriveInput { get; set; }

	protected virtual void FixedUpdate()
	{
		if ( IsAiControlled )
			AiApplyDriveInput?.Invoke();
		else
			UpdateInput();

		PhysicsSimulate();
	}

}
