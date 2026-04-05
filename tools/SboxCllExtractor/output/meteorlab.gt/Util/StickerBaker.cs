using Sandbox.Database.Dto;
using Sandbox.Driving;
using Sandbox.Rendering;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using System.Threading;
using static System.Net.Mime.MediaTypeNames;

namespace Sandbox;

[StructLayout( LayoutKind.Sequential )]
public struct StickerBuffer
{
	public Vector4 Color;
	public Vector2 Position;
	public Vector2 Scale;
	public float Rotation;
	public int ColorTextureIndex;
	public int Side;
	public int FlipX;
	public int FlipY;
	public int Mask;
}


public enum VehicleSide
{
	Front = 0,
	Right = 1,
	Top = 2,
	Left = 3,
	Rear = 4
}

public record class Sticker
{
	~Sticker() => _texture?.Dispose();

	[Property] public VehicleSide Side { get; set; }
	[Property] public string TexturePath { get; set; }


	private Texture _texture;
	internal async Task PreLoad()
	{
		_texture = await Texture.LoadAsync( TexturePath );
	}

	[JsonIgnore] public Texture Texture => _texture;
	[JsonIgnore] public int Index => _texture.Index;
	[Property] public Vector2 Position { get; set; }
	[Property] public Color Color { get; set; } = Color.White;
	[Property] public Vector2 Scale { get; set; } = 16;
	[Property] public float Rotation { get; set; }
	[Property] public uint Layer { get; set; }
	[Property] public bool FlipX { get; set; }
	[Property] public bool FlipY { get; set; }
	[Property] public bool Mask { get; set; }

	public StickerDto ToDto() => new()
	{
		TexturePath = TexturePath,
		Side = Side,
		Position = Position,
		Tint = Color,
		Scale = Scale,
		Rotation = Rotation,
		Layer = Layer,
		FlipX = FlipX,
		FlipY = FlipY,
		Mask = Mask
	};

	public static Sticker FromDto( StickerDto dto )
	{
		if ( string.IsNullOrWhiteSpace( dto.TexturePath ) )
			return null;

		return new Sticker
		{
			Side = dto.Side,
			TexturePath = dto.TexturePath,
			Position = dto.Position,
			Color = dto.Tint,
			Scale = dto.Scale,
			Rotation = dto.Rotation,
			Layer = dto.Layer,
			FlipX = dto.FlipX,
			FlipY = dto.FlipY,
			Mask = dto.Mask
		};
	}
}

public static class StickerBaker
{
	private sealed class CachedBake
	{
		public Texture[] BakedTextures = new Texture[5];
		public List<Sticker>[] SideLists = [new(), new(), new(), new(), new()];
		public bool IsDirty = true;
		public int LastBakeResolution;
	}

	private static readonly ConditionalWeakTable<Car, CachedBake> _cache = [];

	public static void MarkDirty( Car car )
	{
		if ( _cache.TryGetValue( car, out var cached ) )
			cached.IsDirty = true;
	}

	public static void Cleanup( Car car )
	{
		if ( !_cache.TryGetValue( car, out var cached ) )
			return;

		foreach ( var t in cached.BakedTextures ) t?.Dispose();
		_cache.Remove( car );
	}

	public static async Task BakeAndApply( Car car, IReadOnlyList<Sticker> stickers )
	{
		var renderer = car.BodyRenderer;
		if ( !renderer.IsValid() )
			return;

		if ( !_cache.TryGetValue( car, out var cached ) )
		{
			cached = new CachedBake();
			_cache.Add( car, cached );
		}

		if ( stickers.Count == 0 )
		{
			if ( cached.IsDirty )
			{
				foreach ( var t in cached.BakedTextures ) t?.Dispose();
				Array.Clear( cached.BakedTextures, 0, 5 );

				foreach ( var item in renderer.Components.GetAll<ModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
					item.Attributes.Set( "BakedSidesMask", 0 );

				cached.IsDirty = false;
			}
			return;
		}

		int bakeRes = (int)(car.IsOwner
			? Settings.Current.BakeResolutionOwn
			: Settings.Current.BakeResolutionOthers);
		if ( !cached.IsDirty && cached.LastBakeResolution == bakeRes )
			return;

		await RunBake( car, stickers, cached, renderer, bakeRes );
		cached.IsDirty = false;
		cached.LastBakeResolution = bakeRes;
	}

	private static readonly string[] SideNames = ["Front", "Right", "Top", "Left", "Rear"];

	private static readonly string[] SideSuffixes = ["_0", "_1", "_2", "_3", "_4"];

	private static async Task RunBake( Car car, IReadOnlyList<Sticker> stickers, CachedBake cached, ModelRenderer renderer, int bakeRes )
	{
		// Group stickers by side
		var bySide = cached.SideLists;
		for ( int i = 0; i < 5; i++ )
			bySide[i].Clear();

		for ( int i = 0; i < stickers.Count; i++ )
		{
			await stickers[i].PreLoad();
			if ( !car.IsValid() )
				return;
			bySide[(int)stickers[i].Side].Add( stickers[i] );
		}

		await GameTask.DelayRealtime( 100 );

		if ( !car.IsValid() )
			return;

		// Compute 2D bounds per projection axis-pair
		Vector4 yzBounds = ComputeBounds2( bySide[0], bySide[4] );
		Vector4 xzBounds = ComputeBounds2( bySide[1], bySide[3] );
		Vector4 xyBounds = ComputeBounds1( bySide[2] );

		int sidesMask = 0;

		for ( int side = 0; side < 5; side++ )
		{
			var sideStickers = bySide[side];

			cached.BakedTextures[side]?.Dispose();
			cached.BakedTextures[side] = null;

			var stickerCount = sideStickers.Count;
			if ( stickerCount == 0 )
				continue;

			var staging = new StickerBuffer[stickerCount];

			for ( int i = 0; i < stickerCount; i++ )
			{
				var s = sideStickers[i];

				staging[i] = new StickerBuffer
				{
					Color = s.Color,
					Position = s.Position,
					Scale = s.Scale,
					Rotation = s.Rotation * MathF.PI / 180f + MathF.PI,
					ColorTextureIndex = s.Index,
					Side = (int)s.Side,
					FlipX = s.FlipX ? 1 : 0,
					FlipY = s.FlipY ? 1 : 0,
					Mask = s.Mask ? 1 : 0
				};
			}

			sidesMask |= 1 << side;

			Vector4 bounds = side switch
			{
				0 or 4 => yzBounds,
				1 or 3 => xzBounds,
				_ => xyBounds
			};

			string rtName = string.Concat( "sticker_", car.Id.ToString(), SideSuffixes[side] );
			cached.BakedTextures[side] = Texture.Create( bakeRes, bakeRes ).WithName( rtName ).WithGPUOnlyUsage().WithUAVBinding().Finish();

			using var buf = new GpuBuffer<StickerBuffer>( stickerCount );
			buf.SetData( staging );

			var cs = new ComputeShader( "cs_sticker_bake" );
			cs.Attributes.Set( "StickerBuffer", buf );
			cs.Attributes.Set( "StickerBufferCount", stickerCount );
			cs.Attributes.Set( "Bounds", bounds );
			cs.Attributes.Set( "OutputTexture", cached.BakedTextures[side] );
			cs.Dispatch( bakeRes, bakeRes, 1 );
		}

		// Apply baked textures to all model renderers
		foreach ( var item in renderer.Components.GetAll<ModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
		{
			item.Attributes.Set( "BakedSidesMask", sidesMask );
			item.Attributes.Set( "BakedBoundsYZ", yzBounds );
			item.Attributes.Set( "BakedBoundsXZ", xzBounds );
			item.Attributes.Set( "BakedBoundsXY", xyBounds );

			for ( int side = 0; side < 5; side++ )
				if ( cached.BakedTextures[side] is not null )
					item.Attributes.Set( string.Concat( "BakedSticker", SideNames[side] ), cached.BakedTextures[side] );

			item.SceneObject?.Batchable = false;
		}
	}

	private static void AccumulateBounds( List<Sticker> list, ref float minU, ref float minV, ref float maxU, ref float maxV )
	{
		for ( int i = 0; i < list.Count; i++ )
		{
			var s = list[i];
			float diag = MathF.Sqrt( s.Scale.x * s.Scale.x + s.Scale.y * s.Scale.y ) * 0.5f;
			minU = MathF.Min( minU, s.Position.x - diag );
			minV = MathF.Min( minV, s.Position.y - diag );
			maxU = MathF.Max( maxU, s.Position.x + diag );
			maxV = MathF.Max( maxV, s.Position.y + diag );
		}
	}

	private static Vector4 ComputeBounds1( List<Sticker> a, float padding = 0.1f )
	{
		float minU = float.MaxValue, minV = float.MaxValue;
		float maxU = float.MinValue, maxV = float.MinValue;
		AccumulateBounds( a, ref minU, ref minV, ref maxU, ref maxV );
		if ( minU > maxU ) return new Vector4( -1, -1, 1, 1 );
		float du = (maxU - minU) * padding;
		float dv = (maxV - minV) * padding;
		return new Vector4( minU - du, minV - dv, maxU + du, maxV + dv );
	}

	private static Vector4 ComputeBounds2( List<Sticker> a, List<Sticker> b, float padding = 0.1f )
	{
		float minU = float.MaxValue, minV = float.MaxValue;
		float maxU = float.MinValue, maxV = float.MinValue;
		AccumulateBounds( a, ref minU, ref minV, ref maxU, ref maxV );
		AccumulateBounds( b, ref minU, ref minV, ref maxU, ref maxV );
		if ( minU > maxU ) return new Vector4( -1, -1, 1, 1 );
		float du = (maxU - minU) * padding;
		float dv = (maxV - minV) * padding;
		return new Vector4( minU - du, minV - dv, maxU + du, maxV + dv );
	}
}
