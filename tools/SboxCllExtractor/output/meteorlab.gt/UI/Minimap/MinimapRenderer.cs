public sealed class MinimapRenderer : Component, Component.ExecuteInEditor
{
	// Private vars
	private CameraComponent camera;

	// Private & public editor properties
	[Property] public Vector2 ExportResolution { get; set; } = new( 2048, 2048 );
	[Property] public float Size { get; set; } = 450000;
	[Property] private float Height { get; set; } = 8000.0f;

	// Public properties
	public CameraComponent MinimapCamera => camera;



	protected override void OnEnabled()
	{
		// First let's check if there is already a camera child
		camera = GetComponentInChildren<CameraComponent>( true );

		// If not, re-create the camera
		if ( !camera.IsValid() )
		{
			var go = new GameObject( GameObject, true, "Minimap Camera" )
			{
				Flags = GameObjectFlags.Absolute | GameObjectFlags.EditorOnly
			};

			camera = go.AddComponent<CameraComponent>( false );
			camera.RenderExcludeTags.Add( "skybox" );
			camera.IsMainCamera = false;
			camera.Orthographic = true;
			camera.OrthographicHeight = Size;
			camera.ZFar = Height * 2f;
			camera.BackgroundColor = Color.Transparent;
			camera.Enabled = !Game.IsPlaying;
		}
	}



	protected override void OnDisabled()
	{
		// Destroy camera
		camera?.DestroyGameObject();
		camera = null;
	}



	protected override void OnUpdate()
	{
		if ( !camera.IsValid() )
			return;

		// Update camera position, rotation and orthographic size
		camera.WorldPosition = WorldPosition + Vector3.Up * Height;
		camera.WorldRotation = Rotation.From( 90.0f, 0.0f, 0.0f );
		camera.OrthographicHeight = Size;
	}



	protected override void DrawGizmos()
	{
		if ( !Gizmo.IsSelected )
			return;

		Gizmo.Draw.Color = Color.Green.WithAlpha( 0.3f );
		Gizmo.Draw.SolidBox( BBox.FromPositionAndSize( Vector3.Zero, Size ) );
	}
}
