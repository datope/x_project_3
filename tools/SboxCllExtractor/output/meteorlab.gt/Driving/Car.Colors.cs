namespace Sandbox.Driving;


public class PaintingAttribute : PropertyAttribute
{

}


public sealed partial class Car
{
	[Saved, Painting, Group( "Painting" ), Sync, Change( nameof( OnTintChanged ) )]
	public Color Tint { get; set; } = Color.White;

	private void OnTintChanged( Color _, Color value ) => SetTint( value );

	public void SetTint( Color tint )
	{
		foreach ( var item in BodyRenderer.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
			item.Tint = tint.WithAlpha( 1 );
	}

	[Saved, Painting, Group( "Painting" ), Sync, Change( nameof( OnWheelsTintChanged ) )]
	public Color WheelsTint { get; set; } = Color.White;

	private void OnWheelsTintChanged( Color _, Color newTint ) => SetWheelsTint( newTint );

	public void SetWheelsTint( Color tint )
	{
		var renderers = WheelsRenderers;
		for ( int i = 0; i < renderers.Count; i++ )
			renderers[i].Tint = tint.WithAlpha( 1 );
	}

	[Saved, Painting, Group( "Painting" ), Sync, Change( nameof( OnMaterialChanged ) )]
	public MaterialTypes Material { get; set; }

	private void OnMaterialChanged( MaterialTypes _, MaterialTypes value ) => SetMaterial( value );

	public void SetMaterial( MaterialTypes mat )
	{
		foreach ( var item in BodyRenderer.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
			item.Attributes.SetComboEnum( "D_TYPE", mat );
	}


	[Saved, Painting, Group( "Painting" ), Sync, Change( nameof( OnGlassTintChanged ) )]
	public Color GlassTint { get; set; } = new Color( 0.02f, 0.02f, 0.02f, 0.7f );

	private void OnGlassTintChanged( Color _, Color newTint ) => SetGlassTint( newTint );

	public void SetGlassTint( Color tint )
	{
		BodyRenderer.Attributes.Set( "GlassTint", tint );
	}

}
