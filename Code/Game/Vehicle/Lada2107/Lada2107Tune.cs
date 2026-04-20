using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using VeloxNeo;

namespace VeloxNeo.Vehicles.Lada2107;

/// <summary>
/// Tuning parameters for Lada 2107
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
        public const float IdleRpm = 900f;
        public const float MaxPowerKw = 120f;
        public const float EngineLossPercent = 0.8f;
        public const float RevLimiterRpm = 6700f;
        public const float RevLimiterCutoffDuration = 0.12f;
        public const float StartDuration = 0.5f;
        public const float Inertia = 0.25f;

        public static Curve DefaultPowerCurve() => new( new List<Curve.Frame>
        {
            new( 0, 0.4f ),
            new( 0.16f, 0.65f ),
            new( 0.32f, 0.85f ),
            new( 0.64f, 1f ),
            new( 0.8f, 0.9f ),
            new( 0.9f, 0.6f ),
            new( 1f, 0.2f ),
        } );
    }

    public static class Gearbox
    {
        public static readonly float[] ForwardGearRatios = { 3.59f, 2.02f, 1.38f, 1f, 0.87f };
        public static readonly float[] ReverseGearRatios = { -4f };
        public const float FinalGearRatio = 4.3f;
        public const float UpshiftRpm = 2800f;
        public const float DownshiftRpm = 1400f;
        public const float PostShiftBan = 0.5f;
        public const float ShiftDuration = 0.2f;
        public const float VariableShiftIntensity = 0.3f;
        public const float DnrSpeedThreshold = 0.4f;
        public const float Inertia = 0.01f;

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
        public const float EngagementRpm = 1200f;
        public const float ThrottleEngagementOffsetRpm = 400f;
        public const float EngagementRange = 400f;
        public const float Inertia = 0.02f;
        public const float CreepTorqueNm = 50f;
        public const float CreepSpeedLimitInchesPerSec = 150f;
    }

    public static class PowertrainRuntime
    {
        public const float WheelPowertrainInertia = 0.01f;
        public const float DifferentialInertia = 0.1f;
    }

    public static class Wheel
    {
        public const float RadiusMeters = 0.35f;
        public const float WidthMeters = 0.1f;
        public const float MassKg = 5f;
        public const float RestLengthMeters = 0.6f;
        public const float TraceHubDropMeters = 0.2f;
        public const float SpringStiffness = 20000f;
        public const float ReboundStiffness = 2200f;
        public const float CompressionStiffness = 2400f;
        public const float InertiaOverride = 1.5f;
        public const float StiffnessOffset = 1f;
        public const float SurfaceGrip = 1f;
        public const float SurfaceResistance = 0.05f;
        public const float GripMult = 1f;
        public const float LoadRating = 5400f;
        public const float RollingResistanceTorque = 48f;
        public const float PeakForwardFriction = 11000f;
        public const float PeakSideFriction = 18000f;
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
}
