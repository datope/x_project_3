using Sandbox;

namespace Lada2108;

public sealed class StreamParameters
{
	/// <summary>Base pitch multiplier</summary>
	[Property, Range( 0.1f, 2.0f )]
	public float Pitch { get; set; } = 1.0f;

	/// <summary>Base volume level</summary>
	[Property, Range( 0.0f, 2.0f )]
	public float Volume { get; set; } = 1.0f;

	/// <summary>Vibration frequency at max RPM</summary>
	[Property, Range( 1f, 100f )]
	public float RedlineFrequency { get; set; } = 55.0f;

	/// <summary>Vibration intensity at max RPM</summary>
	[Property, Range( 0.0f, 1.0f )]
	public float RedlineStrength { get; set; } = 0.2f;

	/// <summary>Idle vibration frequency</summary>
	[Property, Range( 1f, 50f )]
	public float WobbleFrequency { get; set; } = 25.0f;

	/// <summary>Idle vibration intensity</summary>
	[Property, Range( 0.0f, 0.5f )]
	public float WobbleStrength { get; set; } = 0.13f;
}
