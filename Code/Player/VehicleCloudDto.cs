using System.Collections.Generic;
using System.Text.Json.Serialization;

/// <summary> Serialized JSON under vehicle_tunes[vehicleId] — mirrors Tune HUD sliders / <see cref="VeloxNeo.VeloxNeoWheelTuneData"/> subset. </summary>
public sealed class VehicleWheelTuneCloudDto
{
	/// <summary> Null = legacy tune saved before stage limits. 0 = Stock, 1-5 = active stage at save time. </summary>
	[JsonPropertyName( "tuneStage" )]
	public int? TuneStage { get; set; }

	public float SpringStiffness { get; set; }
	public float ReboundStiffness { get; set; }
	public float CompressionStiffness { get; set; }
	public float RestLength { get; set; }
	public float GripMult { get; set; }
	public float PeakForwardFriction { get; set; }
	public float PeakSideFriction { get; set; }
	public float TraceHubDropMeters { get; set; }
	public float StiffnessOffset { get; set; }
	public float Radius { get; set; }
	public float Width { get; set; }
	public float? SurfaceResistance { get; set; }
	public float? RollingResistanceTorque { get; set; }
	public float? MaxSteerAngle { get; set; }
	public float? Caster { get; set; }
	public float? GripOffset { get; set; }
	public float? BrakeForce { get; set; }
	public float? HandbrakeForce { get; set; }

	/// <summary> Chassis body mass in kg (maps to VeloxNeoBase.Mass). </summary>
	public float? ChassisMassKg { get; set; }

	// Chassis downforce
	public float? Downforce { get; set; }
	public bool? AntiRollBarEnabled { get; set; }
	public bool? CurbAssistEnabled { get; set; }
	public float? MaxRollDegrees { get; set; }
	public float? MaxPitchDegrees { get; set; }
	public VeloxNeo.Differential.DifferentialType? DifferentialType { get; set; }
	public float? DifferentialBiasAB { get; set; }
	public float? DifferentialStiffness { get; set; }
	public float? DifferentialPowerRamp { get; set; }
	public float? DifferentialCoastRamp { get; set; }
	public float? DifferentialSlipTorque { get; set; }

	// Powertrain - Engine
	public float? MaxPowerKw { get; set; }
	public float? RevLimiterRpm { get; set; }
	public float? EngineInertia { get; set; }
	public float? EngineLossPercent { get; set; }
	public float? IdleRpm { get; set; }
	public float? LossTorqueMult { get; set; }

	// Powertrain - Transmission
	public VeloxNeo.Transmission.TransmissionShiftType? TransmissionType { get; set; }
	public bool? IsSequential { get; set; }
	public float? FinalGearRatio { get; set; }
	public float? ShiftDuration { get; set; }
	public float? UpshiftRpm { get; set; }
	public float? DownshiftRpm { get; set; }

	// Powertrain - Clutch
	public float? EngagementRpm { get; set; }
	public float? EngagementRange { get; set; }
	public float? ThrottleEngagementOffsetRpm { get; set; }
	public float? CreepTorqueNm { get; set; }

	// Powertrain - Aerodynamics
	public float? FrontalCd { get; set; }
	public float? SideCd { get; set; }
	public float? MaxDownforceSpeed { get; set; }

	// Vehicle SFX (gudok + motor stream)
	public float? HornVolumeMult { get; set; }
	public float? EngineVolumeMult { get; set; }
	public float? EnginePitchMult { get; set; }
	public float? RedlineMult { get; set; }
	public float? WobbleFrequencyMult { get; set; }
	public float? WobbleStrengthMult { get; set; }
	public float? LayerHolostieMult { get; set; }
	public float? LayerLowRevMult { get; set; }
	public float? LayerMidRevMult { get; set; }
	public float? LayerHighRevMult { get; set; }

	// Exterior cosmetics (VeloxNeoCar) + 3D radio volume (VehicleRadio)
	public float? BodyColorR { get; set; }
	public float? BodyColorG { get; set; }
	public float? BodyColorB { get; set; }
	public float? BodyColorA { get; set; }
	public float? BodyRoughness { get; set; }
	public float? BodyMetalness { get; set; }
	public float? BodyPaintFade { get; set; }
	public bool? IsPearlescent { get; set; }
	public float? WindowTintAlpha { get; set; }
	public float? WheelsColorR { get; set; }
	public float? WheelsColorG { get; set; }
	public float? WheelsColorB { get; set; }
	public float? WheelsColorA { get; set; }
	public float? WheelsRoughness { get; set; }
	public float? WheelsMetalness { get; set; }
	public string LicensePlateText { get; set; }
	public float? ExteriorRadioVolume { get; set; }
}

/// <summary> One saved tune preset slot in <c>vehicle_tune_presets</c>. </summary>
public sealed class VehicleTunePresetCloudDto
{
	public string VehicleId { get; set; } = "";
	public int Slot { get; set; }
	public string Name { get; set; } = "";
	/// <summary> Null = legacy/out-of-stage preset. 0 = Stock, 1-5 = computed stage needed by the saved values. </summary>
	public int? TuneStage { get; set; }
	public VehicleWheelTuneCloudDto Tune { get; set; } = new();
}

/// <summary> Serialized JSON under vehicle_dragy[vehicleId] — best times in seconds (lower = better). </summary>
public sealed class VehicleDragyCloudDto
{
	[JsonPropertyName( "0_60" )] public float? Zero60 { get; set; }
	[JsonPropertyName( "0_100" )] public float? Zero100 { get; set; }
	[JsonPropertyName( "0_200" )] public float? Zero200 { get; set; }
	[JsonPropertyName( "0_300" )] public float? Zero300 { get; set; }
	[JsonPropertyName( "0_400" )] public float? Zero400 { get; set; }
	[JsonPropertyName( "0_500" )] public float? Zero500 { get; set; }
}

/// <summary> Serialized JSON under speedtrap_records[trapId] — max speed + car that set the PB (как dragy привязан к тачке). </summary>
public sealed class SpeedtrapRecordCloudDto
{
	public float SpeedKmh { get; set; }

	/// <summary> <see cref="VehicleCloudId.Resolve"/> string, e.g. <c>lada2107</c>. </summary>
	public string VehicleId { get; set; } = "";
}

/// <summary> Serialized JSON under time_trial_records[trialId] — best total (lower = better) + cumulative splits at each CP. </summary>
public sealed class TimeTrialPbCloudDto
{
	public float TotalSeconds { get; set; }

	public List<float> Splits { get; set; } = new();

	/// <summary> Car that set this PB (<see cref="VehicleCloudId.Resolve"/>). </summary>
	public string VehicleId { get; set; } = "";
}

/// <summary> Serialized JSON under drag_records[recordId] — best drag total + cumulative distance splits. </summary>
public sealed class DragRecordCloudDto
{
	public float TotalSeconds { get; set; }

	public List<float> Splits { get; set; } = new();

	public string DistanceKey { get; set; } = "";

	/// <summary> Car that set this PB (<see cref="VehicleCloudId.Resolve"/>). </summary>
	public string VehicleId { get; set; } = "";
}

/// <summary> Serialized JSON under skill_chain_record — highest completed chain score for the player. </summary>
public sealed class SkillChainRecordCloudDto
{
	public long Score { get; set; }

	public float Multiplier { get; set; }

	public int EventsCount { get; set; }

	public long Money { get; set; }

	/// <summary> Car that set this PB (<see cref="VehicleCloudId.Resolve"/>). </summary>
	public string VehicleId { get; set; } = "";
}

/// <summary> Serialized JSON under taxi_stats — accumulated taxi statistics per player. </summary>
public sealed class TaxiStatsCloudDto
{
	/// <summary> Total completed taxi rides. </summary>
	public int Trips { get; set; }

	/// <summary> Total money earned from taxi (sum of all payouts). </summary>
	public long TotalEarned { get; set; }

	/// <summary> Average passenger rating (1-5). </summary>
	public float AverageRating { get; set; }
}

/// <summary> Serialized JSON under trucker_stats — accumulated truck job statistics per player. </summary>
public sealed class TruckerStatsCloudDto
{
	/// <summary> Total cargo props delivered to unloading points. </summary>
	public int DeliveredCargo { get; set; }

	/// <summary> Total successfully completed truck jobs. </summary>
	public int SuccessfulJobs { get; set; }

	/// <summary> Total failed or cancelled truck jobs. </summary>
	public int FailedJobs { get; set; }

	/// <summary> Total money earned from successful truck jobs. </summary>
	public long TotalEarned { get; set; }
}
