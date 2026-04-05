
using Sandbox.Engine.Utility.RayTrace;

public static class DecalProjector
{
	public static void ProjectDecal( MeshTraceRequest.Result hitResult, ref Bitmap baseTexture, Bitmap decalTexture, Vector2 decalSize )
	{
		if ( !hitResult.Hit ) return;

		Rect decalRect = CalculateDecalRectMinMax( CalcUV( hitResult ), baseTexture.Size, decalTexture.Size, decalSize );

		baseTexture.DrawBitmap( decalTexture, decalRect );
	}

	public static Vector2 CalcUV( MeshTraceRequest.Result hitResult )
	{
		Vector3 barycentric = hitResult.VertexInfluence;
		return InterpolateUV(
			hitResult.Vertex0.Uv0,
			hitResult.Vertex1.Uv0,
			hitResult.Vertex2.Uv0,
			barycentric
		);
	}

	public static void ProjectDecal( Vector2 position, ref Bitmap baseTexture, Bitmap decalTexture, Vector2 decalSize )
	{
		Rect decalRect = CalculateDecalRectMinMax( position, baseTexture.Size, decalTexture.Size, decalSize );
		baseTexture.DrawBitmap( decalTexture, decalRect );
	}

	private static Rect CalculateDecalRectMinMax( Vector2 centerUV, Vector2 baseSize, Vector2 decalSize, Vector2 size )
	{

		float centerX = (centerUV.x * baseSize.x);
		float centerY = (centerUV.y * baseSize.y);
		Vector2 realSize = new( decalSize.x * size.x, decalSize.y * size.y );

		return new Rect( new Vector2( centerX, centerY ) - realSize / 2, realSize );
	}

	private static Vector2 InterpolateUV( Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector3 barycentric )
	{
		return uv0 * barycentric.x + uv1 * barycentric.y + uv2 * barycentric.z;
	}
}
