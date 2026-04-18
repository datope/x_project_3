using Lada2108;

/// <summary> Copy cloud DTO into <see cref="Lada2108WheelTuneData"/> (Tune HUD fields). </summary>
public static class VehicleWheelTuneCloudApply
{
	public static void CopyTo( VehicleWheelTuneCloudDto src, Lada2108WheelTuneData dest )
	{
		dest.SpringStiffness      = src.SpringStiffness;
		dest.ReboundStiffness     = src.ReboundStiffness;
		dest.CompressionStiffness = src.CompressionStiffness;
		dest.RestLength           = src.RestLength;
		dest.GripMult             = src.GripMult;
		dest.PeakForwardFriction  = src.PeakForwardFriction;
		dest.PeakSideFriction     = src.PeakSideFriction;
		dest.TraceHubDropMeters   = src.TraceHubDropMeters;
		dest.StiffnessOffset      = src.StiffnessOffset;
		dest.Radius               = src.Radius;
		dest.Width                = src.Width;
	}

	public static VehicleWheelTuneCloudDto FromWheelData( Lada2108WheelTuneData w )
	{
		return new VehicleWheelTuneCloudDto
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
	}
}
