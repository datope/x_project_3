using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using VeloxNeo;

namespace VeloxNeo.Vehicles.Lada2107;

/// <summary>
/// Главный файл с настройками Лады 2107.
/// Содержит все индивидуальные параметры, чтобы машина имела ярко выраженный классический характер 
/// (низовой мотор, характерная коробка, мягкая подвеска, свое поведение сцепления и т.д.).
/// VeloxNeoTune.cs теперь используется только как fallback.
/// </summary>
public static class Lada2107Tune
{
    public static class Chassis
    {
        public const float MassKg = 900f;
        public static readonly Vector3 AngularDrag = new( -0.1f, -0.1f, -3 );
        public static readonly Vector3 BodyInertiaTensor = new( 800000, 6000000, 4000000 );
        public const float ColliderFriction = 0.3f;
    }

    public static class Brakes
    {
        public const float BrakeForce = 4500f;
        public const float HandbrakeForce = 35000f;
    }

    public static class PhysInertia
    {
        public static readonly Vector3 Diagonal = new( 800, 3000, 6000 );
        public static readonly Vector3 Offset = new( 1, 1, 1 );
    }

    public static class Aero
    {
        public static readonly Vector3 Dimensions = new( 2f, 4.5f, 1.5f );
        public const float FrontalCd = 0.35f;
        public const float SideCd = 1.05f;
        public const float MaxDownforceSpeed = 80f;
        public const float LongitudinalDragScale = 1.88f;
    }

    public static class Steering
    {
        public const float MaxSteerAngleDeg = 40f;
        public const float CasterDeg = 25f;
    }

    public static class Motor
    {
        public const float IdleRpm = 850f;                    // Классика — ниже холостые
        public const float MaxPowerKw = 105f;                 // Чуть скромнее, чем в универсальном тюне
        public const float EngineLossPercent = 0.78f;         // Чуть больше потерь — как у карбюраторного мотора
        public const float RevLimiterRpm = 6400f;             // Классический красный предел
        public const float RevLimiterCutoffDuration = 0.18f;  // Более "рубленый" лимитер
        public const float StartDuration = 0.65f;             // Дольше крутит стартер — характерно
        public const float Inertia = 0.32f;                   // Тяжелее раскручивается — больше "моментности"
        /// <summary> Множитель к внутреннему loss torque (ICE). 1 = как в формуле движка. </summary>
        public const float LossTorqueMult = 1f;

        /// <summary>
        /// Специально заточенная кривая под классическую 2107 — более "низовой" и "живой" характер.
        /// Больше момента на низах и в середине, чем в универсальном VeloxNeoTune.
        /// </summary>
        public static Curve DefaultPowerCurve() => new( new List<Curve.Frame>
        {
            new( 0.00f, 0.35f ),   // Очень слабенько на холостых
            new( 0.12f, 0.68f ),   // Быстрый подъём
            new( 0.28f, 0.92f ),   // Хороший момент в середине
            new( 0.45f, 1.00f ),   // Пик в районе 2800-3500 об/мин — типично для классики
            new( 0.65f, 0.94f ),
            new( 0.82f, 0.71f ),   // Раньше начинает падать
            new( 1.00f, 0.38f ),   // Крутить выше 6000 уже почти бесполезно
        } );
    }

    public static class Gearbox
    {
        public static readonly float[] ForwardGearRatios = { 3.67f, 2.10f, 1.36f, 1.00f, 0.82f }; // Более "классические" передаточные для 2107
        public static readonly float[] ReverseGearRatios = { -3.53f };
        public const float FinalGearRatio = 4.1f;           // Чуть короче, чем в универсальном тюне — лучше динамика
        public const float UpshiftRpm = 5200f;              // Выше, чем было — любит крутиться
        public const float DownshiftRpm = 2100f;            // Более агрессивный дауншифт
        public const float PostShiftBan = 0.45f;
        public const float ShiftDuration = 0.25f;           // Чуть медленнее — механика старой коробки
        public const float VariableShiftIntensity = 0.45f;
        public const float DnrSpeedThreshold = 0.35f;
        public const float Inertia = 0.018f;

        public static VeloxNeo.Transmission.TransmissionGearingProfile DefaultGearingProfile()
        {
            return new VeloxNeo.Transmission.TransmissionGearingProfile
            {
                ForwardGears = new List<float>( ForwardGearRatios ),
                ReverseGears = new List<float>( ReverseGearRatios ),
            };
        }
    }

    public static class Coupling
    {
        public const float EngagementRpm = 1350f;                    // Выше — более "механический" хват
        public const float ThrottleEngagementOffsetRpm = 520f;      // Чуть больше газа нужно, чтобы сцепление схватило
        public const float EngagementRange = 380f;
        public const float Inertia = 0.028f;                         // Тяжелее — больше "отдача" при броске сцепления
        public const float CreepTorqueNm = 38f;                      // Меньше — классика не так сильно ползёт
        public const float CreepSpeedLimitInchesPerSec = 95f;       // Значительно медленнее ползучесть
    }

    public static class PowertrainRuntime
    {
        public const float WheelPowertrainInertia = 0.01f;
        public const float DifferentialInertia = 0.1f;
    }

    public static class Wheel
    {
        public const float RadiusMeters = 0.32f;                    // Классические Жигулевские колёса чуть меньше
        public const float WidthMeters = 0.155f;                    // Шире контакт — лучше держит старую резину
        public const float MassKg = 6.2f;                           // Тяжелее колёса — больше инерции
        public const float RestLengthMeters = 0.58f;
        public const float TraceHubDropMeters = 0.18f;
        public const float SpringStiffness = 16500f;                // Мягче пружины — классическая подвеска
        public const float ReboundStiffness = 1850f;
        public const float CompressionStiffness = 2100f;
        public const float InertiaOverride = 1.85f;                 // Тяжелее крутятся
        public const float StiffnessOffset = 0.96f;
        public const float SurfaceGrip = 0.92f;                     // Чуть хуже держит — старая резина
        public const float SurfaceResistance = 0.072f;              // Больше сопротивление качению
        public const float GripMult = 0.94f;
        public const float LoadRating = 5200f;
        public const float RollingResistanceTorque = 62f;           // Сильнее сопротивление качению
        public const float PeakForwardFriction = 9800f;             // Меньше пика по газу — классика
        public const float PeakSideFriction = 16500f;               // Меньше бокового сцепления — легче в занос
    }

    public static class WheelOrder
    {
        public static List<VeloxNeoWheel> SortFlFrRlRr( IEnumerable<VeloxNeoWheel> wheels )
        {
            return wheels
                .Where( w => w is not null && w.IsValid() )
                .OrderByDescending( w => w.LocalPosition.x )
                .ThenByDescending( w => w.LocalPosition.y )
                .ToList();
        }
    }

    /// <summary> Заполняет блок колёс константами Лады (источник правды для 2107, не VeloxNeoTune). </summary>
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

    /// <summary> Заполняет силовой агрегат константами Лады. </summary>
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

        pt.TransmissionType = Transmission.TransmissionShiftType.Manual;
        pt.IsSequential = false;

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

    /// <summary>
    /// Для lada2107: применить <see cref="Lada2107Tune"/> к шасси при старте (приоритетнее дефолтов VeloxNeoTune / префаба).
    /// Облачный тюн в <see cref="VeloxNeoChassis.CloudTune"/> может перезаписать значения после загрузки снапшота.
    /// </summary>
    public static void ApplyBaselineIfLada2107( VeloxNeoChassis chassis )
    {
        if ( chassis is null || !chassis.IsValid() )
            return;
        if ( VehicleCloudId.Resolve( chassis.GameObject ) != "lada2107" )
            return;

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
}
