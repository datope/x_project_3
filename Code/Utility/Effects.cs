namespace Sandbox;

public class Effects : GameObjectSystem<Effects>
{
	public Effects( Scene scene ) : base( scene )
	{

	}

	public void SpawnBlood( Vector3 hitPosition, Vector3 direction, float damage = 50.0f )
	{
	}

	public static void SpawnExplosion( Vector3 worldPosition )
	{
		var prefab = GameObject.GetPrefab( "/prefabs/effects/explosion.prefab" );
		prefab?.Clone( worldPosition );
	}

	public static void SpawnExplosionSmall( Vector3 worldPosition )
	{
		var prefab = GameObject.GetPrefab( "/prefabs/effects/explosion_sm.prefab" );
		prefab?.Clone( worldPosition );
	}

	public static void SpawnScorch( Vector3 worldPosition )
	{
		var prefab = GameObject.GetPrefab( "/prefabs/effects/scorchdecal.prefab" );
		prefab.Clone( worldPosition, Rotation.Random );
	}
}
