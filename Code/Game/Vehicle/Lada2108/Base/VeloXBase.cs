using System;

namespace Lada2108;


public abstract partial class Lada2108Base : Component, IGameObjectNetworkEvents, IScenePhysicsEvents
{
	[ConVar( "xcphydebug", Help = "Включить усиленное логирование при столкновениях (1 - вкл, 0 - выкл)" )]
	public static bool XcPhyDebug { get; set; }

	// === НАСТРОЙКИ ОТЗЫВЧИВОСТИ SOFT SYNC (GHOST PHYSICS) ===
	[ConVar( "xcphy_p_pos", Help = "Сила пружины (P) позиции. БОЛЬШЕ = машина быстрее и жестче догоняет свою сетевую позицию, МЕНЬШЕ = машина становится более 'резиновой' и плавной." )]
	public static float SoftSyncPPos { get; set; } = 2f;

	[ConVar( "xcphy_d_pos", Help = "Торможение/Демпфер (D) позиции. БОЛЬШЕ = гасит раскачку (машина не 'летает' туда-сюда), МЕНЬШЕ = машина будет долго дергаться на пружине." )]
	public static float SoftSyncDPos { get; set; } = 0.2f;

	[ConVar( "xcphy_max_force", Help = "Лимит силы тяги (Ньютоны). БОЛЬШЕ = машина как бетонная стена (сопротивляется тарану), МЕНЬШЕ = машина легко отлетает от удара." )]
	public static float SoftSyncMaxForce { get; set; } = 2000f;

	[ConVar( "xcphy_p_rot", Help = "Сила пружины (P) вращения. БОЛЬШЕ = машина жестко держит свой сетевой угол, МЕНЬШЕ = машину легче развернуть боковым ударом." )]
	public static float SoftSyncPRot { get; set; } = 2f;

	[ConVar( "xcphy_d_rot", Help = "Торможение/Демпфер (D) вращения. БОЛЬШЕ = гасит раскачивания кузова после удара, МЕНЬШЕ = кузов будет долго 'шататься'." )]
	public static float SoftSyncDRot { get; set; } = 0.2f;

	[ConVar( "xcphy_max_torque", Help = "Лимит силы вращения (Момент). БОЛЬШЕ = машину сложно развернуть тараном, МЕНЬШЕ = она легко закручивается от удара в бок." )]
	public static float SoftSyncMaxTorque { get; set; } = 1000f;
	// =========================================================

	[Sync, Change( nameof( OnEngineIgnitionChange ) )]
	public bool EngineIgnition { get; set; }

	[Property] public GameObject PhysicalCarPrefab { get; set; }
	public GameObject PhysicalCar { get; private set; }

	[Sync( SyncFlags.Interpolate )] public Vector3 NetPosition { get; set; }
	[Sync( SyncFlags.Interpolate )] public Rotation NetRotation { get; set; }
	[Sync( SyncFlags.Interpolate )] public Vector3 NetVelocity { get; set; }

	protected override void OnAwake()
	{
		if ( PhysicalCarPrefab.IsValid() )
		{
			PhysicalCar = PhysicalCarPrefab.Clone( WorldPosition, WorldRotation );

			Body = PhysicalCar.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
			Collider = PhysicalCar.Components.Get<Collider>( FindMode.EverythingInSelfAndDescendants );

			var wheels = PhysicalCar.Components.GetAll<Lada2108Wheel>( FindMode.EverythingInSelfAndDescendants );
			foreach ( var w in wheels )
			{
				w.Vehicle = this;
			}

			var forwarder = PhysicalCar.Components.GetOrCreate<Lada2108CollisionForwarder>();
			forwarder.Vehicle = this;
		}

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


	protected override void OnStart()
	{
		base.OnStart();

		if ( Body.IsValid() )
		{
			Body.InertiaTensor = Lada2108Tune.Chassis.BodyInertiaTensor;
			Collider.Friction = Lada2108Tune.Chassis.ColliderFriction;
			Body.EnhancedCcd = true;
			if ( Body.PhysicsBody is not null && Body.PhysicsBody.IsValid() )
				Body.PhysicsBody.EnhancedCcd = true;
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


	protected override void OnFixedUpdate()
	{
		if ( !IsProxy && Body.IsValid() && Body.PhysicsBody.IsValid() )
		{
			// Как velox2114/VeloXBase: одна цепочка с коробкой, TCS, ассистами и префабами под эту ось.
			LocalVelocity = PhysicalCar.IsValid() ? PhysicalCar.WorldTransform.PointToLocal( PhysicalCar.WorldPosition + Body.Velocity ) : WorldTransform.PointToLocal( WorldPosition + Body.Velocity );
			Velocity = Body.Velocity;
			Body.PhysicsBody.Mass = Mass;

			if ( PhysicalCar.IsValid() )
			{
				NetPosition = PhysicalCar.WorldPosition;
				NetRotation = PhysicalCar.WorldRotation;
				NetVelocity = Body.Velocity;
				WorldPosition = PhysicalCar.WorldPosition;
				WorldRotation = PhysicalCar.WorldRotation;
			}
		}

		if ( IsProxy && PhysicalCar.IsValid() && Body.IsValid() && Body.PhysicsBody.IsValid() )
		{
			// Ghost physics - тянем машину
			var currentPos = PhysicalCar.WorldPosition;
			var currentRot = PhysicalCar.WorldRotation;
			var currentVel = Body.Velocity;

			var posError = NetPosition - currentPos;
			
			if ( posError.Length > 200f )
			{
				PhysicalCar.WorldPosition = NetPosition;
				PhysicalCar.WorldRotation = NetRotation;
				Body.Velocity = NetVelocity;
				Body.AngularVelocity = Vector3.Zero;
			}
			else
			{
				float pPosition = SoftSyncPPos;
				float dPosition = SoftSyncDPos;
				var force = (posError * pPosition) - (currentVel * dPosition);

				float maxForce = SoftSyncMaxForce;
				if ( force.Length > maxForce )
				{
					force = force.Normal * maxForce;
				}

				Body.ApplyForce( force * Body.PhysicsBody.Mass );
			}

			// Torque
			float pRotation = SoftSyncPRot;
			float dRotation = SoftSyncDRot;
			Vector3 torque = Vector3.Zero;
			torque += Vector3.Cross( currentRot.Forward, NetRotation.Forward );
			torque += Vector3.Cross( currentRot.Up, NetRotation.Up );
			torque += Vector3.Cross( currentRot.Right, NetRotation.Right );
			torque *= pRotation;
			torque -= Body.AngularVelocity * dRotation;
			
			float maxTorque = SoftSyncMaxTorque;
			if ( torque.Length > maxTorque )
			{
				torque = torque.Normal * maxTorque;
			}

			Body.ApplyTorque( torque * Body.PhysicsBody.Mass );

			// Перемещаем сам контроллер для звуков и партиклов
			WorldPosition = currentPos;
			WorldRotation = currentRot;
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
