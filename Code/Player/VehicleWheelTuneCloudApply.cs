using VeloxNeo;
using VeloxNeo.Driving;
using Sandbox;
using Sandbox.Driving;

/// <summary> Copy cloud DTO into <see cref="VeloxNeoWheelTuneData"/> and <see cref="VeloxNeoPowertrainTuneData"/> (Tune HUD fields). </summary>
public static class VehicleWheelTuneCloudApply
{
	public static void CopyTo( VehicleWheelTuneCloudDto src, VeloxNeoWheelTuneData destW, VeloxNeoPowertrainTuneData destPt, VeloxNeoVehicleSoundTuneData destSound = null, VeloxNeoCar destCar = null, VehicleRadio destRadio = null, VeloxNeoChassis destChassis = null )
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
		if ( src.SurfaceResistance.HasValue ) destW.SurfaceResistance = src.SurfaceResistance.Value;
		if ( src.RollingResistanceTorque.HasValue ) destW.RollingResistanceTorque = src.RollingResistanceTorque.Value;

		if ( destPt is not null )
		{
			if ( src.MaxPowerKw.HasValue ) destPt.MaxPowerKw = src.MaxPowerKw.Value;
			if ( src.RevLimiterRpm.HasValue ) destPt.RevLimiterRpm = src.RevLimiterRpm.Value;
			if ( src.EngineInertia.HasValue ) destPt.EngineInertia = src.EngineInertia.Value;
			if ( src.EngineLossPercent.HasValue ) destPt.EngineLossPercent = src.EngineLossPercent.Value;
			if ( src.IdleRpm.HasValue ) destPt.IdleRpm = src.IdleRpm.Value;
			if ( src.LossTorqueMult.HasValue ) destPt.LossTorqueMult = src.LossTorqueMult.Value;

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

		if ( destSound is not null )
		{
			if ( src.HornVolumeMult.HasValue ) destSound.HornVolumeMult = src.HornVolumeMult.Value;
			if ( src.EngineVolumeMult.HasValue ) destSound.EngineVolumeMult = src.EngineVolumeMult.Value;
			if ( src.EnginePitchMult.HasValue ) destSound.EnginePitchMult = src.EnginePitchMult.Value;
			if ( src.RedlineMult.HasValue ) destSound.RedlineMult = src.RedlineMult.Value;
			if ( src.WobbleFrequencyMult.HasValue ) destSound.WobbleFrequencyMult = src.WobbleFrequencyMult.Value;
			if ( src.WobbleStrengthMult.HasValue ) destSound.WobbleStrengthMult = src.WobbleStrengthMult.Value;
			if ( src.LayerHolostieMult.HasValue ) destSound.LayerHolostieMult = src.LayerHolostieMult.Value;
			if ( src.LayerLowRevMult.HasValue ) destSound.LayerLowRevMult = src.LayerLowRevMult.Value;
			if ( src.LayerMidRevMult.HasValue ) destSound.LayerMidRevMult = src.LayerMidRevMult.Value;
			if ( src.LayerHighRevMult.HasValue ) destSound.LayerHighRevMult = src.LayerHighRevMult.Value;
		}

		if ( destCar is not null )
		{
			if ( src.BodyColorR.HasValue && src.BodyColorG.HasValue && src.BodyColorB.HasValue && src.BodyColorA.HasValue )
				destCar.BaseBodyColor = new Color( src.BodyColorR.Value, src.BodyColorG.Value, src.BodyColorB.Value, src.BodyColorA.Value );
			if ( src.BodyRoughness.HasValue ) destCar.BodyRoughness = src.BodyRoughness.Value;
			if ( src.BodyMetalness.HasValue ) destCar.BodyMetalness = src.BodyMetalness.Value;
			if ( src.BodyPaintFade.HasValue ) destCar.BodyPaintFade = src.BodyPaintFade.Value;
			if ( src.IsPearlescent.HasValue )
				destCar.Material = src.IsPearlescent.Value ? VeloxNeo.MaterialTypes.Pearlescent : VeloxNeo.MaterialTypes.Metallic;
			if ( src.WindowTintAlpha.HasValue )
				destCar.GlassTint = new Color( 0f, 0f, 0f, src.WindowTintAlpha.Value );
			if ( src.WheelsColorR.HasValue && src.WheelsColorG.HasValue && src.WheelsColorB.HasValue && src.WheelsColorA.HasValue )
				destCar.WheelsColor = new Color( src.WheelsColorR.Value, src.WheelsColorG.Value, src.WheelsColorB.Value, src.WheelsColorA.Value );
			if ( src.WheelsRoughness.HasValue ) destCar.WheelsRoughness = src.WheelsRoughness.Value;
			if ( src.WheelsMetalness.HasValue ) destCar.WheelsMetalness = src.WheelsMetalness.Value;
			if ( src.LicensePlateText is not null )
				destCar.SetLicensePlateText( src.LicensePlateText );
		}

		if ( destRadio is not null && src.ExteriorRadioVolume.HasValue )
			destRadio.ExteriorVolumeMultiplier = System.Math.Clamp( src.ExteriorRadioVolume.Value, 0f, 5f );

		TuneHudSuspensionRanges tuneHudSusp = null;
		if ( destChassis is not null )
			tuneHudSusp = VehicleTuneHudRanges.Resolve( VehicleCloudId.Resolve( destChassis.GameObject ) ).Suspension;

		if ( destChassis is not null && tuneHudSusp is not null && src.ChassisMassKg.HasValue )
			destChassis.Mass = System.Math.Clamp( src.ChassisMassKg.Value, tuneHudSusp.ChassisMassMin, tuneHudSusp.ChassisMassMax );
		if ( destChassis is not null && tuneHudSusp is not null && src.Downforce.HasValue )
			destChassis.Downforce = System.Math.Clamp( src.Downforce.Value, tuneHudSusp.DownforceMin, tuneHudSusp.DownforceMax );
		if ( destChassis is not null && src.AntiRollBarEnabled.HasValue )
			destChassis.AntiRollBarEnabled = src.AntiRollBarEnabled.Value;
		if ( destChassis is not null && src.CurbAssistEnabled.HasValue )
			destChassis.CurbAssistEnabled = src.CurbAssistEnabled.Value;
		if ( destChassis is not null && tuneHudSusp is not null && src.MaxRollDegrees.HasValue )
			destChassis.MaxRollDegrees = System.Math.Clamp( src.MaxRollDegrees.Value, tuneHudSusp.BodyAngleLimitMin, tuneHudSusp.BodyAngleLimitMax );
		if ( destChassis is not null && tuneHudSusp is not null && src.MaxPitchDegrees.HasValue )
			destChassis.MaxPitchDegrees = System.Math.Clamp( src.MaxPitchDegrees.Value, tuneHudSusp.BodyAngleLimitMin, tuneHudSusp.BodyAngleLimitMax );
		if ( destChassis is not null )
		{
			if ( src.MaxSteerAngle.HasValue ) destChassis.MaxSteerAngle = src.MaxSteerAngle.Value;
			if ( src.Caster.HasValue ) destChassis.Caster = src.Caster.Value;
			if ( src.GripOffset.HasValue ) destChassis.GripOffset = src.GripOffset.Value;
			if ( src.BrakeForce.HasValue ) destChassis.BrakeForce = src.BrakeForce.Value;
			if ( src.HandbrakeForce.HasValue ) destChassis.HandbrakeForce = src.HandbrakeForce.Value;
		}

		if ( destChassis is not null && destChassis.Differential is { IsValid: true } )
		{
			if ( src.DifferentialType.HasValue ) destChassis.Differential.Type = src.DifferentialType.Value;
			if ( src.DifferentialBiasAB.HasValue ) destChassis.Differential.BiasAB = System.Math.Clamp( src.DifferentialBiasAB.Value, 0f, 1f );
			if ( src.DifferentialStiffness.HasValue ) destChassis.Differential.Stiffness = System.Math.Clamp( src.DifferentialStiffness.Value, 0f, 1f );
			if ( src.DifferentialPowerRamp.HasValue ) destChassis.Differential.PowerRamp = System.Math.Clamp( src.DifferentialPowerRamp.Value, 0f, 1f );
			if ( src.DifferentialCoastRamp.HasValue ) destChassis.Differential.CoastRamp = System.Math.Clamp( src.DifferentialCoastRamp.Value, 0f, 1f );
			if ( src.DifferentialSlipTorque.HasValue ) destChassis.Differential.SlipTorque = System.Math.Max( 0f, src.DifferentialSlipTorque.Value );
		}
	}

	public static VehicleWheelTuneCloudDto FromVehicle( VeloxNeoWheelTuneData w, VeloxNeoPowertrainTuneData pt, VeloxNeoVehicleSoundTuneData sound = null, VeloxNeoCar car = null, VehicleRadio radio = null, VeloxNeoChassis chassis = null )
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
			Width                = w.Width,
			SurfaceResistance    = w.SurfaceResistance,
			RollingResistanceTorque = w.RollingResistanceTorque
		};

		if ( chassis is not null )
		{
			dto.MaxSteerAngle = chassis.MaxSteerAngle;
			dto.Caster = chassis.Caster;
			dto.GripOffset = chassis.GripOffset;
			dto.BrakeForce = chassis.BrakeForce;
			dto.HandbrakeForce = chassis.HandbrakeForce;

			if ( chassis.Differential is { IsValid: true } )
			{
				dto.DifferentialType = chassis.Differential.Type;
				dto.DifferentialBiasAB = chassis.Differential.BiasAB;
				dto.DifferentialStiffness = chassis.Differential.Stiffness;
				dto.DifferentialPowerRamp = chassis.Differential.PowerRamp;
				dto.DifferentialCoastRamp = chassis.Differential.CoastRamp;
				dto.DifferentialSlipTorque = chassis.Differential.SlipTorque;
			}
		}

		if ( pt is not null )
		{
			dto.MaxPowerKw = pt.MaxPowerKw;
			dto.RevLimiterRpm = pt.RevLimiterRpm;
			dto.EngineInertia = pt.EngineInertia;
			dto.EngineLossPercent = pt.EngineLossPercent;
			dto.IdleRpm = pt.IdleRpm;
			dto.LossTorqueMult = pt.LossTorqueMult;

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

		if ( sound is not null )
		{
			dto.HornVolumeMult = sound.HornVolumeMult;
			dto.EngineVolumeMult = sound.EngineVolumeMult;
			dto.EnginePitchMult = sound.EnginePitchMult;
			dto.RedlineMult = sound.RedlineMult;
			dto.WobbleFrequencyMult = sound.WobbleFrequencyMult;
			dto.WobbleStrengthMult = sound.WobbleStrengthMult;
			dto.LayerHolostieMult = sound.LayerHolostieMult;
			dto.LayerLowRevMult = sound.LayerLowRevMult;
			dto.LayerMidRevMult = sound.LayerMidRevMult;
			dto.LayerHighRevMult = sound.LayerHighRevMult;
		}

		if ( car is not null )
		{
			var bc = car.BaseBodyColor;
			dto.BodyColorR = bc.r;
			dto.BodyColorG = bc.g;
			dto.BodyColorB = bc.b;
			dto.BodyColorA = bc.a;
			dto.BodyRoughness = car.BodyRoughness;
			dto.BodyMetalness = car.BodyMetalness;
			dto.BodyPaintFade = car.BodyPaintFade;
			dto.IsPearlescent = car.Material == VeloxNeo.MaterialTypes.Pearlescent;
			dto.WindowTintAlpha = car.GlassTint.a;
			var wc = car.WheelsColor;
			dto.WheelsColorR = wc.r;
			dto.WheelsColorG = wc.g;
			dto.WheelsColorB = wc.b;
			dto.WheelsColorA = wc.a;
			dto.WheelsRoughness = car.WheelsRoughness;
			dto.WheelsMetalness = car.WheelsMetalness;
			dto.LicensePlateText = VeloxNeoCar.NormalizeLicensePlateText( car.LicensePlateText );
		}

		if ( radio is not null )
			dto.ExteriorRadioVolume = radio.ExteriorVolumeMultiplier;

		if ( chassis is not null )
		{
			dto.ChassisMassKg = chassis.Mass;
			dto.Downforce = chassis.Downforce;
			dto.AntiRollBarEnabled = chassis.AntiRollBarEnabled;
			dto.CurbAssistEnabled = chassis.CurbAssistEnabled;
			dto.MaxRollDegrees = chassis.MaxRollDegrees;
			dto.MaxPitchDegrees = chassis.MaxPitchDegrees;
		}

		return dto;
	}
}
