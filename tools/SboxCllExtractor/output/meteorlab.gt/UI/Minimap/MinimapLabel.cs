
public sealed class MinimapLabel : Component, IMinimapLabel
{
	protected override void OnEnabled()
	{
		IMinimapLabel.Register( this );
	}
	protected override void OnDisabled()
	{
		IMinimapLabel.Unregister( this );
	}

	[Property] public string Name { get; set; }
	[Property] public string Label { get; set; }

	[Property] public Color LabelColor { get; set; } = Color.White;

	public float Size => 16;

	public bool IgnoreOpacity => false;

	public bool IsVisible()
	{
		return true;
	}

	protected override void DrawGizmos()
	{

		if ( !IsVisible() )
			return;


		Gizmo.Draw.IgnoreDepth = true;
		Gizmo.Draw.Text( Label, global::Transform.Zero, size: 32 );

	}
}
