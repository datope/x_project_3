using System.Collections.Generic;
using System.Collections.ObjectModel;
using Sandbox;

/// <summary> Статичные данные таймтриала 1: точки чекпойнтов (мировые координаты сцены). </summary>
public static class TimeTrial1Data
{
	public const string TrialId = "tt_1";

	/// <summary> Девять чекпойнтов по порядку (индексы 0..8, последний — финиш). </summary>
	public static readonly IReadOnlyList<Vector3> CheckpointWorldPositions = new ReadOnlyCollection<Vector3>( new List<Vector3>
	{
		new( 4412.51514f, 107528.828f, 553.532837f ),
		new( 5268.80371f, 107408.688f, 729.453674f ),
		new( 5260.37842f, 106840.359f, 729.453674f ),
		new( 4172.83789f, 106960.938f, 925.98938f ),
		new( 4220.63623f, 107574.625f, 925.989258f ),
		new( 5342.47705f, 107408.086f, 1122.52393f ),
		new( 5288.31641f, 106832.328f, 1122.52393f ),
		new( 4062.8291f, 107045.43f, 1319.05896f ),
		new( 4946.11377f, 105449.25f, 1319.05896f ),
	} );

	/// <summary> Кватернион (x,y,z,w) на чекпоинт; cp4 (индекс 3) — без отдельного значения, Identity; финиш — Identity. </summary>
	public static readonly IReadOnlyList<Rotation> CheckpointWorldRotations = new ReadOnlyCollection<Rotation>( new List<Rotation>
	{
		Rotation.Parse( "0,0,0.766044438,-0.642787635" ),
		Rotation.Parse( "0,0,1,-0.0000000437113883" ),
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),
		Rotation.Identity,
		Rotation.Parse( "0,0,0.707106769,-0.707106769" ),
		Rotation.Parse( "0,0,1,-0.0000000437113883" ),
		Rotation.Parse( "0,0,0.707106769,0.707106769" ),
		Rotation.Parse( "0,0,0.965925813,-0.258819044" ),
		Rotation.Identity,
	} );

	/// <summary> Радиус сферы (индексы 0..7) в метрах. </summary>
	public const float InterCheckpointRadiusMeters = 10f;

	/// <summary> Масштаб корня промежуточных чекпойнтов (как раньше на сцене). </summary>
	public const float IntermediateCheckpointRootScale = 0.03f;

	/// <summary> Масштаб корня финиша — как у «Time trial start» (0.04), визуал + <see cref="TimeTrialFinishMeshTrigger"/> (меш, как спидтрап). </summary>
	public const float LastCheckpointRootScale = 0.04f;

	public static int LastCheckpointIndex => CheckpointWorldPositions.Count > 0 ? CheckpointWorldPositions.Count - 1 : -1;
}
