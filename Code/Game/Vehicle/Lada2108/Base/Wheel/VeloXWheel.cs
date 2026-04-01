using Sandbox;
using Sandbox.Utility;
using System;

namespace Lada2108;

// Подвеска StepPhys/TraceWheel — как cars/Base/Wheel/VeloXWheel.cs. UpdateVisuals в OnUpdate — как cars.

[Group( "Lada2108" )]
[Title( "Lada 2108 - Wheel" )]
public partial class Lada2108Wheel : Component
{
	/// <summary>0 = выкл. 1 = HUD + краткий лог при потере контакта. 2 = + лог FzPoint≤floor при hit. 3 = развёрнутый лог contact lost (все сэмплы, кузов, зонд вниз).</summary>
	[ConVar( "lada2108_wheel_phys_debug", Help = "0=off, 1=HUD+contact lost, 2=+Fz≤floor, 3=verbose contact lost" )]
	public static int WheelPhysDebug { get; set; }
	[Property, Group( "Suspension" )] public float Radius { get; set; } = Lada2108Tune.Wheel.RadiusMeters;
	[Property, Group( "Suspension" )] public float Width { get; set; } = Lada2108Tune.Wheel.WidthMeters;
	[Property] public float Mass { get; set; } = Lada2108Tune.Wheel.MassKg;
	[Property, Group( "Suspension" )] public float RestLength { get; set; } = Lada2108Tune.Wheel.RestLengthMeters;
	[Property, Group( "Suspension" )] public float SpringStiffness { get; set; } = Lada2108Tune.Wheel.SpringStiffness;
	[Property, Group( "Suspension" )] public float ReboundStiffness { get; set; } = Lada2108Tune.Wheel.ReboundStiffness;
	[Property, Group( "Suspension" )] public float CompressionStiffness { get; set; } = Lada2108Tune.Wheel.CompressionStiffness;
	/// <summary>См. <see cref="Lada2108Tune.Wheel.TraceExtraReachDownVelScale"/>.</summary>
	[Property, Group( "Suspension" )] public float TraceExtraReachDownVelScale { get; set; } = Lada2108Tune.Wheel.TraceExtraReachDownVelScale;
	/// <summary>См. <see cref="Lada2108Tune.Wheel.TraceExtraReachMaxMeters"/>.</summary>
	[Property, Group( "Suspension" )] public float TraceExtraReachMaxMeters { get; set; } = Lada2108Tune.Wheel.TraceExtraReachMaxMeters;
	/// <summary>См. <see cref="Lada2108Tune.Wheel.AirborneHubDroopMetersPerSecond"/>.</summary>
	[Property, Group( "Suspension" )] public float AirborneHubDroopMetersPerSecond { get; set; } = Lada2108Tune.Wheel.AirborneHubDroopMetersPerSecond;
	/// <summary>См. <see cref="Lada2108Tune.Wheel.WheelNormalForceFloorN"/>.</summary>
	[Property, Group( "Suspension" )] public float WheelNormalForceFloorN { get; set; } = Lada2108Tune.Wheel.WheelNormalForceFloorN;

	[Property, Group( "Traction" )] public TirePreset Tire { get; set; }
	[Property, Group( "Traction" )] public float SurfaceGrip { get; set; } = Lada2108Tune.Wheel.SurfaceGrip;
	[Property, Group( "Traction" )] public float SurfaceResistance { get; set; } = Lada2108Tune.Wheel.SurfaceResistance;
	public bool AutoSimulate = true;


	public float BaseInertia => Mass * (Radius * Radius); // kg·m²
	[Property] public float Inertia { get; set; } = Lada2108Tune.Wheel.InertiaOverride; // kg·m²
	[Property] public bool IsFront { get; protected set; }
	[Property] public float SteerMultiplier { get; set; }

	public float RPM { get => AngularVelocity * 60f / MathF.Tau; set => AngularVelocity = value / (60 / MathF.Tau); }

	[Sync] private Vector3 StartPos { get; set; }
	private static Rotation CylinderOffset = Rotation.FromRoll( 90 );

	[Sync] public bool IsOnGround { get; private set; }


	/// <summary>Момент привода; пишется в <see cref="WheelPowertrain.ForwardStep"/> на стороне, которая симулирует машину (владелец объекта). Без [Sync] — иначе FromHost ломает симуляцию у клиентского владельца.</summary>
	[Property] public float DriveTorque { get; set; }
	[Property] public float BrakeTorque { get; set; }

	/// <summary>Вектор силы в последнем физшаге для <see cref="Rigidbody.ApplyForceAt"/> (HUD / отладка).</summary>
	[Property, ReadOnly, Group( "Debug" )] public Vector3 DebugLastAppliedForce { get; private set; }

	// ——— подвеска / трасс (центральный сэмпл 3× ширина), см. lada2108_wheel_phys_debug ———
	[Property, ReadOnly, Group( "Debug" )] public bool DebugPhysUsedCylinder { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysTraceSpeed { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public bool DebugPhysTraceHit { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public bool DebugPhysStartedSolid { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysRayReachM { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysCurrentLengthM { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysCompressionRawM { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysCompressionUsedM { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysSpringN { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysDamperN { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysFzPointN { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysFzAfterMaxN { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public float DebugPhysDamperVelMs { get; private set; }
	[Property, ReadOnly, Group( "Debug" )] public int DebugPhysHitCount { get; private set; }

	/// <summary>
	/// Сдвиг старта луча вниз в **дюймах** в локале **кузова** (<c>vehicle.WorldTransform.PointToWorld(StartPos + … + Down*LengthOffset)</c>), как <c>LengthOffset</c> в cars <c>VeloXWheel</c>.
	/// Тюн: <see cref="Lada2108WheelTuneData.TraceHubDropMeters"/> → дюймы в <see cref="Lada2108WheelTuneData.ApplyTo"/>.
	/// </summary>
	[Property, Group( "Suspension" )] public float LengthOffset { get; set; }

	[Range( 0.95f, 1.08f )]
	public float StiffnessOffset { get; set; } = Lada2108Tune.Wheel.StiffnessOffset;

	[Property, Group( "Friction model" )] public float PeakForwardFriction { get; set; } = Lada2108Tune.Wheel.PeakForwardFriction;
	[Property, Group( "Friction model" )] public float PeakSideFriction { get; set; } = Lada2108Tune.Wheel.PeakSideFriction;

	public float Compression { get; protected set; } // meters
	/// <summary>Как <c>cars/Base/Wheel/VeloXWheel.cs</c> — сглаживание по сети.</summary>
	[Sync( SyncFlags.Interpolate )] public float LastLength { get; protected set; } // meters
	public float Fz { get; protected set; }           // N
	public float AngularVelocity { get; protected set; } // rad/s
	[Sync( SyncFlags.Interpolate )] public float RollAngle { get; protected set; }


	public Lada2108Base Vehicle { get; private set; }
	private bool _warnedMissingVehicle;

	/// <summary>Копия углов руля шасси (<c>SteerAngle</c>) в момент <see cref="UpdateVisuals"/>.</summary>
	public Angles DebugChassisSteerAngle { get; private set; }
	/// <summary>Локальный поворот ступицы от руля (только <c>Rotation.From(...)</c>, без <c>RotationToWorld</c>).</summary>
	public Rotation DebugSteerLocalRotation { get; private set; }
	/// <summary><c>TransformRotationSteer</c> = локальный руль в мировых осях (до RollAngle).</summary>
	public Rotation DebugSteerBasisRotation { get; private set; }
	/// <summary><see cref="GameObject.WorldRotation"/> ступицы после <see cref="UpdateVisuals"/>.</summary>
	public Rotation DebugHubWorldRotation { get; private set; }
	/// <summary><c>wheel_visual</c> world rot после обновления ступицы.</summary>
	public Rotation DebugWheelVisualWorldRotation { get; private set; }
	public bool DebugUpdateVisualsSkipped { get; private set; }
	/// <summary>Аргументы <see cref="Rotation.From"/> для HUD (как в velox2114 <c>VeloXWheel</c>).</summary>
	public float DebugSteerFromPitch { get; private set; }
	public float DebugSteerFromYaw { get; private set; }
	public float DebugSteerFromRoll { get; private set; }

	[Sync] public Vector3 ContactNormal { get; protected set; }
	[Sync] public Vector3 ContactPosition { get; protected set; }
	public float Caster => (Vehicle as Lada2108Chassis)?.Caster ?? 25f;

	// Как в cars/velox2114 Base/Wheel/VeloXWheel.cs (в т.ч. целочисленное 7/2 → 3).
	Rotation TransformRotationSteer => Vehicle.WorldTransform.RotationToWorld(
		Rotation.From(
			Vehicle.SteerAngle.pitch,
			(Vehicle.SteerAngle.yaw + MathF.Pow( MathF.Sin( Vehicle.SteerAngle.yaw.DegreeToRadian() ), 2 ) * 25f * Math.Sign( LocalPosition.y )) * SteerMultiplier,
			Vehicle.SteerAngle.roll * Math.Sign( LocalPosition.y ) - Vehicle.SteerAngle.yaw / 270f * Caster * SteerMultiplier + (7 / 2 - (LastLength / RestLength) * 7) * Math.Sign( LocalPosition.y ) ) );

	protected override void OnAwake()
	{
		ResolveVehicleReference();
		base.OnAwake();
		if ( Tire is null )
			Tire = TirePreset.BuiltInDefault;
		if ( StartPos.IsNearZeroLength )
			StartPos = LocalPosition;
		Inertia = BaseInertia;
	}

	protected override void OnStart()
	{
		base.OnStart();
		ResolveVehicleReference();
		if ( Vehicle is null || !Vehicle.IsValid() )
		{
			if ( !_warnedMissingVehicle )
			{
				_warnedMissingVehicle = true;
				Log.Warning( $"Lada2108Wheel '{GameObject.Name}': не найден Lada2108Base по предкам. Колесо не будет физики/руля, пока шасси не в одной иерархии с колесом (или под общим Root)." );
			}
		}

		// VeloXWheel.Smoke — инициализация дыма (partial)
		InitWheelSmoke();
	}

	/// <summary>
	/// Сначала предки (норма: колесо — потомок объекта с шасси). Иначе ищем шасси под общим <see cref="GameObject.Root"/> (колесо и кузов — соседи под одним корнем).
	/// </summary>
	private void ResolveVehicleReference()
	{
		Vehicle = Components.Get<Lada2108Base>( FindMode.EverythingInSelfAndAncestors );
		if ( Vehicle is not null && Vehicle.IsValid() )
			return;

		var root = GameObject.Root;
		if ( root.IsValid() )
			Vehicle = root.Components.Get<Lada2108Base>( FindMode.EverythingInSelfAndDescendants );
	}

	private void UpdateVisuals()
	{
		if ( Vehicle is null || !Vehicle.IsValid() )
		{
			DebugUpdateVisualsSkipped = true;
			return;
		}

		DebugUpdateVisualsSkipped = false;
		DebugChassisSteerAngle = Vehicle.SteerAngle;
		var sy = Math.Sign( LocalPosition.y );
		DebugSteerFromPitch = Vehicle.SteerAngle.pitch;
		DebugSteerFromYaw = (Vehicle.SteerAngle.yaw + MathF.Pow( MathF.Sin( Vehicle.SteerAngle.yaw.DegreeToRadian() ), 2 ) * 25f * sy) * SteerMultiplier;
		DebugSteerFromRoll = Vehicle.SteerAngle.roll * sy - Vehicle.SteerAngle.yaw / 270f * Caster * SteerMultiplier + (7 / 2 - (LastLength / RestLength) * 7) * sy;
		DebugSteerLocalRotation = Rotation.From( DebugSteerFromPitch, DebugSteerFromYaw, DebugSteerFromRoll );
		var basis = TransformRotationSteer;
		DebugSteerBasisRotation = basis;
		// После сетевого snapshot трансформ дочерних wheel_* часто сбрасывается после OnUpdate — ставим ориентацию перед кадром отрисовки.
		WorldRotation = basis.RotateAroundAxis( Vector3.Right, -RollAngle );
		LocalPosition = StartPos + Vector3.Down * LastLength.MeterToInch() + Vector3.Down * LengthOffset;
		DebugHubWorldRotation = WorldRotation;

		GameObject vis = null;
		foreach ( var ch in GameObject.Children )
		{
			if ( ch.Name == "wheel_visual" )
			{
				vis = ch;
				break;
			}
		}

		DebugWheelVisualWorldRotation = vis is not null && vis.IsValid() ? vis.WorldRotation : default;
	}

	private readonly struct WheelPhysSnapshot
	{
		internal readonly bool UsedCylinder;
		internal readonly float TraceSpeed;
		internal readonly int HitCount;
		internal readonly bool TraceHit;
		internal readonly bool StartedSolid;
		internal readonly float RayReachM;
		internal readonly float CurrentLengthM;
		internal readonly float CompressionRawM;
		internal readonly float CompressionUsedM;
		internal readonly float SpringN;
		internal readonly float DamperN;
		internal readonly float FzPointN;
		internal readonly float FzAfterMaxN;
		internal readonly float DamperVelMs;

		internal static WheelPhysSnapshot Capture( Lada2108Wheel w ) => new(
			w.DebugPhysUsedCylinder,
			w.DebugPhysTraceSpeed,
			w.DebugPhysHitCount,
			w.DebugPhysTraceHit,
			w.DebugPhysStartedSolid,
			w.DebugPhysRayReachM,
			w.DebugPhysCurrentLengthM,
			w.DebugPhysCompressionRawM,
			w.DebugPhysCompressionUsedM,
			w.DebugPhysSpringN,
			w.DebugPhysDamperN,
			w.DebugPhysFzPointN,
			w.DebugPhysFzAfterMaxN,
			w.DebugPhysDamperVelMs );

		private WheelPhysSnapshot(
			bool usedCylinder, float traceSpeed, int hitCount, bool traceHit, bool startedSolid,
			float rayReachM, float currentLengthM, float compressionRawM, float compressionUsedM,
			float springN, float damperN, float fzPointN, float fzAfterMaxN, float damperVelMs )
		{
			UsedCylinder = usedCylinder;
			TraceSpeed = traceSpeed;
			HitCount = hitCount;
			TraceHit = traceHit;
			StartedSolid = startedSolid;
			RayReachM = rayReachM;
			CurrentLengthM = currentLengthM;
			CompressionRawM = compressionRawM;
			CompressionUsedM = compressionUsedM;
			SpringN = springN;
			DamperN = damperN;
			FzPointN = fzPointN;
			FzAfterMaxN = fzAfterMaxN;
			DamperVelMs = damperVelMs;
		}

		public override string ToString() =>
			$"prevSamples={HitCount} cyl={(UsedCylinder ? 1 : 0)} spd={TraceSpeed:0} reach={RayReachM:0.###}m hit={(TraceHit ? 1 : 0)} solid={(StartedSolid ? 1 : 0)} len={CurrentLengthM:0.###} compRaw={CompressionRawM:0.###} comp={CompressionUsedM:0.###} spring={SpringN:0} damp={DamperN:0} FzPt={FzPointN:0} FzUse={FzAfterMaxN:0} dV={DamperVelMs:0}";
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
		var applied = FrictionForce + ContactNormal * Fz.MeterToInch();
		DebugLastAppliedForce = applied;
		Vehicle.Body.ApplyForceAt( ContactPosition, applied );
		FrictionForce = 0;
	}

	private float GetTraceReachMeters( Lada2108Base vehicle, in float dt )
	{
		if ( vehicle.Body is null || !vehicle.Body.IsValid() )
			return RestLength;
		float down = vehicle.Body.Velocity.Dot( vehicle.WorldRotation.Down );
		float extra = Math.Max( 0f, down ) * dt * TraceExtraReachDownVelScale;
		return RestLength + Math.Min( extra, TraceExtraReachMaxMeters );
	}

	/// <summary>
	/// Шасси всё ещё «видит» пол лучом вниз, а цилиндры колеса — нет: подставляем контакт по плоскости удара шасси (см. логи hub vs chassisRay).
	/// </summary>
	private bool TryApplyChassisGroundFallback( Lada2108Base vehicle, in float dt, bool hadGround )
	{
		if ( !vehicle.UseChassisGroundWheelFallback || !Lada2108Tune.Wheel.UseChassisGroundWheelFallback )
			return false;
		if ( !vehicle.ChassisGroundProbeValid )
			return false;

		Vector3 n = vehicle.ChassisGroundProbeNormal;
		if ( n.Dot( Vector3.Up ) < Lada2108Tune.Wheel.ChassisFallbackMinNormalUpDot )
			return false;

		Vector3 hub = vehicle.WorldTransform.PointToWorld( StartPos + Vector3.Down * LengthOffset );
		Vector3 p = vehicle.ChassisGroundProbeSurfacePoint;
		float sepIn = (hub - p).Dot( n );

		float minShallow = Lada2108Tune.Wheel.ChassisFallbackMinPenetrationInches;
		float minDeep = Lada2108Tune.Wheel.ChassisFallbackDeepPenetrationInches;
		if ( hadGround )
		{
			if ( sepIn >= -minShallow )
				return false;
		}
		else
		{
			if ( sepIn >= -minDeep )
				return false;
			if ( vehicle.ChassisGroundProbeDistanceM > Lada2108Tune.Wheel.ChassisFallbackMaxProbeDistMetersWithoutHadGround )
				return false;
		}

		float penM = (-sepIn).InchToMeter();
		penM = Math.Min( penM, RestLength * 3f );

		float massKg = vehicle.Mass;
		if ( vehicle.Body is not null && vehicle.Body.IsValid() && vehicle.Body.PhysicsBody is not null && vehicle.Body.PhysicsBody.IsValid() && vehicle.Body.PhysicsBody.Mass > 1f )
			massKg = vehicle.Body.PhysicsBody.Mass;

		float refKg = Lada2108Tune.Wheel.ChassisFallbackMassReferenceKg;
		float massRatio = Math.Clamp( massKg / refKg, 0.35f, 12f );
		float springMassScale = MathF.Pow( massRatio, Lada2108Tune.Wheel.ChassisFallbackSpringMassScalePower );

		float compression = Math.Clamp( penM, 0f, RestLength * 2f );
		float currentLength = Math.Max( 0.0001f, RestLength - compression );
		float springForce = (SpringStiffness * StiffnessOffset) * compression * (1f + 2f * compression / RestLength );
		float damperVelocity = (LastLength - currentLength) / dt;
		float damperForce = damperVelocity > 0 ? damperVelocity * ReboundStiffness : damperVelocity * CompressionStiffness;
		float fz = (springForce + damperForce) * springMassScale;
		fz = Math.Max( WheelNormalForceFloorN, fz );
		float minFromWeight = massKg * 9.81f * Lada2108Tune.Wheel.ChassisFallbackMinSupportFractionOfWeight;
		fz = Math.Max( fz, minFromWeight );
		float maxFz = Lada2108Tune.Wheel.ChassisFallbackMaxFzNAtReferenceMass * massRatio;
		fz = Math.Min( fz, maxFz );

		IsOnGround = true;
		Fz = fz;
		Compression = compression;
		ContactNormal = n;
		ContactPosition = hub;
		LastLength = currentLength;

		UpdateHitVariables();
		UpdateFriction( dt );
		return true;
	}

	internal void StepPhys( Lada2108Base vehicle, in float dt )
	{
		var dbg = WheelPhysDebug > 0;
		var hadGround = IsOnGround;
		var snapStart = dbg ? WheelPhysSnapshot.Capture( this ) : default;

		float traceReachM = GetTraceReachMeters( vehicle, dt );

		const int numSamples = 3;
		float halfWidth = Width.MeterToInch() * 0.5f;

		int hitCount = 0;
		WheelTraceData wheelTraceData = new();
		for ( int i = 0; i < numSamples; i++ )
		{
			float t = (float)i / (numSamples - 1);
			float offset = MathX.Lerp( -halfWidth, halfWidth, t );
			Vector3 start = vehicle.WorldTransform.PointToWorld( StartPos + Vector3.Right * offset + Vector3.Down * LengthOffset );
			Vector3 end = start + vehicle.WorldRotation.Down * traceReachM.MeterToInch();
			if ( TraceWheel( vehicle, ref wheelTraceData, start, end, Width.MeterToInch() / numSamples, dt, dbg && i == 1, traceReachM, useCylinderPath: hadGround && vehicle.TotalSpeed < 550 ) )
				hitCount++;
		}

		if ( dbg )
			DebugPhysHitCount = hitCount;

		if ( hitCount > 0 )
		{

			IsOnGround = true;

			Fz = wheelTraceData.Force / hitCount;
			Compression = wheelTraceData.Compression / hitCount;
			ContactNormal = (wheelTraceData.ContactNormal / hitCount).Normal;
			ContactPosition = wheelTraceData.ContactPosition / hitCount;
			LastLength = RestLength - Compression;

			UpdateHitVariables();
			UpdateFriction( dt );
		}
		else
		{
			if ( TryApplyChassisGroundFallback( vehicle, dt, hadGround ) )
			{
				if ( dbg )
					DebugPhysHitCount = 1;
			}
			else
			{
				IsOnGround = false;
				Compression = 0f;
				Fz = 0f;
				ContactNormal = Vector3.Up;
				ContactPosition = WorldPosition;
				LastLength = Math.Min( RestLength, LastLength + AirborneHubDroopMetersPerSecond * dt );

				UpdateHitVariables();
				UpdateFriction( dt );

				if ( dbg && hadGround )
				{
					if ( WheelPhysDebug >= 3 )
						LogContactLostVerbose( vehicle, dt, traceReachM, snapStart, hadGround );
					else
						Log.Warning( $"[Lada2108Wheel] contact lost '{GameObject.Name}' | {snapStart}" );
				}
			}
		}

	}

	/// <summary>Пер-трасса геометрии колеса (без пружины). <paramref name="useCylinderPath"/> = как в начале <see cref="StepPhys"/> (цилиндр vs луч).</summary>
	private void RunWheelGeometryTrace( Lada2108Base vehicle, Vector3 start, Vector3 end, float width, bool useCylinderPath, out SceneTraceResult trace, out bool usedCylinder )
	{
		usedCylinder = useCylinderPath;
		if ( useCylinderPath )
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
	}

	private void LogContactLostVerbose( Lada2108Base vehicle, in float dt, float traceReachM, WheelPhysSnapshot snapStart, bool hadGroundBeforeStep )
	{
		bool replayCylinder = hadGroundBeforeStep && vehicle.TotalSpeed < 550;
		var sb = new System.Text.StringBuilder( 896 );
		sb.Append( "[Lada2108Wheel] contact lost verbose '" ).Append( GameObject.Name ).Append( "' | prev=" ).Append( snapStart.ToString() );

		sb.Append( " | dt=" ).Append( dt.ToString( "0.####" ) );
		sb.Append( " traceReachM=" ).Append( traceReachM.ToString( "0.###" ) );
		sb.Append( " RestLength=" ).Append( RestLength.ToString( "0.###" ) );
		sb.Append( " LastLength=" ).Append( LastLength.ToString( "0.###" ) );

		Vector3 v = default;
		Vector3 angVel = default;
		if ( vehicle.Body is not null && vehicle.Body.IsValid() )
		{
			v = vehicle.Body.Velocity;
			angVel = vehicle.Body.AngularVelocity;
		}

		sb.Append( " vel=" ).Append( v.ToString() );
		sb.Append( " velDotWorldDown=" ).Append( v.Dot( Vector3.Down ).ToString( "0.##" ) );
		sb.Append( " velDotBodyDown=" ).Append( v.Dot( vehicle.WorldRotation.Down ).ToString( "0.##" ) );
		sb.Append( " totalSpd=" ).Append( vehicle.TotalSpeed.ToString( "0.##" ) );
		sb.Append( " angVel=" ).Append( angVel.ToString() );

		var vehAngles = vehicle.WorldRotation.Angles();
		sb.Append( " vehPitch=" ).Append( vehAngles.pitch.ToString( "0.##" ) );
		sb.Append( " vehYaw=" ).Append( vehAngles.yaw.ToString( "0.##" ) );
		sb.Append( " vehRoll=" ).Append( vehAngles.roll.ToString( "0.##" ) );

		Vector3 bodyDown = vehicle.WorldRotation.Down;
		float bodyDnDotWorldDn = bodyDown.Dot( Vector3.Down );
		sb.Append( " bodyDnDotWorldDn=" ).Append( bodyDnDotWorldDn.ToString( "0.####" ) );
		float cosClamped = Math.Clamp( bodyDnDotWorldDn, -1f, 1f );
		sb.Append( " bodyTiltFromWorldDeg=" ).Append( MathX.RadianToDegree( MathF.Acos( cosClamped ) ).ToString( "0.##" ) );

		sb.Append( " vehPos=" ).Append( vehicle.WorldPosition.ToString() );

		Vector3 hubCenter = vehicle.WorldTransform.PointToWorld( StartPos + Vector3.Down * LengthOffset );
		sb.Append( " hubPos=" ).Append( hubCenter.ToString() );
		float hubVehHorizIn = (hubCenter - vehicle.WorldPosition).WithZ( 0 ).Length;
		sb.Append( " hubVehHorizM=" ).Append( hubVehHorizIn.InchToMeter().ToString( "0.###" ) );
		sb.Append( " hubVehDeltaZIn=" ).Append( (hubCenter.z - vehicle.WorldPosition.z).ToString( "0.##" ) );
		sb.Append( " replayCyl=" ).Append( replayCylinder ? "1" : "0" );

		var hubWorldDownEnd = hubCenter + Vector3.Down * traceReachM.MeterToInch();
		var hubWorldDn = Scene.Trace
			.Ray( hubCenter, hubWorldDownEnd )
			.UseHitPosition( false )
			.IgnoreGameObjectHierarchy( Vehicle.GameObject )
			.WithCollisionRules( Vehicle.GameObject.Tags )
			.Run();
		sb.Append( " hubRayWorldDn_hit=" ).Append( hubWorldDn.Hit ? "1" : "0" );
		if ( hubWorldDn.Hit )
			sb.Append( " hubRayWorldDnDistM=" ).Append( hubWorldDn.Distance.InchToMeter().ToString( "0.###" ) );
		if ( hubWorldDn.StartedSolid )
			sb.Append( " hubRayWorldDnSolid=1" );

		Vector3 hubBodyDownEnd = hubCenter + bodyDown * traceReachM.MeterToInch();
		var hubBodyDn = Scene.Trace
			.Ray( hubCenter, hubBodyDownEnd )
			.UseHitPosition( false )
			.IgnoreGameObjectHierarchy( Vehicle.GameObject )
			.WithCollisionRules( Vehicle.GameObject.Tags )
			.Run();
		sb.Append( " hubRayBodyDn_hit=" ).Append( hubBodyDn.Hit ? "1" : "0" );
		if ( hubBodyDn.Hit )
			sb.Append( " hubRayBodyDnDistM=" ).Append( hubBodyDn.Distance.InchToMeter().ToString( "0.###" ) );

		const float probeM = 4f;
		var probeEnd = vehicle.WorldPosition + Vector3.Down * probeM.MeterToInch();
		var probe = Scene.Trace
			.Ray( vehicle.WorldPosition, probeEnd )
			.UseHitPosition( false )
			.IgnoreGameObjectHierarchy( Vehicle.GameObject )
			.WithCollisionRules( Vehicle.GameObject.Tags )
			.Run();
		sb.Append( " chassisRay" ).Append( probeM.ToString( "0.#" ) ).Append( "m_hit=" ).Append( probe.Hit ? "1" : "0" );
		if ( probe.Hit )
			sb.Append( " chassisRayDistM=" ).Append( probe.Distance.InchToMeter().ToString( "0.###" ) );
		if ( probe.StartedSolid )
			sb.Append( " chassisRayStartedSolid=1" );

		var hubLongEnd = hubCenter + Vector3.Down * probeM.MeterToInch();
		var hubLong = Scene.Trace
			.Ray( hubCenter, hubLongEnd )
			.UseHitPosition( false )
			.IgnoreGameObjectHierarchy( Vehicle.GameObject )
			.WithCollisionRules( Vehicle.GameObject.Tags )
			.Run();
		sb.Append( " hubRayWorldDn" ).Append( probeM.ToString( "0.#" ) ).Append( "m_hit=" ).Append( hubLong.Hit ? "1" : "0" );
		if ( hubLong.Hit )
			sb.Append( " hubLongDistM=" ).Append( hubLong.Distance.InchToMeter().ToString( "0.###" ) );
		if ( hubLong.StartedSolid )
			sb.Append( " hubLongStartedSolid=1" );

		const int numSamples = 3;
		float halfWidth = Width.MeterToInch() * 0.5f;
		for ( int i = 0; i < numSamples; i++ )
		{
			float t = (float)i / (numSamples - 1);
			float offset = MathX.Lerp( -halfWidth, halfWidth, t );
			Vector3 start = vehicle.WorldTransform.PointToWorld( StartPos + Vector3.Right * offset + Vector3.Down * LengthOffset );
			Vector3 end = start + vehicle.WorldRotation.Down * traceReachM.MeterToInch();
			RunWheelGeometryTrace( vehicle, start, end, Width.MeterToInch() / numSamples, replayCylinder, out var tr, out var cyl );
			float distM = tr.Hit ? tr.Distance.InchToMeter() : -1f;
			sb.Append( " | s" ).Append( i ).Append( ":hit=" ).Append( tr.Hit ? "1" : "0" );
			sb.Append( " solid=" ).Append( tr.StartedSolid ? "1" : "0" );
			sb.Append( " cyl=" ).Append( cyl ? "1" : "0" );
			if ( tr.Hit )
				sb.Append( " distM=" ).Append( distM.ToString( "0.###" ) );
			if ( tr.Hit && tr.GameObject.IsValid() )
				sb.Append( " hitObj=" ).Append( tr.GameObject.Name );
		}

		Log.Warning( sb.ToString() );
	}


	// Трасса и силы — как cars/Base/Wheel/VeloXWheel.cs (последний bool только для lada2108_wheel_phys_debug).
	private bool TraceWheel( Lada2108Base vehicle, ref WheelTraceData wheelTraceData, Vector3 start, Vector3 end, float width, in float dt, bool recordCenterSample, float traceReachMeters, bool useCylinderPath )
	{
		RunWheelGeometryTrace( vehicle, start, end, width, useCylinderPath, out var trace, out var usedCylinderForCenter );

		if ( recordCenterSample && WheelPhysDebug > 0 )
		{
			DebugPhysUsedCylinder = usedCylinderForCenter;
			DebugPhysTraceSpeed = vehicle.TotalSpeed;
			DebugPhysRayReachM = traceReachMeters;
			DebugPhysTraceHit = trace.Hit;
			DebugPhysStartedSolid = trace.StartedSolid;
			if ( !trace.Hit )
			{
				DebugPhysCurrentLengthM = 0f;
				DebugPhysCompressionRawM = 0f;
				DebugPhysCompressionUsedM = 0f;
				DebugPhysSpringN = 0f;
				DebugPhysDamperN = 0f;
				DebugPhysFzPointN = 0f;
				DebugPhysFzAfterMaxN = 0f;
				DebugPhysDamperVelMs = 0f;
			}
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

			// Damping
			float damperVelocity = (LastLength - currentLength) / dt;
			float damperForce = damperVelocity > 0 ? damperVelocity * ReboundStiffness : damperVelocity * CompressionStiffness;

			float FzPoint = springForce + damperForce;

			if ( recordCenterSample && WheelPhysDebug > 0 )
			{
				var compressionRaw = RestLength - currentLength;
				DebugPhysCurrentLengthM = currentLength;
				DebugPhysCompressionRawM = compressionRaw;
				DebugPhysCompressionUsedM = compression;
				DebugPhysSpringN = springForce;
				DebugPhysDamperN = damperForce;
				DebugPhysFzPointN = FzPoint;
				DebugPhysFzAfterMaxN = Math.Max( WheelNormalForceFloorN, FzPoint );
				DebugPhysDamperVelMs = damperVelocity;
			}

			if ( recordCenterSample && WheelPhysDebug >= 2 && FzPoint <= WheelNormalForceFloorN )
			{
				var rawComp = RestLength - currentLength;
				Log.Warning( $"[Lada2108Wheel] FzPoint<=floor '{GameObject.Name}' cyl={(useCylinderPath ? 1 : 0)} spd={vehicle.TotalSpeed:0} len={currentLength:0.###} rawComp={rawComp:0.###} comp={compression:0.###} spring={springForce:0} damp={damperForce:0} FzPt={FzPoint:0} floor={WheelNormalForceFloorN:0}" );
			}

			wheelTraceData.ContactNormal += contactNormal;
			wheelTraceData.ContactPosition += contactPos;
			wheelTraceData.Compression += compression;
			wheelTraceData.Force += Math.Max( WheelNormalForceFloorN, FzPoint );

			return true;
		}

		return false;
	}


	public void DoPhysics( in float dt )
	{
		if ( Vehicle is null || !Vehicle.IsValid() )
			return;
		if ( AutoSimulate )
			StepPhys( Vehicle, dt );
		StepRotation( Vehicle, dt );
	}

	private void StepRotation( Lada2108Base vehicle, in float dt )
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
