using Sandbox;
using Sandbox.Rendering;

[Title( "Free Hands" )]
[Category( "Weapons" )]
[Icon( "pan_tool" )]
public class FreeHands : BaseCarryable
{
	public FreeHands()
	{
		InventorySlot = 5;
	}

	public override void OnControl( Player player )
	{
		base.OnControl( player );
	}

	public override void DrawHud( HudPainter painter, Vector2 crosshair )
	{
		// No crosshair for free hands
	}
}
