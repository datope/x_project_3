using System;
using System.Text.Json.Serialization;

namespace Lada2108.Audio;

[JsonConverter( typeof( ControllerConverter ) )]
public sealed class Controller
{
	public enum InputTypes
	{
		Throttle,
		RpmFraction,
	}
	public enum OutputTypes
	{
		Volume,
		Pitch,
	}

	public required InputTypes InputParameter { get; set; }
	[Property] public ValueRange InputRange { get; set; }
	public required OutputTypes OutputParameter { get; set; }
	public ValueRange OutputRange { get; set; }
}

public record struct ValueRange
{
	public ValueRange( float inputMin, float inputMax )
	{
		Min = inputMin;
		Max = inputMax;
	}

	[Range( 0, 1 )] public float Min { get; set; }
	[Range( 0, 1 )] public float Max { get; set; }

	public readonly float Remap( float value, float newMin, float newMax )
	{
		var normalized = (value - Min) / (Max - Min);
		return newMin + normalized * (newMax - newMin);
	}
};

