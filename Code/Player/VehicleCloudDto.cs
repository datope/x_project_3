using System.Collections.Generic;
using System.Text.Json.Serialization;

/// <summary> Serialized JSON under vehicle_tunes[vehicleId] — mirrors Tune HUD sliders / <see cref="Lada2108.Lada2108WheelTuneData"/> subset. </summary>
public sealed class VehicleWheelTuneCloudDto
{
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
}

/// <summary> Serialized JSON under vehicle_dragy[vehicleId] — best times in seconds (lower = better). </summary>
public sealed class VehicleDragyCloudDto
{
	[JsonPropertyName( "0_60" )] public float? Zero60 { get; set; }
	[JsonPropertyName( "0_100" )] public float? Zero100 { get; set; }
	[JsonPropertyName( "0_200" )] public float? Zero200 { get; set; }
	[JsonPropertyName( "0_300" )] public float? Zero300 { get; set; }
}
