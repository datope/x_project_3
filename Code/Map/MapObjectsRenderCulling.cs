using Sandbox;

/// <summary>
/// Включает/отключает <see cref="ModelRenderer"/> у всех потомков по расстоянию до камеры
/// (один порог на весь <c>MapObjects</c>).
/// 1 m ≈ 39.37 units — 300 m ≈ 11800.
/// </summary>
[Title( "Map objects render culling" )]
[Category( "Map" )]
[Icon( "visibility" )]
public sealed class MapObjectsRenderCulling : Component
{
	[Property, Group( "Culling" )]
	public float MaxRenderDistance { get; set; } = 11800f;

	protected override void OnUpdate()
	{
		var cam = Scene.Camera;
		if ( !cam.IsValid() )
			return;

		// В редакторе без Play не гасим меши
		if ( Scene.IsEditor && !Game.IsPlaying )
		{
			foreach ( var mr in GameObject.GetComponentsInChildren<ModelRenderer>( true ) )
			{
				if ( mr.IsValid() )
					mr.Enabled = true;
			}

			return;
		}

		var maxSq = MaxRenderDistance * MaxRenderDistance;
		var camPos = cam.WorldPosition;

		foreach ( var mr in GameObject.GetComponentsInChildren<ModelRenderer>( true ) )
		{
			if ( !mr.IsValid() )
				continue;

			var distSq = (mr.GameObject.WorldPosition - camPos).LengthSquared;
			mr.Enabled = distSq < maxSq;
		}
	}
}
