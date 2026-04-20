using Sandbox;
using Sandbox.Utility;
using System;

namespace VeloxNeo;

// РџРѕРґРІРµСЃРєР° StepPhys / TraceWheel вЂ” РєР°Рє meteorlab.gt Base/Wheel/VeloXWheel.cs (С†РёР»РёРЅРґСЂ, РїСЂРѕРµРєС†РёСЏ РґР»РёРЅС‹, СЃР¶Р°С‚РёРµ 0вЂ¦RestLength, РґРµРјРїС„РµСЂ Сѓ РєРѕРЅС†Р° С…РѕРґР°, Ackermann *15).
// РЎРѕС…СЂР°РЅРµРЅРѕ: VeloxNeoBase, ResolveVehicleReference, VeloxNeo_wheel_phys_debug, DebugLastAppliedForce, HUD-РїРѕР»СЏ UpdateVisuals.

[Group( "VeloxNeo" )]
[Title( "Lada 2108 - Wheel" )]
public partial class VeloxNeoWheel : Component
{
	/// <summary>0 = РІС‹РєР». 1 = HUD + РєСЂР°С‚РєРёР№ Р»РѕРі РїСЂРё РїРѕС‚РµСЂРµ РєРѕРЅС‚Р°РєС‚Р°. 2 = + Р»РѕРі FzPointв‰¤0 РїСЂРё hit. 3 = СЂР°Р·РІС‘СЂРЅСѓС‚С‹Р№ Р»РѕРі contact lost (РІСЃРµ СЃСЌРјРїР»С‹, РєСѓР·РѕРІ, Р·РѕРЅРґ РІРЅРёР·).</summary>
	[ConVar( "VeloxNeo_wheel_phys_debug", Help = "0=off, 1=HUD+contact lost, 2=+Fzв‰¤0 on hit, 3=verbose contact lost" )]
	public static int WheelPhysDebug { get; set; }
	[Property, Group( "Suspension" ), Sync] public float Radius { get; set; } = VeloxNeoTune.Wheel.RadiusMeters;
	[Property, Group( "Suspension" ), Sync] public float Width { get; set; } = VeloxNeoTune.Wheel.WidthMeters;
	[Property] public float Mass { get; set; } = VeloxNeoTune.Wheel.MassKg;
	[Property, Group( "Suspension" ), Sync] public float RestLength { get; set; } = VeloxNeoTune.Wheel.RestLengthMeters;
	[Property, Group( "Suspension" )] public float SpringStiffness { get; set; } = VeloxNeoTune.Wheel.SpringStiffness;
	[Property, Group( "Suspension" )] public float ReboundStiffness { get; set; } = VeloxNeoTune.Wheel.ReboundStiffness;
	[Property, Group( "Suspension" )] public float CompressionStiffness { get; set; } = VeloxNeoTune.Wheel.CompressionStiffness;

	[Property, Group( "Traction" )] public TirePreset Tire { get; set; }
	[Property, Group( "Traction" )] public float SurfaceGrip { get; set; } = VeloxNeoTune.Wheel.SurfaceGrip;
	[Property, Group( "Traction" )] public float SurfaceResistance { get; set; } = VeloxNeoTune.Wheel.SurfaceResistance;
	public bool AutoSimulate = true;


	public float BaseInertia => Mass * (Radius * Radius); // kgВ·mВІ
	[Property] public float Inertia { get; set; } = VeloxNeoTune.Wheel.InertiaOverride; // kgВ·mВІ
	[Property] public bool IsFront { get; protected set; }
	[Property] public float SteerMultiplier { get; set; }

	public float RPM { get => AngularVelocity * 60f / MathF.Tau; set => AngularVelocity = value / (60 / MathF.Tau); }

	[Sync] private Vector3 StartPos { get; set; }
	private static Rotation CylinderOffset = Rotation.FromRoll( 90 );

	[Sync] public bool IsOnGround { get; private set; }


	/// <summary>РњРѕРјРµРЅС‚ РїСЂРёРІРѕРґР°; РїРёС€РµС‚СЃСЏ РІ <see cref="WheelPowertrain.ForwardStep"/> РЅР° СЃС‚РѕСЂРѕРЅРµ, РєРѕС‚РѕСЂР°СЏ СЃРёРјСѓР»РёСЂСѓРµС‚ РјР°С€РёРЅСѓ (РІР»Р°РґРµР»РµС† РѕР±СЉРµРєС‚Р°). Р‘РµР· [Sync] вЂ” РёРЅР°С‡Рµ FromHost Р»РѕРјР°РµС‚ СЃРёРјСѓР»СЏС†РёСЋ Сѓ РєР»РёРµРЅС‚СЃРєРѕРіРѕ РІР»Р°РґРµР»СЊС†Р°.</summary>
	[Property] public float DriveTorque { get; set; }
	[Property] public float BrakeTorque { get; set; }

	/// <summary>Р’РµРєС‚РѕСЂ СЃРёР»С‹ РІ РїРѕСЃР»РµРґРЅРµРј С„РёР·С€Р°РіРµ РґР»СЏ <see cref="Rigidbody.ApplyForceAt"/> (HUD / РѕС‚Р»Р°РґРєР°).</summary>
	[Property, ReadOnly, Group( "Debug" )] public Vector3 DebugLastAppliedForce { get; private set; }

	// вЂ”вЂ”вЂ” РїРѕРґРІРµСЃРєР° / С‚СЂР°СЃСЃ (С†РµРЅС‚СЂР°Р»СЊРЅС‹Р№ СЃСЌРјРїР» 3Г— С€РёСЂРёРЅР°), СЃРј. VeloxNeo_wheel_phys_debug вЂ”вЂ”вЂ”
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
	/// РЎРґРІРёРі СЃС‚Р°СЂС‚Р° Р»СѓС‡Р° РІРЅРёР· РІ **РґСЋР№РјР°С…** РІ Р»РѕРєР°Р»Рµ **РєСѓР·РѕРІР°** (<c>vehicle.WorldTransform.PointToWorld(StartPos + вЂ¦ + Down*LengthOffset)</c>), РєР°Рє <c>LengthOffset</c> РІ cars <c>VeloXWheel</c>.
	/// РўСЋРЅ: <see cref="VeloxNeoWheelTuneData.TraceHubDropMeters"/> в†’ РґСЋР№РјС‹ РІ <see cref="VeloxNeoWheelTuneData.ApplyTo"/>.
	/// </summary>
	[Property, Group( "Suspension" ), Sync] public float LengthOffset { get; set; }

	[Range( 0.95f, 1.08f )]
	public float StiffnessOffset { get; set; } = VeloxNeoTune.Wheel.StiffnessOffset;

	[Property, Group( "Friction model" )] public float PeakForwardFriction { get; set; } = VeloxNeoTune.Wheel.PeakForwardFriction;
	[Property, Group( "Friction model" )] public float PeakSideFriction { get; set; } = VeloxNeoTune.Wheel.PeakSideFriction;

	private float _compression;
	public float Compression => _compression;

	[Sync( SyncFlags.Interpolate )] public float LastLength { get; protected set; } // meters
	public float Fz { get; protected set; }           // N
	public float AngularVelocity { get; protected set; } // rad/s
	[Sync( SyncFlags.Interpolate )] public float RollAngle { get; protected set; }


	public VeloxNeoBase Vehicle { get; set; }
	private bool _warnedMissingVehicle;

	/// <summary>РљРѕРїРёСЏ СѓРіР»РѕРІ СЂСѓР»СЏ С€Р°СЃСЃРё (<c>SteerAngle</c>) РІ РјРѕРјРµРЅС‚ <see cref="UpdateVisuals"/>.</summary>
	public Angles DebugChassisSteerAngle { get; private set; }
	/// <summary>Р›РѕРєР°Р»СЊРЅС‹Р№ РїРѕРІРѕСЂРѕС‚ СЃС‚СѓРїРёС†С‹ РѕС‚ СЂСѓР»СЏ (С‚РѕР»СЊРєРѕ <c>Rotation.From(...)</c>, Р±РµР· <c>RotationToWorld</c>).</summary>
	public Rotation DebugSteerLocalRotation { get; private set; }
	/// <summary><c>TransformRotationSteer</c> = Р»РѕРєР°Р»СЊРЅС‹Р№ СЂСѓР»СЊ РІ РјРёСЂРѕРІС‹С… РѕСЃСЏС… (РґРѕ RollAngle).</summary>
	public Rotation DebugSteerBasisRotation { get; private set; }
	/// <summary><see cref="GameObject.WorldRotation"/> СЃС‚СѓРїРёС†С‹ РїРѕСЃР»Рµ <see cref="UpdateVisuals"/>.</summary>
	public Rotation DebugHubWorldRotation { get; private set; }
	/// <summary><c>wheel_visual</c> world rot РїРѕСЃР»Рµ РѕР±РЅРѕРІР»РµРЅРёСЏ СЃС‚СѓРїРёС†С‹.</summary>
	public Rotation DebugWheelVisualWorldRotation { get; private set; }
	public bool DebugUpdateVisualsSkipped { get; private set; }
	/// <summary>РђСЂРіСѓРјРµРЅС‚С‹ <see cref="Rotation.From"/> РґР»СЏ HUD (РєР°Рє meteorlab.gt <c>VeloXWheel</c>).</summary>
	public float DebugSteerFromPitch { get; private set; }
	public float DebugSteerFromYaw { get; private set; }
	public float DebugSteerFromRoll { get; private set; }

	[Sync] public Vector3 ContactNormal { get; protected set; }
	[Sync] public Vector3 ContactPosition { get; protected set; }
	public Surface ContactSurface { get; protected set; }

	public float Caster => (Vehicle as VeloxNeoChassis).Caster;

	// meteorlab.gt VeloXWheel.TransformRotationSteer (Ackermann *15, РЅРµ 25).
	Rotation TransformRotationSteer => Vehicle.WorldTransform.RotationToWorld(
		Rotation.From(
			Vehicle.SteerAngle.pitch,
			(Vehicle.SteerAngle.yaw + MathF.Pow( MathF.Sin( Vehicle.SteerAngle.yaw.DegreeToRadian() ), 2 ) * 15 * Math.Sign( LocalPosition.y )) * SteerMultiplier,
			Vehicle.SteerAngle.roll * Math.Sign( LocalPosition.y ) - Vehicle.SteerAngle.yaw / 270 * Caster * SteerMultiplier + (7 / 2 - (LastLength / RestLength) * 7) * Math.Sign( LocalPosition.y ) ) );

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
				Log.Warning( $"VeloxNeoWheel '{GameObject.Name}': РЅРµ РЅР°Р№РґРµРЅ VeloxNeoBase РїРѕ РїСЂРµРґРєР°Рј. РљРѕР»РµСЃРѕ РЅРµ Р±СѓРґРµС‚ С„РёР·РёРєРё/СЂСѓР»СЏ, РїРѕРєР° С€Р°СЃСЃРё РЅРµ РІ РѕРґРЅРѕР№ РёРµСЂР°СЂС…РёРё СЃ РєРѕР»РµСЃРѕРј (РёР»Рё РїРѕРґ РѕР±С‰РёРј Root)." );
			}
		}

		InitWheelSmoke();
	}

	private void ResolveVehicleReference()
	{
		Vehicle = Components.Get<VeloxNeoBase>( FindMode.EverythingInSelfAndAncestors );
		if ( Vehicle is not null && Vehicle.IsValid() )
			return;

		var root = GameObject.Root;
		if ( root.IsValid() )
			Vehicle = root.Components.Get<VeloxNeoBase>( FindMode.EverythingInSelfAndDescendants );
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
		DebugSteerFromYaw = (Vehicle.SteerAngle.yaw + MathF.Pow( MathF.Sin( Vehicle.SteerAngle.yaw.DegreeToRadian() ), 2 ) * 15f * sy) * SteerMultiplier;
		DebugSteerFromRoll = Vehicle.SteerAngle.roll * sy - Vehicle.SteerAngle.yaw / 270f * Caster * SteerMultiplier + (7 / 2 - (LastLength / RestLength) * 7) * sy;
		DebugSteerLocalRotation = Rotation.From( DebugSteerFromPitch, DebugSteerFromYaw, DebugSteerFromRoll );
		var basis = TransformRotationSteer;
		DebugSteerBasisRotation = basis;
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

		if ( vis is not null && vis.IsValid() )
		{
			// РњРµС€ РєРѕР»РµСЃР°: X,Z вЂ” СЂР°РґРёСѓСЃ (РґРёСЃРє РІ РїР»РѕСЃРєРѕСЃС‚Рё XZ), Y вЂ” С€РёСЂРёРЅР° РїРѕРєСЂС‹С€РєРё. РџРѕРґРіРѕРЅСЏР№ РѕСЃРё РїРѕРґ РјРѕРґРµР»СЊ РїСЂРё РЅРµРѕР±С…РѕРґРёРјРѕСЃС‚Рё.
			const float refW = VeloxNeoTune.Wheel.WidthMeters;
			const float refR = VeloxNeoTune.Wheel.RadiusMeters;
			var sWidth = Math.Clamp( Width / refW, 0.15f, 4f );
			var sRadius = Math.Clamp( Radius / refR, 0.15f, 4f );
			vis.LocalScale = new Vector3( sRadius, sWidth, sRadius );
			DebugWheelVisualWorldRotation = vis.WorldRotation;
		}
		else
			DebugWheelVisualWorldRotation = default;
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

		internal static WheelPhysSnapshot Capture( VeloxNeoWheel w ) => new(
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
		internal Surface Surface;
	}

	public void UpdateForce()
	{
		var applied = FrictionForce + ContactNormal * Fz.MeterToInch();
		DebugLastAppliedForce = applied;
		Vehicle.Body.ApplyForceAt( ContactPosition, applied );
		FrictionForce = 0;
	}

	internal void StepPhys( VeloxNeoBase vehicle, in float dt )
	{
		var dbg = WheelPhysDebug > 0;
		var hadGround = IsOnGround;
		var snapStart = dbg ? WheelPhysSnapshot.Capture( this ) : default;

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
			if ( TraceWheel( vehicle, ref wheelTraceData, start, end, Width.MeterToInch() / numSamples, dt, dbg && i == 1 ) )
				hitCount++;
		}

		if ( dbg )
			DebugPhysHitCount = hitCount;

		if ( hitCount > 0 )
		{
			IsOnGround = true;

			Fz = Math.Max( wheelTraceData.Force / hitCount, 0f );
			_compression = wheelTraceData.Compression / hitCount;
			ContactNormal = (wheelTraceData.ContactNormal / hitCount).Normal;
			ContactPosition = wheelTraceData.ContactPosition / hitCount;
			ContactSurface = wheelTraceData.Surface;
			LastLength = RestLength - _compression;

			UpdateHitVariables();
			UpdateFriction( dt );
		}
		else
		{
			IsOnGround = false;
			_compression = 0f;
			Fz = 0f;
			ContactNormal = Vector3.Up;
			ContactPosition = WorldPosition;
			LastLength = RestLength;

			UpdateHitVariables();
			UpdateFriction( dt );

			if ( dbg && hadGround )
			{
				if ( WheelPhysDebug >= 3 )
					LogContactLostVerbose( vehicle, dt, RestLength, snapStart );
				else
					Log.Warning( $"[VeloxNeoWheel] contact lost '{GameObject.Name}' | {snapStart}" );
			}
		}
	}

	private static void RunCylinderWheelTrace( VeloxNeoWheel wheel, VeloxNeoBase vehicle, Vector3 start, Vector3 end, float width, out SceneTraceResult trace )
	{
		trace = wheel.Scene.Trace
					   .FromTo( start, end )
					   .Cylinder( width, wheel.Radius.MeterToInch() )
					   .Rotated( wheel.TransformRotationSteer * CylinderOffset )
					   .UseHitPosition( false )
					   .IgnoreGameObjectHierarchy( vehicle.GameObject )
					   .WithCollisionRules( vehicle.GameObject.Tags )
					   .Run();

		if ( trace.StartedSolid )
		{
			trace = wheel.Scene.Trace
							.FromTo( start, end + vehicle.WorldRotation.Down * wheel.Radius.MeterToInch() )
							.UseHitPosition( false )
							.IgnoreGameObjectHierarchy( vehicle.GameObject )
							.WithCollisionRules( vehicle.GameObject.Tags )
							.Run();
			trace.EndPosition += vehicle.WorldRotation.Up * Math.Min( wheel.Radius.MeterToInch(), trace.Distance );
		}
	}

	private void LogContactLostVerbose( VeloxNeoBase vehicle, in float dt, float traceReachM, WheelPhysSnapshot snapStart )
	{
		var sb = new System.Text.StringBuilder( 896 );
		sb.Append( "[VeloxNeoWheel] contact lost verbose '" ).Append( GameObject.Name ).Append( "' | prev=" ).Append( snapStart.ToString() );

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
		sb.Append( " trace=cyl(gt)" );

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
			RunCylinderWheelTrace( this, vehicle, start, end, Width.MeterToInch() / numSamples, out var tr );
			float distM = tr.Hit ? tr.Distance.InchToMeter() : -1f;
			sb.Append( " | s" ).Append( i ).Append( ":hit=" ).Append( tr.Hit ? "1" : "0" );
			sb.Append( " solid=" ).Append( tr.StartedSolid ? "1" : "0" );
			sb.Append( " cyl=1" );
			if ( tr.Hit )
				sb.Append( " distM=" ).Append( distM.ToString( "0.###" ) );
			if ( tr.Hit && tr.GameObject.IsValid() )
				sb.Append( " hitObj=" ).Append( tr.GameObject.Name );
		}

		Log.Warning( sb.ToString() );
	}

	// meteorlab.gt VeloXWheel.TraceWheel вЂ” РІСЃРµРіРґР° С†РёР»РёРЅРґСЂ; РґР»РёРЅР° РїРѕ РїСЂРѕРµРєС†РёРё РЅР° РѕСЃСЊ СЃС‚РѕР№РєРё.
	private bool TraceWheel( VeloxNeoBase vehicle, ref WheelTraceData wheelTraceData, Vector3 start, Vector3 end, float width, in float dt, bool recordCenterSample )
	{
		RunCylinderWheelTrace( this, vehicle, start, end, width, out var trace );

		if ( recordCenterSample && WheelPhysDebug > 0 )
		{
			DebugPhysUsedCylinder = true;
			DebugPhysTraceSpeed = vehicle.TotalSpeed;
			DebugPhysRayReachM = RestLength;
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

		if ( trace.Hit )
		{
			Vector3 contactPos = trace.EndPosition;
			Vector3 contactNormal = trace.Normal;
			Vector3 suspDir = end - start;
			float suspDirLen = suspDir.Length;
			float currentLength = suspDirLen > 0f
				? Math.Max( 0f, Vector3.Dot( contactPos - start, suspDir / suspDirLen ) ).InchToMeter()
				: trace.Distance.InchToMeter();
			float compression = Math.Clamp( RestLength - currentLength, 0f, RestLength );

			float springForce = (SpringStiffness * StiffnessOffset) * compression * (1f + 2f * compression / RestLength );

			float compressionRatio = RestLength > 0f ? compression / RestLength : 0f;

			float damperVelocity = (LastLength - currentLength) / dt;
			float damperForce = damperVelocity > 0 ? damperVelocity * ReboundStiffness : damperVelocity * CompressionStiffness;

			if ( compressionRatio > 0.85f && damperVelocity > 0f )
			{
				float t = (compressionRatio - 0.85f) / 0.15f;
				damperForce += damperVelocity * CompressionStiffness * t * 2f;
			}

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
				DebugPhysFzAfterMaxN = Math.Max( 0f, FzPoint );
				DebugPhysDamperVelMs = damperVelocity;
			}

			if ( recordCenterSample && WheelPhysDebug >= 2 && FzPoint <= 0f )
			{
				var rawComp = RestLength - currentLength;
				Log.Warning( $"[VeloxNeoWheel] FzPoint<=0 '{GameObject.Name}' cyl=1 spd={vehicle.TotalSpeed:0} len={currentLength:0.###} rawComp={rawComp:0.###} comp={compression:0.###} spring={springForce:0} damp={damperForce:0} FzPt={FzPoint:0}" );
			}

			wheelTraceData.ContactNormal += contactNormal;
			wheelTraceData.Surface = trace.Surface;
			wheelTraceData.ContactPosition += contactPos;
			wheelTraceData.Compression += compression;
			wheelTraceData.Force += Math.Max( 0, FzPoint );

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

	private void StepRotation( VeloxNeoBase vehicle, in float dt )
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
