using System;

namespace SimDrive;

/// <summary> Pacejka-style lateral force curve (embedded defaults; no external asset required). </summary>
public sealed class TireFrictionCurve
{
	public static TireFrictionCurve Default { get; } = new TireFrictionCurve();

	private float _peakSlip = -1;

	public float B { get; set; } = 10.86f;
	public float C { get; set; } = 2.15f;
	public float D { get; set; } = 0.933f;
	public float E { get; set; } = 0.992f;

	public float GetPeakSlip()
	{
		if ( _peakSlip < 0f )
			_peakSlip = CalcPeakSlip();
		return _peakSlip;
	}

	public float Evaluate( float t ) => D * MathF.Sin( C * MathF.Atan( B * t - E * (B * t - MathF.Atan( B * t )) ) );

	float CalcPeakSlip()
	{
		float bestSlip = 0f;
		float yMax = 0f;
		for ( float i = 0f; i < 1f; i += 0.01f )
		{
			float y = Evaluate( i );
			if ( y > yMax )
			{
				yMax = y;
				bestSlip = i;
			}
		}
		return bestSlip;
	}
}
