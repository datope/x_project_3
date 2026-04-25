using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Sandbox;

/// <summary> Static data for the main drag strip. Distances are measured from <see cref="StartWorldPosition"/> along the straight. </summary>
public static class DragData
{
	public const string DragId = "drag_main";

	public static readonly Vector3 StartWorldPosition = new( -38303.4297f, 118470.211f, -20.217992455f );
	public static readonly Vector3 EndWorldPosition = new( -5674.22803f, 118470.211f, -0.231689081f );
	public static readonly Rotation GateWorldRotation = Rotation.FromYaw( 90f );
	public static readonly Vector3 OneEighthGateWorldPosition = new( -30383.4297f, 118496.211f, -20f );
	public static readonly Vector3 OneQuarterGateWorldPosition = new( -22463.4297f, 118495.211f, -20f );
	public static readonly Vector3 OneHalfGateWorldPosition = new( -6623.42969f, 118494.211f, -20f );

	public const float MileUnits = 63360f;
	public const float OneEighthMileUnits = MileUnits / 8f;
	public const float OneQuarterMileUnits = MileUnits / 4f;
	public const float OneHalfMileUnits = MileUnits / 2f;

	public const float StartRootScale = 0.06f;
	public static readonly Vector3 GateRootScale = new( 2.70000005f, 2.74000001f, 1f );

	// Re-export for backwards compatibility — tune in <see cref="StartCountdownData" />.
	public const string CountdownSoundPath = StartCountdownData.SoundPath;
	public const float CountdownThreeAt = StartCountdownData.ThreeAt;
	public const float CountdownTwoAt = StartCountdownData.TwoAt;
	public const float CountdownOneAt = StartCountdownData.OneAt;
	public const float CountdownGoAt = StartCountdownData.GoAt;
	public const float CountdownReleaseAt = StartCountdownData.ReleaseAt;
	public const float CountdownFadeSeconds = StartCountdownData.FadeSeconds;

	private static readonly IReadOnlyList<DragDistance> Distances = new ReadOnlyCollection<DragDistance>( new[]
	{
		DragDistance.OneEighth,
		DragDistance.OneQuarter,
		DragDistance.OneHalf
	} );

	public static IReadOnlyList<DragDistance> AllDistances => Distances;

	public static string GetDistanceKey( DragDistance distance )
	{
		return distance switch
		{
			DragDistance.OneEighth => "1_8",
			DragDistance.OneQuarter => "1_4",
			DragDistance.OneHalf => "1_2",
			_ => "1_4"
		};
	}

	public static string GetRecordId( DragDistance distance )
	{
		return $"{DragId}_{GetDistanceKey( distance )}";
	}

	public static string GetDistanceLabel( DragDistance distance )
	{
		return distance switch
		{
			DragDistance.OneEighth => "1/8 mile",
			DragDistance.OneQuarter => "1/4 mile",
			DragDistance.OneHalf => "1/2 mile",
			_ => "1/4 mile"
		};
	}

	public static IReadOnlyList<Vector3> GetGatePositions( DragDistance distance )
	{
		var result = new List<Vector3>();
		result.Add( OneEighthGateWorldPosition );

		if ( distance is DragDistance.OneQuarter or DragDistance.OneHalf )
			result.Add( OneQuarterGateWorldPosition );

		if ( distance == DragDistance.OneHalf )
			result.Add( OneHalfGateWorldPosition );

		return result;
	}

	public static string GetGateLabel( DragDistance distance, int gateIndex )
	{
		if ( gateIndex <= 0 )
			return "1/8 mile";

		if ( distance == DragDistance.OneQuarter )
			return "1/4 mile";

		return gateIndex switch
		{
			1 => "1/4 mile",
			2 => "1/2 mile",
			_ => GetDistanceLabel( distance )
		};
	}

	public static int GetGateCount( DragDistance distance ) => GetGatePositions( distance ).Count;
}
