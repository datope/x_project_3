using Lada2108;

/// <summary> Copy cloud DTO into <see cref="Lada2108WheelTuneData"/> and <see cref="Lada2108PowertrainTuneData"/> (Tune HUD fields). </summary>
public static class VehicleWheelTuneCloudApply
{
	public static void CopyTo( VehicleWheelTuneCloudDto src, Lada2108WheelTuneData destW, Lada2108PowertrainTuneData destPt )
	{
		destW.SpringStiffness      = src.SpringStiffness;
		destW.ReboundStiffness     = src.ReboundStiffness;
		destW.CompressionStiffness = src.CompressionStiffness;
		destW.RestLength           = src.RestLength;
		destW.GripMult             = src.GripMult;
		destW.PeakForwardFriction  = src.PeakForwardFriction;
		destW.PeakSideFriction     = src.PeakSideFriction;
		destW.TraceHubDropMeters   = src.TraceHubDropMeters;
		destW.StiffnessOffset      = src.StiffnessOffset;
		destW.Radius               = src.Radius;
		destW.Width                = src.Width;

		if ( destPt is not null )
		{
			if ( src.MaxPowerKw.HasValue ) destPt.MaxPowerKw = src.MaxPowerKw.Value;
			if ( src.RevLimiterRpm.HasValue ) destPt.RevLimiterRpm = src.RevLimiterRpm.Value;
			if ( src.EngineInertia.HasValue ) destPt.EngineInertia = src.EngineInertia.Value;
			if ( src.EngineLossPercent.HasValue ) destPt.EngineLossPercent = src.EngineLossPercent.Value;
			if ( src.IdleRpm.HasValue ) destPt.IdleRpm = src.IdleRpm.Value;

			if ( src.TransmissionType.HasValue ) destPt.TransmissionType = src.TransmissionType.Value;
			if ( src.IsSequential.HasValue ) destPt.IsSequential = src.IsSequential.Value;
			if ( src.FinalGearRatio.HasValue ) destPt.FinalGearRatio = src.FinalGearRatio.Value;
			if ( src.ShiftDuration.HasValue ) destPt.ShiftDuration = src.ShiftDuration.Value;
			if ( src.UpshiftRpm.HasValue ) destPt.UpshiftRpm = src.UpshiftRpm.Value;
			if ( src.DownshiftRpm.HasValue ) destPt.DownshiftRpm = src.DownshiftRpm.Value;

			if ( src.EngagementRpm.HasValue ) destPt.EngagementRpm = src.EngagementRpm.Value;
			if ( src.EngagementRange.HasValue ) destPt.EngagementRange = src.EngagementRange.Value;
			if ( src.ThrottleEngagementOffsetRpm.HasValue ) destPt.ThrottleEngagementOffsetRpm = src.ThrottleEngagementOffsetRpm.Value;
			if ( src.CreepTorqueNm.HasValue ) destPt.CreepTorqueNm = src.CreepTorqueNm.Value;

			if ( src.FrontalCd.HasValue ) destPt.FrontalCd = src.FrontalCd.Value;
			if ( src.SideCd.HasValue ) destPt.SideCd = src.SideCd.Value;
			if ( src.MaxDownforceSpeed.HasValue ) destPt.MaxDownforceSpeed = src.MaxDownforceSpeed.Value;
		}
	}

	public static VehicleWheelTuneCloudDto FromVehicle( Lada2108WheelTuneData w, Lada2108PowertrainTuneData pt )
	{
		var dto = new VehicleWheelTuneCloudDto
		{
			SpringStiffness      = w.SpringStiffness,
			ReboundStiffness     = w.ReboundStiffness,
			CompressionStiffness = w.CompressionStiffness,
			RestLength           = w.RestLength,
			GripMult             = w.GripMult,
			PeakForwardFriction  = w.PeakForwardFriction,
			PeakSideFriction     = w.PeakSideFriction,
			TraceHubDropMeters   = w.TraceHubDropMeters,
			StiffnessOffset      = w.StiffnessOffset,
			Radius               = w.Radius,
			Width                = w.Width
		};

		if ( pt is not null )
		{
			dto.MaxPowerKw = pt.MaxPowerKw;
			dto.RevLimiterRpm = pt.RevLimiterRpm;
			dto.EngineInertia = pt.EngineInertia;
			dto.EngineLossPercent = pt.EngineLossPercent;
			dto.IdleRpm = pt.IdleRpm;

			dto.TransmissionType = pt.TransmissionType;
			dto.IsSequential = pt.IsSequential;
			dto.FinalGearRatio = pt.FinalGearRatio;
			dto.ShiftDuration = pt.ShiftDuration;
			dto.UpshiftRpm = pt.UpshiftRpm;
			dto.DownshiftRpm = pt.DownshiftRpm;

			dto.EngagementRpm = pt.EngagementRpm;
			dto.EngagementRange = pt.EngagementRange;
			dto.ThrottleEngagementOffsetRpm = pt.ThrottleEngagementOffsetRpm;
			dto.CreepTorqueNm = pt.CreepTorqueNm;

			dto.FrontalCd = pt.FrontalCd;
			dto.SideCd = pt.SideCd;
			dto.MaxDownforceSpeed = pt.MaxDownforceSpeed;
		}

		return dto;
	}
}
