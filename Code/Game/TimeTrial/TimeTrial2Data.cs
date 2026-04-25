using System.Collections.Generic;
using System.Collections.ObjectModel;
using Sandbox;

/// <summary> Таймтриал 2: большой круг, финиш = старт. </summary>
public static class TimeTrial2Data
{
	public const string TrialId = "tt_2";

	/// <summary> 42 чекпоинта (0..40 — отрезки трека, 41 — финиш = координаты старта). </summary>
	public static readonly IReadOnlyList<Vector3> CheckpointWorldPositions = new ReadOnlyCollection<Vector3>( new List<Vector3>
	{
		new( -48781.5898f, 120015.18f, -179.017075f ),
		new( -34234.5977f, 118860.867f, -443.657532f ),
		new( -25212.3398f, 118845.43f, -443.658936f ),
		new( -12639.0801f, 118842.508f, -443.657104f ),
		new( -2468.55029f, 118814.805f, -443.660187f ),
		new( 4276.74805f, 118675.109f, -422.065979f ),
		new( 7643.58643f, 117328.672f, -496.921082f ),
		new( 9008.29785f, 113836.703f, -500.308746f ),
		new( 9007.84766f, 103886.422f, 447.26413f ),
		new( 8576.65332f, 91282.4297f, 791.759338f ),
		new( 8734.71387f, 80578.9297f, 862.194214f ),
		new( 8807.5918f, 73831.8594f, 927.414612f ),
		new( 11857.5967f, 60408.1562f, 413.38266f ),
		new( 18360.6426f, 52962.1367f, 349.612335f ),
		new( 27547.1504f, 46797.4297f, 402.043793f ),
		new( 31380.1895f, 40305.3359f, 429.87851f ),
		new( 32811.5039f, 34227.0078f, 428.661896f ),
		new( 33008.9453f, 21547.8457f, 477.225342f ),
		new( 33705.9688f, 9148.30371f, 508.481018f ),
		new( 36554.6367f, -10111.8906f, 816.941223f ),
		new( 34959.7148f, -21647.0469f, 1137.51709f ),
		new( 27287.8184f, -26250.1953f, 2012.44653f ),
		new( 11527.6143f, -24234.623f, 2617.85034f ),
		new( 2911.43701f, -23149.1543f, 2579.99243f ),
		new( -8938.97852f, -20704.6055f, 3002.8501f ),
		new( -17600.5742f, -18876.4062f, 3440.42065f ),
		new( -29461.8047f, -11254.5459f, 3875.85034f ),
		new( -33315.9805f, -1149.84851f, 3810.16968f ),
		new( -36159.5664f, 15447.1787f, 2926.84131f ),
		new( -46595.7539f, 19829.6719f, 2608.29248f ),
		new( -64814.0742f, 19692.9668f, 2434.82446f ),
		new( -78087.0234f, 25405.8105f, 1246.6842f ),
		new( -81429.3594f, 34902.332f, 542.946716f ),
		new( -79381.4688f, 49099.5f, 500.535645f ),
		new( -78884.5469f, 61910.2148f, 538.190613f ),
		new( -79405.1562f, 69469.1172f, 585.360779f ),
		new( -81194.1562f, 80815.7656f, 548.170715f ),
		new( -78876.3125f, 94470.3516f, 517.095886f ),
		new( -78887.6328f, 102422.32f, 460.596985f ),
		new( -75204.1953f, 113371.93f, 494.732727f ),
		new( -66361.3125f, 118134.195f, 424.753418f ),
		new( -52813.5156f, 120519.359f, 21.088295f ),
	} );

	public static readonly IReadOnlyList<Rotation> CheckpointWorldRotations = new ReadOnlyCollection<Rotation>( new List<Rotation>
	{
		Rotation.Parse( "0,-0,-0.819152057,0.57357645" ), // 1
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ), // 2 (default)
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ), // 3 (default)
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ), // 4 (default)
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ), // 5 (default)
		Rotation.Parse( "0,-0,-0.819152057,0.57357645" ), // 6
		Rotation.Parse( "0,-0,-0.965925813,0.258819073" ),// 7
		Rotation.Parse( "-0,0,-1,-4.37113883E-08" ),      // 8
		Rotation.Parse( "-0,0,-1,-4.37113883E-08" ),      // 9
		Rotation.Parse( "-0,0,-1,-4.37113883E-08" ),      // 10
		Rotation.Parse( "-0,0,-1,-4.37113883E-08" ),      // 11
		Rotation.Parse( "-0,0,-1,-4.37113883E-08" ),      // 12
		Rotation.Parse( "0,-0,-0.965925813,0.258819073" ),// 13
		Rotation.Parse( "0,-0,-0.866025448,0.49999997" ), // 14
		Rotation.Parse( "0,-0,-0.939692616,0.342020154" ),// 15
		Rotation.Parse( "0,0,0.965925813,-0.258819044" ), // 16
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),        // 17
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),        // 18
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),        // 19
		Rotation.Parse( "0,0,1,-4.37113883E-08" ),        // 20
		Rotation.Parse( "-0,0,-0.923879564,-0.382683396" ),// 21
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 22
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 23
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 24
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 25
		Rotation.Parse( "0,0,0.5,0.866025388" ),          // 26
		Rotation.Parse( "0,0,0.342020124,0.939692616" ),  // 27
		Rotation.Parse( "0,0,0,1" ),                      // 28
		Rotation.Parse( "0,0,0.382683456,0.923879504" ),  // 29
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 30
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),  // 31
		Rotation.Parse( "0,0,0.382683456,0.923879504" ),  // 32
		Rotation.Parse( "0,0,0,1" ),                      // 33
		Rotation.Parse( "0,0,0,1" ),                      // 34
		Rotation.Parse( "0,0,0,1" ),                      // 35
		Rotation.Parse( "0,0,0,1" ),                      // 36
		Rotation.Parse( "0,-0,-0.173648179,0.98480773" ), // 37
		Rotation.Parse( "0,0,0,1" ),                      // 38
		Rotation.Parse( "0,0,0,1" ),                      // 39
		Rotation.Parse( "0,-0,-0.5,0.866025388" ),        // 40
		Rotation.Parse( "0,-0,-0.642787576,0.766044438" ) // 41
		// 42 (финиш) возьмёт дефолтный 0,0,0.707106769,-0.707106769, так как массив кончается
	} );

	public const float InterCheckpointRadiusMeters = 15f;

	/// <summary> Масштаб корня визуала для промежуточных и финиша (0.1 по запросу). </summary>
	public const float IntermediateCheckpointRootScale = 0.1f;

	/// <summary> Как у промежуточных — 0.1. </summary>
	public const float LastCheckpointRootScale = 0.1f;

	public static int LastCheckpointIndex => CheckpointWorldPositions.Count > 0 ? CheckpointWorldPositions.Count - 1 : -1;
}
