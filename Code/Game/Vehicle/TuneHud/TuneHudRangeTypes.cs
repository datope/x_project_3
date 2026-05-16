/// <summary> Slider min/max/step for Suspension tab in tune HUD — per vehicle via <see cref="VehicleTuneHudRanges"/>. </summary>
public sealed class TuneHudSuspensionRanges
{
	public float SpringMin { get; init; }
	public float SpringMax { get; init; }
	public float SpringStep { get; init; }

	public float ReboundMin { get; init; }
	public float ReboundMax { get; init; }
	public float ReboundStep { get; init; }

	public float CompressionMin { get; init; }
	public float CompressionMax { get; init; }
	public float CompressionStep { get; init; }

	public float RideHeightMin { get; init; }
	public float RideHeightMax { get; init; }
	public float RideHeightStep { get; init; }

	public float GripMin { get; init; }
	public float GripMax { get; init; }
	public float GripStep { get; init; }

	public float PeakForwardMin { get; init; }
	public float PeakForwardMax { get; init; }
	public float PeakForwardStep { get; init; }

	public float PeakSideMin { get; init; }
	public float PeakSideMax { get; init; }
	public float PeakSideStep { get; init; }

	public float HubDropMin { get; init; }
	public float HubDropMax { get; init; }
	public float HubDropStep { get; init; }

	public float StiffnessOffsetMin { get; init; }
	public float StiffnessOffsetMax { get; init; }
	public float StiffnessOffsetStep { get; init; }

	public float RadiusMin { get; init; }
	public float RadiusMax { get; init; }
	public float RadiusStep { get; init; }

	public float WidthMin { get; init; }
	public float WidthMax { get; init; }
	public float WidthStep { get; init; }

	public float RollingResistanceTorqueMin { get; init; }
	public float RollingResistanceTorqueMax { get; init; }
	public float RollingResistanceTorqueStep { get; init; }

	public float ChassisMassMin { get; init; }
	public float ChassisMassMax { get; init; }
	public float ChassisMassStep { get; init; }

	public float DownforceMin { get; init; }
	public float DownforceMax { get; init; }
	public float DownforceStep { get; init; }

	public float BodyAngleLimitMin { get; init; }
	public float BodyAngleLimitMax { get; init; }
	public float BodyAngleLimitStep { get; init; }

	public float MaxSteerAngleMin { get; init; }
	public float MaxSteerAngleMax { get; init; }
	public float MaxSteerAngleStep { get; init; }

	public float CasterMin { get; init; }
	public float CasterMax { get; init; }
	public float CasterStep { get; init; }

	public float GripBalanceMin { get; init; }
	public float GripBalanceMax { get; init; }
	public float GripBalanceStep { get; init; }

	public float BrakeForceMin { get; init; }
	public float BrakeForceMax { get; init; }
	public float BrakeForceStep { get; init; }

	public float HandbrakeForceMin { get; init; }
	public float HandbrakeForceMax { get; init; }
	public float HandbrakeForceStep { get; init; }

	public float DiffBiasMin { get; init; }
	public float DiffBiasMax { get; init; }
	public float DiffBiasStep { get; init; }

	public float DiffStiffnessMin { get; init; }
	public float DiffStiffnessMax { get; init; }
	public float DiffStiffnessStep { get; init; }

	public float DiffRampMin { get; init; }
	public float DiffRampMax { get; init; }
	public float DiffRampStep { get; init; }

	public float DiffSlipTorqueMin { get; init; }
	public float DiffSlipTorqueMax { get; init; }
	public float DiffSlipTorqueStep { get; init; }
}

/// <summary> Slider min/max/step for Powertrain tab — per vehicle. </summary>
public sealed class TuneHudPowertrainRanges
{
	public float MaxPowerKwMin { get; init; }
	public float MaxPowerKwMax { get; init; }
	public float MaxPowerKwStep { get; init; }

	public float RevLimiterRpmMin { get; init; }
	public float RevLimiterRpmMax { get; init; }
	public float RevLimiterRpmStep { get; init; }

	public float EngineInertiaMin { get; init; }
	public float EngineInertiaMax { get; init; }
	public float EngineInertiaStep { get; init; }

	public float EngineLossPercentMin { get; init; }
	public float EngineLossPercentMax { get; init; }
	public float EngineLossPercentStep { get; init; }

	public float IdleRpmMin { get; init; }
	public float IdleRpmMax { get; init; }
	public float IdleRpmStep { get; init; }

	public float LossTorqueMultMin { get; init; }
	public float LossTorqueMultMax { get; init; }
	public float LossTorqueMultStep { get; init; }

	public float FinalGearRatioMin { get; init; }
	public float FinalGearRatioMax { get; init; }
	public float FinalGearRatioStep { get; init; }

	public float ShiftDurationMin { get; init; }
	public float ShiftDurationMax { get; init; }
	public float ShiftDurationStep { get; init; }

	public float UpshiftRpmMin { get; init; }
	public float UpshiftRpmMax { get; init; }
	public float UpshiftRpmStep { get; init; }

	public float DownshiftRpmMin { get; init; }
	public float DownshiftRpmMax { get; init; }
	public float DownshiftRpmStep { get; init; }

	public float EngagementRpmMin { get; init; }
	public float EngagementRpmMax { get; init; }
	public float EngagementRpmStep { get; init; }

	public float EngagementRangeMin { get; init; }
	public float EngagementRangeMax { get; init; }
	public float EngagementRangeStep { get; init; }

	public float ThrottleEngagementOffsetRpmMin { get; init; }
	public float ThrottleEngagementOffsetRpmMax { get; init; }
	public float ThrottleEngagementOffsetRpmStep { get; init; }

	public float CreepTorqueNmMin { get; init; }
	public float CreepTorqueNmMax { get; init; }
	public float CreepTorqueNmStep { get; init; }

	public float FrontalCdMin { get; init; }
	public float FrontalCdMax { get; init; }
	public float FrontalCdStep { get; init; }

	public float SideCdMin { get; init; }
	public float SideCdMax { get; init; }
	public float SideCdStep { get; init; }

	public float MaxDownforceSpeedMin { get; init; }
	public float MaxDownforceSpeedMax { get; init; }
	public float MaxDownforceSpeedStep { get; init; }
}

/// <summary> Full tune HUD bounds for one vehicle + max kW cap per tune stage index 0..5 (HUD rounds caps to 10 metric hp via <see cref="VehicleTuneHudRanges.GetMaxPowerKwCap"/>). </summary>
public sealed class VehicleTuneHudRangeProfile
{
	public required TuneHudSuspensionRanges Suspension { get; init; }
	public required TuneHudPowertrainRanges Powertrain { get; init; }
	public required float[] MaxPowerKwByTuneStage { get; init; }
}
