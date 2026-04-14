/// <summary>
/// Spawns a prefab when enabled/disabled (used by physgun grab effect prefabs).
/// </summary>
public sealed class PrefabSpawner : Component
{
	[Property] public GameObject Prefab { get; set; }
	[Property] public bool SpawnOnEnabled { get; set; } = true;
	[Property] public bool SpawnOnDisabled { get; set; } = false;
	[Property] public bool AsChild { get; set; } = false;

	protected override void OnEnabled()
	{
		if ( SpawnOnEnabled )
			Spawn();
	}

	protected override void OnDisabled()
	{
		if ( SpawnOnDisabled )
			Spawn();
	}

	public GameObject Spawn()
	{
		if ( Prefab == null )
			return null;

		var go = Prefab.Clone( WorldTransform, startEnabled: true );

		if ( AsChild )
			go.Parent = GameObject;

		return go;
	}
}
