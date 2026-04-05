namespace Sandbox.Database.Dto;

public class StickerDto
{
	[Property] public string TexturePath { get; set; } = "";
	[Property] public VehicleSide Side { get; set; } = VehicleSide.Front;
	[Property] public Vector2 Position { get; set; } = 0;
	[Property] public Color Tint { get; set; } = Color.White;
	[Property] public Vector2 Scale { get; set; } = 16;
	[Property] public float Rotation { get; set; } = 0;
	[Property] public uint Layer { get; set; } = 0;
	[Property] public bool FlipX { get; set; }
	[Property] public bool FlipY { get; set; }
	[Property] public bool Mask { get; set; }
}
