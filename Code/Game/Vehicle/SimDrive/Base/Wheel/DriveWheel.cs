using Sandbox;
using Sandbox.Utility;
using System;

namespace SimDrive;

[Group( "VehicleSim" )]
[Title( "Wheel" )]
public partial class DriveWheel : Component
{
	[Property, Group( "Suspension" )] public float Radius { get; set; } = 0.35f;
	[Property, Group( "Suspension" )] public float Width { get; set; } = 0.1f;
	[Property] public float Mass { get; set; } = 5;
	[Property, Group( "Suspension" )] float RestLength { get; set; } = 0.22f;
	[Property, Group( "Suspension" )] public float SpringStiffness { get; set; } = 20000.0f;
	[Property, Group( "Suspension" )] float ReboundStiffness { get; set; } = 2200;
	[Property, Group( "Suspension" )] float CompressionStiffness { get; set; } = 2400;

	[Property, Group( "Traction" )] public TireFrictionCurve Tire { get; set; } = TireFrictionCurve.Default;
	[Property, Group( "Traction" )] public float SurfaceGrip { get; set; } = 1f;
	[Property, Group( "Traction" )] public float SurfaceResistance { get; set; } = 0.05f;
	public bool AutoSimulate = true;


	public float BaseInertia => Mass * (Radius * Radius); // kg·m²
	[Property] public float Inertia { get; set; } = 1.5f; // kg·m²
	[Property] public bool IsFront { get; set; }
	[Property] public float SteerMultiplier { get; set; }

	/// <summary> Optional sphere collider on this wheel node (compound with body Rigidbody). </summary>
	[Property] public bool CompoundWheelCollider { get; set; } = true;

	public float RPM { get => AngularVelocity * 60f / MathF.Tau; set => AngularVelocity = value / (60 / MathF.Tau); }

	[Sync] private Vector3 StartPos { get; set; }
	private static Rotation CylinderOffset = Rotation.FromRoll( 90 );

	[Sync] public bool IsOnGround { get; private set; }


	[Property] public float DriveTorque { get; set; }
	[Property] public float BrakeTorque { get; set; }
	public float LengthOffset { get; set; }

	[Range( 0.95f, 1.08f )]
	public float StiffnessOffset { get; set; } = 1;

	public float Compression { get; protected set; } // meters
	[Sync( SyncFlags.Interpolate )] public float LastLength { get; protected set; } // meters
	public float Fz { get; protected set; }           // N
	public float AngularVelocity { get; protected set; } // rad/s
	[Sync( SyncFlags.Interpolate )] public float RollAngle { get; protected set; }


	public DriveChassisBase Vehicle { get; private set; }
	[Sync] public Vector3 ContactNormal { get; protected set; }
	[Sync] public Vector3 ContactPosition { get; protected set; }
	public float Caster => (Vehicle as DriveCarController)?.Caster ?? 25f;


	//private static float Cubic( float t ) => (MathF.Pow( 1 - t, 3 ) * 0.03f) + (3 * MathF.Pow( 1 - t, 2 ) * t * 1.5f) + (3 * (1 - t) * MathF.Pow( t, 2 ) * 0.1f) + (MathF.Pow( t, 3 ) * -0.3f);
	//private static float EvaluateSAT( float slip ) => Cubic( MathF.Abs( slip ) / 90 ) * MathF.Sign( slip );
	//private float SATSlip => MathF.Acos( Math.Clamp( LateralSlip, -1, 1 ) ).RadianToDegree() - 90;
	Rotation TransformRotationSteer
	{
		get
		{
			var side = LocalPosition.y >= 0f ? 1f : -1f;
			var ack = MathF.Pow( MathF.Sin( Vehicle.SteerAngle.yaw.DegreeToRadian() ), 2 ) * 25f * side;
			var yaw = (Vehicle.SteerAngle.yaw + ack) * SteerMultiplier;
			var rollSusp = 3.5f - (LastLength / RestLength) * 7f;
			var roll = Vehicle.SteerAngle.roll * side - Vehicle.SteerAngle.yaw / 270f * Caster * SteerMultiplier + rollSusp * side;
			return Vehicle.WorldTransform.RotationToWorld( Rotation.From( Vehicle.SteerAngle.pitch, yaw, roll ) );
		}
	}

	protected override void OnAwake()
	{
		Vehicle = Components.Get<DriveChassisBase>( FindMode.EverythingInSelfAndAncestors );
		base.OnAwake();
		if ( StartPos.IsNearZeroLength )
			StartPos = LocalPosition;
		Inertia = BaseInertia;
	}

	private void UpdateVisuals()
	{
		WorldRotation = TransformRotationSteer.RotateAroundAxis( Vector3.Right, -RollAngle );
		LocalPosition = StartPos + Vector3.Down * LastLength.MeterToInch() + Vector3.Down * LengthOffset;
	}

	private struct WheelTraceData
	{
		internal Vector3 ContactNormal;
		internal Vector3 ContactPosition;
		internal float Compression;
		internal float Force;
	}
	public void UpdateForce()
	{
		Vehicle.Body.ApplyForceAt( ContactPosition, FrictionForce + ContactNormal * Fz.MeterToInch() );
		FrictionForce = 0;
	}

	internal void StepPhys( DriveChassisBase vehicle, in float dt )
	{

		const int numSamples = 3;
		float halfWidth = Width.MeterToInch() * 0.5f;

		int hitCount = 0;
		WheelTraceData wheelTraceData = new();
		for ( int i = 0; i < numSamples; i++ )
		{
			float t = (float)i / (numSamples - 1);
			float offset = MathX.Lerp( -halfWidth, halfWidth, t );
			Vector3 start = vehicle.WorldTransform.PointToWorld( StartPos + Vector3.Right * offset + Vector3.Down * LengthOffset );
			Vector3 end = start + vehicle.WorldRotation.Down * RestLength.MeterToInch();
			if ( TraceWheel( vehicle, ref wheelTraceData, start, end, Width.MeterToInch() / numSamples, dt ) )
				hitCount++;
		}


		if ( hitCount > 0 )
		{

			IsOnGround = true;

			Fz = Math.Max( wheelTraceData.Force / hitCount, 0 );
			Compression = wheelTraceData.Compression / hitCount;
			ContactNormal = (wheelTraceData.ContactNormal / hitCount).Normal;
			ContactPosition = wheelTraceData.ContactPosition / hitCount;
			LastLength = RestLength - Compression;

			UpdateHitVariables();
			UpdateFriction( dt );
		}
		else
		{
			IsOnGround = false;
			Compression = 0f;
			Fz = 0f;
			ContactNormal = Vector3.Up;
			ContactPosition = WorldPosition;
			LastLength = RestLength;

			UpdateHitVariables();
			UpdateFriction( dt );
		}

	}


	private bool TraceWheel( DriveChassisBase vehicle, ref WheelTraceData wheelTraceData, Vector3 start, Vector3 end, float width, in float dt )
	{
		SceneTraceResult trace;
		if ( IsOnGround && vehicle.TotalSpeed < 550 )
		{
			trace = Scene.Trace
						   .FromTo( start, end )
						   .Cylinder( width, Radius.MeterToInch() )
						   .Rotated( TransformRotationSteer * CylinderOffset )
						   .UseHitPosition( false )
						   .IgnoreGameObjectHierarchy( Vehicle.GameObject )
						   .WithCollisionRules( Vehicle.GameObject.Tags )
						   .Run();

			if ( trace.StartedSolid )
			{
				trace = Scene.Trace
								.FromTo( start, end + Vehicle.WorldRotation.Down * Radius.MeterToInch() )
								.UseHitPosition( false )
								.IgnoreGameObjectHierarchy( Vehicle.GameObject )
								.WithCollisionRules( Vehicle.GameObject.Tags )
								.Run();
				trace.EndPosition += Vehicle.WorldRotation.Up * Math.Min( Radius.MeterToInch(), trace.Distance );
			}
		}
		else
		{
			trace = Scene.Trace
						  .FromTo( start, end + Vehicle.WorldRotation.Down * Radius.MeterToInch() )
						  .UseHitPosition( false )
						  .IgnoreGameObjectHierarchy( Vehicle.GameObject )
						  .WithCollisionRules( Vehicle.GameObject.Tags )
						  .Run();
			trace.EndPosition += Vehicle.WorldRotation.Up * Math.Min( Radius.MeterToInch(), trace.Distance );
		}

		//DebugOverlay.Trace( trace, overlay: true );
		if ( trace.Hit )
		{

			Vector3 contactPos = trace.EndPosition;
			Vector3 contactNormal = trace.Normal;
			float currentLength = trace.Distance.InchToMeter();
			float compression = (RestLength - currentLength).Clamp( -RestLength, RestLength );

			// Nonlinear spring
			float springForce = (SpringStiffness * StiffnessOffset) * compression * (1f + 2f * compression / RestLength);

			// Bump stop near full compression (hard landings / bottom-out)
			const float bumpTravelStart = 0.82f;
			float springStiff = SpringStiffness * StiffnessOffset;
			if ( compression > RestLength * bumpTravelStart )
			{
				float travelRemain = RestLength * (1f - bumpTravelStart);
				float over = (compression - RestLength * bumpTravelStart) / Math.Max( 1e-6f, travelRemain );
				springForce += over * over * springStiff * 5f;
			}

			// Damping
			float damperVelocity = (LastLength - currentLength) / dt;
			float damperForce = damperVelocity > 0 ? damperVelocity * ReboundStiffness : damperVelocity * CompressionStiffness;

			// Rebound damping must not cancel all upward load while the tire is still compressed (avoids one-frame zero Fz / tunneling)
			if ( compression > 1e-5f && springForce > 0f )
				damperForce = Math.Max( damperForce, -springForce * 3f );

			float FzPoint = springForce + damperForce;
			FzPoint = Math.Max( 0f, FzPoint );
			if ( compression > 1e-4f )
				FzPoint = Math.Max( FzPoint, springStiff * Math.Min( compression, RestLength * 0.5f ) * 0.06f );

			wheelTraceData.ContactNormal += contactNormal;
			wheelTraceData.ContactPosition += contactPos;
			wheelTraceData.Compression += compression;
			wheelTraceData.Force += FzPoint;

			return true;
		}

		return false;
	}


	public void DoPhysics( in float dt )
	{
		if ( AutoSimulate )
			StepPhys( Vehicle, dt );
		StepRotation( Vehicle, dt );
	}

	private void StepRotation( DriveChassisBase vehicle, in float dt )
	{
		RollAngle += MathX.RadianToDegree( AngularVelocity ) * dt;
		RollAngle = (RollAngle % 360f + 360f) % 360f;
	}

	protected override void OnFixedUpdate()
	{

		UpdateSmoke();
	}
	protected override void OnUpdate()
	{
		UpdateVisuals();
		UpdateSkid();
	}
}
