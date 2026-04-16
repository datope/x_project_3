using Sandbox.Rendering;

namespace Sandbox.Map;

/// <summary>
/// World billboard using an inventory PNG. Place on gameplay / map scenes (e.g. racing), parented under the map root—do not put on system UI scenes.
/// </summary>
[Title( "Inventory icon (world sprite)" )]
[Category( "Map" )]
public sealed class InventoryIconWorldSprite : Component
{
	[Property] public string IconPath { get; set; } = "ui/inventory/usp.png";

	/// <summary>Uniform size in world units (scale of your map is large).</summary>
	[Property] public float SpriteWorldSize { get; set; } = 1200f;

	protected override void OnStart()
	{
		var normalized = FileSystem.NormalizeFilename( IconPath.TrimStart( '/' ) );
		var tex = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( !tex.IsValid || tex.IsError )
		{
			Log.Warning( $"InventoryIconWorldSprite: could not load texture '{IconPath}'" );
			return;
		}

		var sprite = Sprite.FromTexture( tex );
		var sr = GameObject.AddComponent<SpriteRenderer>();
		sr.Sprite = sprite;
		sr.Size = SpriteWorldSize;
		sr.Lighting = false;
		sr.Shadows = false;
	}

}
