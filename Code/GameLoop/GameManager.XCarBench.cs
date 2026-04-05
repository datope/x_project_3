using Sandbox;
using Sandbox.Network;

/// <summary>
/// Dev spawn: vehicle prefabs by slot (2 = Lada 2108, 3 = Lada 2107 — тот же шасси, другая модель кузова).
/// </summary>
public sealed partial class GameManager
{
	private const string Lada2108PrefabPath = "entities/vehicles/lada2108.prefab";
	private const string Lada2107PrefabPath = "entities/vehicles/lada2107new.prefab";

	[ConCmd( "xcarbb", Help = "Spawn dev vehicle. Usage: xcarbb 2 (Lada 2108), xcarbb 3 (Lada 2107)" )]
	private static void XCarBenchCommand( int slot )
	{
		if ( slot == 0 )
			slot = 1;

		XCarBenchSpawn( slot );
	}

	[Rpc.Broadcast]
	public static void XCarBenchSpawn( int slot )
	{
		if ( !Networking.IsHost )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		var player = Player.FindForConnection( caller );
		if ( player is null )
			return;

		var prefabPath = slot switch
		{
			2 => Lada2108PrefabPath,
			3 => Lada2107PrefabPath,
			_ => null
		};
		if ( prefabPath is null )
		{
			Log.Warning( $"xcarbb: unknown slot {slot} (2 = Lada 2108, 3 = Lada 2107)" );
			return;
		}

		var prefabFile = ResourceLibrary.Get<PrefabFile>( prefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"xcarbb: could not load prefab '{prefabPath}'" );
			return;
		}

		var eyes = player.EyeTransform;
		var trace = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * 512f )
			.IgnoreGameObject( player.GameObject )
			.WithoutTags( "player" )
			.Run();

		var up = trace.Normal;
		var backward = -eyes.Forward;
		var right = Vector3.Cross( up, backward ).Normal;
		var forward = Vector3.Cross( right, up ).Normal;
		var facingAngle = Rotation.LookAt( forward, up );
		var spawnTransform = new Transform( trace.EndPosition, facingAngle );

		var bounds = SceneUtility.GetPrefabScene( prefabFile ).GetLocalBounds();
		var depth = -bounds.Mins.z;
		spawnTransform.Position += spawnTransform.Up * depth;

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.WorldTransform = spawnTransform;

		go.NetworkSpawn( true, caller );

		var undo = player.Undo.Create();
		undo.Name = slot switch
		{
			2 => "Spawn Lada 2108",
			3 => "Spawn Lada 2107",
			_ => $"Spawn vehicle (slot {slot})"
		};
		undo.Add( go );

		Log.Info( $"[{player.DisplayName}] xcarbb {slot}" );
	}
}
