using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.Utility;
using VeloxNeo;
using VeloxNeo.Driving;

namespace VeloxNeo.Vehicles.Kamaz;

/// <summary> Бортовой КамАЗ (6×4): свои константы тюна и бейзлайн для HUD / облака. </summary>
public static class KamazTune
{
	public const string VehicleId = "kamaz_bort";

	static readonly string[] KamazTranslucentInteriorHints =
	[
		"wire_087225198.vmat",
		"wire_088088225.vmat",
		"wire_154215229.vmat",
		"wire_255255255.vmat",
	];

	/// <summary> Стёкла / прозрачные слоты (complex+F_TRANSLUCENT), не красить как основной металл кузова. </summary>
	public static bool IsGlassTintMaterial( Material m )
	{
		var n = m?.Name ?? "";
		if ( n.IndexOf( "kamaz/mats/", StringComparison.OrdinalIgnoreCase ) < 0 )
			return false;
		foreach ( var h in KamazTranslucentInteriorHints )
		{
			if ( n.IndexOf( h, StringComparison.OrdinalIgnoreCase ) >= 0 )
				return true;
		}
		return false;
	}

	/// <summary>
	/// Лак/цвет HUD: те же параметры что у Лады (<c>g_vColorTint</c>, roughness/metalness), по всем «кузовным» материалам VMDL.
	/// Исключаем стекло и <c>material_3</c> (стоп-слот под префабный <see cref="VeloxNeo.Driving.VeloxNeoVehicle.BrakeLightMaterial"/>).
	/// </summary>
	public static bool IsBodyCosmeticMaterial( Material m )
	{
		var n = m?.Name ?? "";
		if ( n.IndexOf( "kamaz/mats/", StringComparison.OrdinalIgnoreCase ) < 0 )
			return false;
		if ( IsGlassTintMaterial( m ) )
			return false;
		if ( n.IndexOf( "material_3.vmat", StringComparison.OrdinalIgnoreCase ) >= 0 )
			return false;
		return true;
	}

	static bool RendererUsesImportedKamazWheelHudMaterials( ModelRenderer wr )
	{
		if ( wr is null || !wr.IsValid() || wr.Model is null )
			return false;
		var mats = wr.Model.Materials;
		for ( var i = 0; i < mats.Count(); i++ )
		{
			var n = mats[i]?.Name ?? "";
			if ( n.IndexOf( "kamaz/mats/material_8", StringComparison.OrdinalIgnoreCase ) >= 0 )
				return true;
		}
		return false;
	}

	static void EnsureCopiedMaterialOverride( ModelRenderer renderer, int index, Material origMat, out Material copy )
	{
		copy = renderer.Materials.GetOverride( index );
		if ( copy is not null )
			return;

		copy = origMat.CreateCopy();
		renderer.Materials.SetOverride( index, copy );
	}

	/// <summary> HUD-колір / gloss / метал через слоти <c>kamaz_wheel.vmdl</c> (<c>g_vColorTint</c>, roughness scale, metalness). </summary>
	public static bool TryApplyHudToKamazWheelModel( ModelRenderer wr, Color tint, float rough, float metal )
	{
		if ( wr is null || !wr.IsValid() || wr.Model is null )
			return false;
		if ( !RendererUsesImportedKamazWheelHudMaterials( wr ) )
			return false;

		wr.Tint = Color.White;
		var mats = wr.Model.Materials;
		var n = mats.Count();
		for ( var i = 0; i < n; i++ )
		{
			var origMat = mats[i];
			EnsureCopiedMaterialOverride( wr, i, origMat, out var overMat );
			overMat.Set( "g_vColorTint", new Vector4( tint.r, tint.g, tint.b, tint.a ) );
			overMat.Set( "g_flRoughnessScaleFactor", rough );
			overMat.Set( "g_flMetalness", metal );
		}

		return true;
	}

	/// <summary> Дефолт косметики префаба / HUD как в исходных <c>kamaz/mats/material.vmat</c> и <c>material_8.vmat</c> колёс. </summary>
	public static class StockVeloxNeoCarHudImported
	{
		public static readonly Color BodyPaintHud = new( 1f, 0.270588f, 0f, 1f );
		public const float BodyRoughnessScaleHud = 1f;
		public const float BodyMetalnessHud = 0.694f;
		public static readonly Color WheelsPaintHudApprox = new( 0.009616f, 0.009616f, 0.009616f, 1f );
		public const float WheelsRoughnessScaleHud = 1f;
		public const float WheelsMetalnessHud = 0.483422f;
	}

	public static class Chassis
	{
		/// <summary> Порядок: снаряжённая масса шасси 6×4 бортовик класса КамАЗ (пустой кузов, без груза). </summary>
		public const float MassKg = 8150f;
		public static readonly Vector3 AngularDrag = new( -0.14f, -0.14f, -2.2f );
		public static readonly Vector3 BodyInertiaTensor = new( 2500000, 22000000, 18000000 );
		public const float ColliderFriction = 0.35f;
	}

	public static class Brakes
	{
		public const float BrakeForce = 13500f;
		public const float HandbrakeForce = 62000f;
	}

	public static class PhysInertia
	{
		public static readonly Vector3 Diagonal = new( 2200, 12000, 14000 );
		public static readonly Vector3 Offset = new( 1, 1, 1 );
	}

	public static class Aero
	{
		public static readonly Vector3 Dimensions = new( 2.6f, 7.8f, 3.0f );
		public const float FrontalCd = 0.58f;
		public const float SideCd = 1.08f;
		public const float MaxDownforceSpeed = 78f;
		public const float LongitudinalDragScale = 1.95f;
	}

	public static class Downforce
	{
		public const float Strength = 45f;
		public const bool AntiRollBarEnabled = true;
		public const bool CurbAssistEnabled = false;
		public const float MaxRollDegrees = 40f;
		public const float MaxPitchDegrees = 35f;
		public const bool ABSEnabled = true;
		public const bool TCSEnabled = true;
	}

	public static class Steering
	{
		public const float MaxSteerAngleDeg = 38f;
		public const float CasterDeg = 22f;
	}

	public static class Motor
	{
		public const float IdleRpm = 600f;
		public const float MaxPowerKw = 180f;
		public const float EngineLossPercent = 0.34f;
		public const float RevLimiterRpm = 3100f;
		public const float RevLimiterCutoffDuration = 0.35f;
		public const float StartDuration = 0.9f;
		public const float Inertia = 0.52f;
		public const float LossTorqueMult = 1f;

		public static Curve DefaultPowerCurve() => new( new List<Curve.Frame>
		{
			new( 0.00f, 0.38f ),
			new( 0.10f, 0.70f ),
			new( 0.24f, 0.88f ),
			new( 0.38f, 0.97f ),
			new( 0.52f, 1.00f ),
			new( 0.66f, 1.00f ),
			new( 0.78f, 0.99f ),
			new( 0.90f, 0.98f ),
			new( 1.00f, 0.97f ),
		} );
	}

	public static class Gearbox
	{
		/// <summary>
		/// 16 ступеней вперёд — узкая «лесенка», как у многопозиционной КПП грузовика (делитель/диапазон не моделим отдельно).
		/// Множители к <see cref="FinalGearRatio"/> (главная пара моста).
		/// </summary>
		public static readonly float[] ForwardGearRatios =
		{
			6.12f, 5.02f, 4.12f, 3.38f, 2.78f, 2.28f, 1.87f, 1.54f,
			1.26f, 1.04f, 0.86f, 0.71f, 0.59f, 0.49f, 0.41f, 0.34f,
		};

		public static readonly float[] ReverseGearRatios = { -5.95f };
		public const float FinalGearRatio = 4.95f;
		public const float UpshiftRpm = 2550f;
		public const float DownshiftRpm = 1150f;
		public const float PostShiftBan = 0.82f;
		public const float ShiftDuration = 0.48f;
		public const float VariableShiftIntensity = 0.38f;
		public const float DnrSpeedThreshold = 0.45f;
		public const float Inertia = 0.065f;

		public static Transmission.TransmissionGearingProfile DefaultGearingProfile()
		{
			return new Transmission.TransmissionGearingProfile
			{
				ForwardGears = new List<float>( ForwardGearRatios ),
				ReverseGears = new List<float>( ReverseGearRatios ),
			};
		}
	}

	public static class Coupling
	{
		public const float EngagementRpm = 640f;
		public const float ThrottleEngagementOffsetRpm = 260f;
		public const float EngagementRange = 400f;
		public const float Inertia = 0.12f;
		public const float CreepTorqueNm = 520f;
		public const float CreepSpeedLimitInchesPerSec = 72f;
	}

	public static class PowertrainRuntime
	{
		public const float WheelPowertrainInertia = 0.028f;
		public const float DifferentialInertia = 0.18f;
	}

	public static class Wheel
	{
		private const string WheelModelPath = "xcars/kamaz/kamaz_wheel.vmdl";

		/// <summary> Стоковый радиус берём из самого FBX/VMDL, чтобы физика совпадала с визуальным колесом при <c>LocalScale = 1</c>. </summary>
		public static readonly float RadiusMeters = WheelModelRadiusMeters();
		/// <summary> Стоковая ширина берётся из самого FBX/VMDL; contact width тюна дальше работает как множитель от этого размера. </summary>
		public static readonly float WidthMeters = WheelModelWidthMeters();
		public const float MassKg = 22f;
		public const float RestLengthMeters = 0.8f;
		public const float TraceHubDropMeters = 0.28f;
		public const float SpringStiffness = 42000f;
		public const float ReboundStiffness = 5200f;
		public const float CompressionStiffness = 5800f;
		public const float InertiaOverride = 3.2f;
		public const float StiffnessOffset = 1.05f;
		public const float SurfaceGrip = 0.88f;
		public const float SurfaceResistance = 0.07f;
		public const float GripMult = 0.9f;
		public const float LoadRating = 12000f;
		public const float RollingResistanceTorque = 95f;
		public const float PeakForwardFriction = 16500f;
		public const float PeakSideFriction = 24500f;

		private static float WheelModelRadiusMeters()
		{
			var sz = Model.Load( WheelModelPath ).Bounds.Size;
			return (Math.Max( sz.x, sz.z ) * 0.5f).InchToMeter();
		}

		private static float WheelModelWidthMeters()
		{
			return Model.Load( WheelModelPath ).Bounds.Size.y.InchToMeter();
		}
	}

	public static void CopyWheelTuneTo( VeloxNeoWheelTuneData w )
	{
		if ( w is null )
			return;

		w.Radius = Wheel.RadiusMeters;
		w.Width = Wheel.WidthMeters;
		w.Mass = Wheel.MassKg;
		w.RestLength = Wheel.RestLengthMeters;
		w.TraceHubDropMeters = Wheel.TraceHubDropMeters;
		w.SpringStiffness = Wheel.SpringStiffness;
		w.ReboundStiffness = Wheel.ReboundStiffness;
		w.CompressionStiffness = Wheel.CompressionStiffness;
		w.Inertia = Wheel.InertiaOverride;
		w.StiffnessOffset = Wheel.StiffnessOffset;
		w.SurfaceGrip = Wheel.SurfaceGrip;
		w.SurfaceResistance = Wheel.SurfaceResistance;
		w.GripMult = Wheel.GripMult;
		w.LoadRating = Wheel.LoadRating;
		w.RollingResistanceTorque = Wheel.RollingResistanceTorque;
		w.PeakForwardFriction = Wheel.PeakForwardFriction;
		w.PeakSideFriction = Wheel.PeakSideFriction;
	}

	public static void CopyPowertrainTuneTo( VeloxNeoPowertrainTuneData pt )
	{
		if ( pt is null )
			return;

		pt.MaxPowerKw = Motor.MaxPowerKw;
		pt.RevLimiterRpm = Motor.RevLimiterRpm;
		pt.EngineInertia = Motor.Inertia;
		pt.EngineLossPercent = Motor.EngineLossPercent;
		pt.IdleRpm = Motor.IdleRpm;
		pt.LossTorqueMult = Motor.LossTorqueMult;

		pt.TransmissionType = Transmission.TransmissionShiftType.Automatic;
		pt.IsSequential = true;

		pt.FinalGearRatio = Gearbox.FinalGearRatio;
		pt.ShiftDuration = Gearbox.ShiftDuration;
		pt.UpshiftRpm = Gearbox.UpshiftRpm;
		pt.DownshiftRpm = Gearbox.DownshiftRpm;

		pt.EngagementRpm = Coupling.EngagementRpm;
		pt.EngagementRange = Coupling.EngagementRange;
		pt.ThrottleEngagementOffsetRpm = Coupling.ThrottleEngagementOffsetRpm;
		pt.CreepTorqueNm = Coupling.CreepTorqueNm;

		pt.FrontalCd = Aero.FrontalCd;
		pt.SideCd = Aero.SideCd;
		pt.MaxDownforceSpeed = Aero.MaxDownforceSpeed;
	}

	public static void ApplyBaselineIfKamazBort( VeloxNeoChassis chassis )
	{
		if ( chassis is null || !chassis.IsValid() )
			return;
		if ( VehicleCloudId.Resolve( chassis.GameObject ) != VehicleId )
			return;

		chassis.Mass = Chassis.MassKg;
		chassis.Downforce = Downforce.Strength;
		chassis.AntiRollBarEnabled = Downforce.AntiRollBarEnabled;
		chassis.CurbAssistEnabled = Downforce.CurbAssistEnabled;
		chassis.MaxRollDegrees = Downforce.MaxRollDegrees;
		chassis.MaxPitchDegrees = Downforce.MaxPitchDegrees;

		chassis.AngularDrag = Chassis.AngularDrag;
		chassis.GripOffset = 0f;
		chassis.BrakeForce = Brakes.BrakeForce;
		chassis.HandbrakeForce = Brakes.HandbrakeForce;
		chassis.MaxSteerAngle = Steering.MaxSteerAngleDeg;
		chassis.Caster = Steering.CasterDeg;
		chassis.SetRollingInertiaFromBaseline( PhysInertia.Diagonal, PhysInertia.Offset );

		if ( chassis.Body.IsValid() )
		{
			if ( !chassis.IsProxy )
				chassis.Body.InertiaTensor = Chassis.BodyInertiaTensor;
			if ( chassis.Collider.IsValid() )
				chassis.Collider.Friction = Chassis.ColliderFriction;
		}

		chassis.WheelTuneAll ??= new VeloxNeoWheelTuneData();
		CopyWheelTuneTo( chassis.WheelTuneAll );

		chassis.PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		CopyPowertrainTuneTo( chassis.PowertrainTune );

		if ( chassis.Engine.IsValid() )
		{
			chassis.Engine.PowerCurve = Motor.DefaultPowerCurve();
			chassis.Engine.StartDuration = Motor.StartDuration;
			chassis.Engine.RevLimiterCutoffDuration = Motor.RevLimiterCutoffDuration;
		}

		if ( chassis.Transmission.IsValid() )
		{
			chassis.Transmission.GearingProfile = Gearbox.DefaultGearingProfile();
			chassis.Transmission.LoadGearsFromGearingProfile();
			chassis.Transmission.PostShiftBan = Gearbox.PostShiftBan;
			chassis.Transmission.VariableShiftIntensity = Gearbox.VariableShiftIntensity;
			chassis.Transmission.DnrSpeedThreshold = Gearbox.DnrSpeedThreshold;
			chassis.Transmission.Inertia = Gearbox.Inertia;
		}

		if ( chassis.Clutch.IsValid() )
		{
			chassis.Clutch.Inertia = Coupling.Inertia;
			chassis.Clutch.CreepSpeedLimit = Coupling.CreepSpeedLimitInchesPerSec;
		}

		foreach ( var diff in chassis.Components.GetAll<Differential>( FindMode.InDescendants ) )
		{
			if ( diff.IsValid() )
				diff.Inertia = PowertrainRuntime.DifferentialInertia;
		}

		foreach ( var wp in chassis.Components.GetAll<WheelPowertrain>( FindMode.InDescendants ) )
		{
			if ( wp.IsValid() )
				wp.Inertia = PowertrainRuntime.WheelPowertrainInertia;
		}

		chassis.PowertrainTune.ApplyTo( chassis );
	}

	/// <summary> Обычная 3rd person (база — <c>EyePosition</c>): отъезд назад вдоль −взгляда. </summary>
	public const float ThirdPersonChaseBackAlongLookUnits = 310f;

	/// <summary> <c>fix3rdview</c>: отъезд назад вдоль −взгляда при базе от центра ТС. </summary>
	public const float ThirdPersonChaseBackAlongLookUnitsFix3rd = 240f;

	/// <summary> Тюншоп: добавка к радиусу орбиты при открытии (машина крупнее дефолтной Лады в кадре). </summary>
	public const float TuneshopOrbitRadiusBonusUnits = 72f;

	/// <summary> Главный кузовной материал для покраски (material.vmat). </summary>
	public static bool IsMainBodyPaintMaterial( Material m )
	{
		var n = m?.Name ?? "";
		return n.IndexOf( "kamaz/mats/material.vmat", StringComparison.OrdinalIgnoreCase ) >= 0;
	}

	/// <summary> Сброс всех material overrides на кузове и колёсах — возврат к дефолтным материалам vmdl. </summary>
	public static void ResetKamazMaterialsToDefault( VeloxNeoCar car )
	{
		if ( car is null || !car.IsValid() )
			return;

		// Сброс кузова
		if ( car.BodyRenderer.IsValid() && car.BodyRenderer.Model is not null )
		{
			var slotCount = car.BodyRenderer.Model.Materials.Count();
			for ( var i = 0; i < slotCount; i++ )
				car.BodyRenderer.Materials.SetOverride( i, null );
		}

		// Сброс колёс
		foreach ( var wr in car.WheelsRenderers )
		{
			if ( !wr.IsValid() || wr.Model is null )
				continue;
			var slotCount = wr.Model.Materials.Count();
			for ( var i = 0; i < slotCount; i++ )
				wr.Materials.SetOverride( i, null );
		}
	}
}
