using System.Collections.Generic;
using System.Collections.ObjectModel;
using Sandbox;

/// <summary> Таймтриал 3. </summary>
public static class TimeTrial3Data
{
	public const string TrialId = "tt_3";

	public static readonly IReadOnlyList<Vector3> CheckpointWorldPositions = new ReadOnlyCollection<Vector3>( new List<Vector3>
	{
		new( -19797.998f, 81371.3047f, 352.786285f ),
		new( -15229.4453f, 83874.4375f, 743.232666f ),
		new( -12308.7227f, 86824.5781f, 515.342712f ),
		new( -9523.91797f, 89708.5703f, 459.508087f ),
		new( -8698.25293f, 86290.1484f, 468.983032f ),
		new( -9581.99219f, 81533.9531f, 243.249603f ),
		new( -9051.91406f, 78559.1016f, 151.60585f ),
		new( -5290.25879f, 75696.9141f, -60.3968458f ),
		new( -1270.69336f, 74912.9297f, -44.3502121f ),
		new( 973.679077f, 74771.6875f, -49.9586705789f ),
		new( 976.724426f, 79709.3125f, 41.1189346f ),
		new( 962.632324f, 82725.6719f, 115.168884f ),
		new( 926.172424f, 86590.9375f, 590.745483f ),
		new( 381.872894f, 89752.6875f, 704.779114f ),
		new( -4433.1416f, 93732.75f, 858.983215f ),
		new( -6561.55811f, 95804.3594f, 815.041321f ),
		new( -9277.33105f, 98323.9688f, 508.77301f ),
		new( -10406.2891f, 100538.617f, 578.683838f ),
		new( -13606.7021f, 101833.039f, 422.870789f ),
		new( -18191.2754f, 102486.281f, 225.396088f ),
		new( -19728.3555f, 100903.25f, 82.99321f ),
		new( -19734.918f, 94328.4219f, 121.744736f ),
		new( -20584.7188f, 89351.2891f, 488.222046f ),
		new( -21395.9141f, 85184.5391f, 395.846863f ),
		new( -22164.8008f, 80921.4141f, 340.801849f ),
		new( -23652.8027f, 75251.5625f, 349.823364f ),
		new( -25533.7832f, 69347.6797f, 290.314728f ),
		new( -27470.5996f, 62738.7656f, -51.25694692f )
	} );

	public static readonly IReadOnlyList<Rotation> CheckpointWorldRotations = new ReadOnlyCollection<Rotation>( new List<Rotation>
	{
		Rotation.Parse( "0,-0,-0.5,0.866025388" ),
		Rotation.Parse( "0,-0,-0.5,0.866025388" ),
		Rotation.Parse( "0,-0,-0.342020124,0.939692616" ),
		Rotation.Parse( "0,0,0.98480773,-0.173648193" ),
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),
		Rotation.Parse( "0,0,0.999048233,-0.0436194241" ),
		Rotation.Parse( "0,0,0.965925813,-0.258819044" ),
		Rotation.Parse( "0,-0,-0.766044438,0.642787635" ),
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ), // 9 (не трогаем - дефолт)
		Rotation.Parse( "0,0,0,1" ),
		Rotation.Parse( "0,0,0,1" ),
		Rotation.Parse( "0,0,0,1" ),
		Rotation.Parse( "0,0,0,1" ),
		Rotation.Parse( "0,0,0.258819044,0.965925813" ),
		Rotation.Parse( "0,0,0.42261827,0.906307757" ),
		Rotation.Parse( "0,0,0.382683456,0.923879504" ),
		Rotation.Parse( "0,0,0.258819044,0.965925813" ),
		Rotation.Parse( "0,0,0.5,0.866025388" ),
		Rotation.Parse( "0,0,0.642787576,0.766044438" ),
		Rotation.Parse( "0,0,0.906307817,0.42261824" ),
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),
		Rotation.Parse( "0,0,0.99619472,0.087155804" ),
		Rotation.Parse( "0,0,0.991444826,0.130526245" ),
		Rotation.Parse( "0,0,0.99619472,0.087155804" ),
		Rotation.Parse( "0,0,0.991444826,0.130526245" ),
		Rotation.Parse( "0,0,0.98480773,0.173648223" ),
		Rotation.Parse( "0,0,0.991444826,0.130526245" )
	} );

	public const float InterCheckpointRadiusMeters = 15f;

	public const float IntermediateCheckpointRootScale = 0.1f;

	public const float LastCheckpointRootScale = 0.1f;

	public static int LastCheckpointIndex => CheckpointWorldPositions.Count > 0 ? CheckpointWorldPositions.Count - 1 : -1;
}
