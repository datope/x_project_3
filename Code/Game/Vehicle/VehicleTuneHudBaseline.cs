using System;
using VeloxNeo;
using VeloxNeo.Vehicles.Kamaz;
using VeloxNeo.Vehicles.Lada2107;

/// <summary> Stock tune values per <see cref="VehicleCloudId"/> for tune HUD clamps / cloud stage checks. </summary>
public static class VehicleTuneHudBaseline
{
	public const float RideHeightSliderSpanMeters = 0.35f;
	public const float RideHeightSliderAbsoluteFloorMeters = 0.10f;

	public static float RideHeightSliderMinMeters( string vehicleId )
	{
		var stock = WheelRestLengthMeters( vehicleId );
		return Math.Max( RideHeightSliderAbsoluteFloorMeters, stock - RideHeightSliderSpanMeters );
	}

	public static float RideHeightSliderMaxMeters( string vehicleId )
		=> WheelRestLengthMeters( vehicleId ) + RideHeightSliderSpanMeters;

	public static float ChassisMassKg( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Chassis.MassKg,
		"lada2107" => Lada2107Tune.Chassis.MassKg,
		_ => VeloxNeoTune.Chassis.MassKg
	};

	public static float WheelSpringStiffness( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.SpringStiffness,
		"lada2107" => Lada2107Tune.Wheel.SpringStiffness,
		_ => VeloxNeoTune.Wheel.SpringStiffness
	};

	public static float WheelReboundStiffness( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.ReboundStiffness,
		"lada2107" => Lada2107Tune.Wheel.ReboundStiffness,
		_ => VeloxNeoTune.Wheel.ReboundStiffness
	};

	public static float WheelCompressionStiffness( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.CompressionStiffness,
		"lada2107" => Lada2107Tune.Wheel.CompressionStiffness,
		_ => VeloxNeoTune.Wheel.CompressionStiffness
	};

	public static float WheelRestLengthMeters( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.RestLengthMeters,
		"lada2107" => Lada2107Tune.Wheel.RestLengthMeters,
		_ => VeloxNeoTune.Wheel.RestLengthMeters
	};

	public static float WheelGripMult( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.GripMult,
		"lada2107" => Lada2107Tune.Wheel.GripMult,
		_ => VeloxNeoTune.Wheel.GripMult
	};

	public static float WheelPeakForwardFriction( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.PeakForwardFriction,
		"lada2107" => Lada2107Tune.Wheel.PeakForwardFriction,
		_ => VeloxNeoTune.Wheel.PeakForwardFriction
	};

	public static float WheelPeakSideFriction( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.PeakSideFriction,
		"lada2107" => Lada2107Tune.Wheel.PeakSideFriction,
		_ => VeloxNeoTune.Wheel.PeakSideFriction
	};

	public static float WheelTraceHubDropMeters( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.TraceHubDropMeters,
		"lada2107" => Lada2107Tune.Wheel.TraceHubDropMeters,
		_ => VeloxNeoTune.Wheel.TraceHubDropMeters
	};

	public static float WheelStiffnessOffset( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.StiffnessOffset,
		"lada2107" => Lada2107Tune.Wheel.StiffnessOffset,
		_ => VeloxNeoTune.Wheel.StiffnessOffset
	};

	public static float WheelRadiusMeters( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.RadiusMeters,
		"lada2107" => Lada2107Tune.Wheel.RadiusMeters,
		_ => VeloxNeoTune.Wheel.RadiusMeters
	};

	public static float WheelWidthMeters( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.WidthMeters,
		"lada2107" => Lada2107Tune.Wheel.WidthMeters,
		_ => VeloxNeoTune.Wheel.WidthMeters
	};

	public static float WheelRollingResistanceTorque( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Wheel.RollingResistanceTorque,
		"lada2107" => Lada2107Tune.Wheel.RollingResistanceTorque,
		_ => VeloxNeoTune.Wheel.RollingResistanceTorque
	};

	public static float DownforceStrength( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.Strength,
		"lada2107" => Lada2107Tune.Downforce.Strength,
		_ => VeloxNeoTune.Downforce.Strength
	};

	public static float MaxRollDegrees( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.MaxRollDegrees,
		"lada2107" => Lada2107Tune.Downforce.MaxRollDegrees,
		_ => VeloxNeoTune.Downforce.MaxRollDegrees
	};

	public static float MaxPitchDegrees( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.MaxPitchDegrees,
		"lada2107" => Lada2107Tune.Downforce.MaxPitchDegrees,
		_ => VeloxNeoTune.Downforce.MaxPitchDegrees
	};

	public static float SteeringMaxSteerAngleDeg( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Steering.MaxSteerAngleDeg,
		"lada2107" => Lada2107Tune.Steering.MaxSteerAngleDeg,
		_ => VeloxNeoTune.Steering.MaxSteerAngleDeg
	};

	public static float SteeringCasterDeg( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Steering.CasterDeg,
		"lada2107" => Lada2107Tune.Steering.CasterDeg,
		_ => VeloxNeoTune.Steering.CasterDeg
	};

	public static float BrakesBrakeForce( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Brakes.BrakeForce,
		"lada2107" => Lada2107Tune.Brakes.BrakeForce,
		_ => VeloxNeoTune.Brakes.BrakeForce
	};

	public static float BrakesHandbrakeForce( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Brakes.HandbrakeForce,
		"lada2107" => Lada2107Tune.Brakes.HandbrakeForce,
		_ => VeloxNeoTune.Brakes.HandbrakeForce
	};

	public static bool DownforceABSEnabled( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.ABSEnabled,
		"lada2107" => Lada2107Tune.Downforce.ABSEnabled,
		_ => true
	};

	public static bool DownforceTCSEnabled( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.TCSEnabled,
		"lada2107" => Lada2107Tune.Downforce.TCSEnabled,
		_ => true
	};

	public static bool DownforceAntiRollBarEnabled( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.AntiRollBarEnabled,
		"lada2107" => Lada2107Tune.Downforce.AntiRollBarEnabled,
		_ => VeloxNeoTune.Downforce.AntiRollBarEnabled
	};

	public static bool DownforceCurbAssistEnabled( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Downforce.CurbAssistEnabled,
		"lada2107" => Lada2107Tune.Downforce.CurbAssistEnabled,
		_ => VeloxNeoTune.Downforce.CurbAssistEnabled
	};

	public static float MotorMaxPowerKw( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.MaxPowerKw,
		"lada2107" => Lada2107Tune.Motor.MaxPowerKw,
		_ => VeloxNeoTune.Motor.MaxPowerKw
	};

	public static float MotorRevLimiterRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.RevLimiterRpm,
		"lada2107" => Lada2107Tune.Motor.RevLimiterRpm,
		_ => VeloxNeoTune.Motor.RevLimiterRpm
	};

	public static float MotorInertia( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.Inertia,
		"lada2107" => Lada2107Tune.Motor.Inertia,
		_ => VeloxNeoTune.Motor.Inertia
	};

	public static float MotorEngineLossPercent( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.EngineLossPercent,
		"lada2107" => Lada2107Tune.Motor.EngineLossPercent,
		_ => VeloxNeoTune.Motor.EngineLossPercent
	};

	public static float MotorLossTorqueMult( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.LossTorqueMult,
		"lada2107" => Lada2107Tune.Motor.LossTorqueMult,
		_ => 1f
	};

	public static float MotorIdleRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Motor.IdleRpm,
		"lada2107" => Lada2107Tune.Motor.IdleRpm,
		_ => VeloxNeoTune.Motor.IdleRpm
	};

	public static float GearboxFinalGearRatio( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Gearbox.FinalGearRatio,
		"lada2107" => Lada2107Tune.Gearbox.FinalGearRatio,
		_ => VeloxNeoTune.Gearbox.FinalGearRatio
	};

	public static float GearboxShiftDuration( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Gearbox.ShiftDuration,
		"lada2107" => Lada2107Tune.Gearbox.ShiftDuration,
		_ => VeloxNeoTune.Gearbox.ShiftDuration
	};

	public static float GearboxUpshiftRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Gearbox.UpshiftRpm,
		"lada2107" => Lada2107Tune.Gearbox.UpshiftRpm,
		_ => VeloxNeoTune.Gearbox.UpshiftRpm
	};

	public static float GearboxDownshiftRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Gearbox.DownshiftRpm,
		"lada2107" => Lada2107Tune.Gearbox.DownshiftRpm,
		_ => VeloxNeoTune.Gearbox.DownshiftRpm
	};

	public static float CouplingEngagementRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Coupling.EngagementRpm,
		"lada2107" => Lada2107Tune.Coupling.EngagementRpm,
		_ => VeloxNeoTune.Coupling.EngagementRpm
	};

	public static float CouplingEngagementRange( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Coupling.EngagementRange,
		"lada2107" => Lada2107Tune.Coupling.EngagementRange,
		_ => VeloxNeoTune.Coupling.EngagementRange
	};

	public static float CouplingThrottleEngagementOffsetRpm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Coupling.ThrottleEngagementOffsetRpm,
		"lada2107" => Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm,
		_ => VeloxNeoTune.Coupling.ThrottleEngagementOffsetRpm
	};

	public static float CouplingCreepTorqueNm( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Coupling.CreepTorqueNm,
		"lada2107" => Lada2107Tune.Coupling.CreepTorqueNm,
		_ => VeloxNeoTune.Coupling.CreepTorqueNm
	};

	public static float AeroFrontalCd( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Aero.FrontalCd,
		"lada2107" => Lada2107Tune.Aero.FrontalCd,
		_ => VeloxNeoTune.Aero.FrontalCd
	};

	public static float AeroSideCd( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Aero.SideCd,
		"lada2107" => Lada2107Tune.Aero.SideCd,
		_ => VeloxNeoTune.Aero.SideCd
	};

	public static float AeroMaxDownforceSpeed( string vehicleId ) => vehicleId switch
	{
		KamazTune.VehicleId => KamazTune.Aero.MaxDownforceSpeed,
		"lada2107" => Lada2107Tune.Aero.MaxDownforceSpeed,
		_ => VeloxNeoTune.Aero.MaxDownforceSpeed
	};
}
