using Sandbox;

/// <summary>
/// Плавающий ключ над тюншопом: вращение вокруг вертикали и лёгкое покачивание по Z.
/// Позиция задаётся трансформом объекта в сцене (или в инспекторе).
/// </summary>
[Title( "Tuneshop floating wrench" )]
[Category( "Map" )]
[Icon( "hardware" )]
public sealed class TuneshopFloatingWrench : Component
{
	private const string DefaultModelPath = "models/map/wrench.vmdl";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	/// <summary>Масштаб меша (равномерно по осям).</summary>
	[Property, Group( "Model" )] public float ModelScale { get; set; } = 10f;

	[Property, Group( "Spin" )] public float SpinSpeedDegPerSec { get; set; } = 45f;

	[Property, Group( "Bob" )] public float BobAmplitude { get; set; } = 40f;

	[Property, Group( "Bob" )] public float BobSpeed { get; set; } = 1.2f;

	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	private GameObject _visual;
	private ModelRenderer _mr;
	private float _yawDeg;

	protected override void OnStart()
	{
		_visual = new GameObject( true, "wrench_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );
		_visual.LocalScale = ModelScale;
	}

	protected override void OnUpdate()
	{
		if ( !_visual.IsValid() )
			return;

		if ( Scene.IsEditor && !Game.IsPlaying )
		{
			_mr.Enabled = true;
		}
		else
		{
			var cam = Scene.Camera;
			if ( cam.IsValid() )
			{
				var maxSq = MaxRenderDistance * MaxRenderDistance;
				var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
				_mr.Enabled = distSq < maxSq;
			}
		}

		if ( !_mr.Enabled )
			return;

		_yawDeg += SpinSpeedDegPerSec * Time.Delta;
		_visual.LocalRotation = Rotation.FromYaw( _yawDeg );
		_visual.LocalPosition = Vector3.Up * ( MathF.Sin( (float)Time.Now * BobSpeed ) * BobAmplitude );
	}

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Yellow;
		Gizmo.Draw.LineSphere( Vector3.Zero, 32f );
	}
}
