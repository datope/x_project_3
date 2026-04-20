using Sandbox;
using Sandbox.Network;

/// <summary>
/// Dev spawn: Lada 2107 only (<c>xcarbb 3</c>).
/// </summary>
public sealed partial class GameManager
{
	private const string Lada2107PrefabPath = "entities/vehicles/lada2107new.prefab";

	[ConCmd( "xcarbb", Help = "Spawn dev vehicle. Usage: xcarbb 3 (Lada 2107)" )]
	private static void XCarBenchCommand( int slot )
	{
		if ( slot != 3 )
		{
			Log.Warning( "xcarbb: only slot 3 is supported (Lada 2107)" );
			return;
		}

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

		if ( slot != 3 )
		{
			Log.Warning( "xcarbb: only slot 3 is supported (Lada 2107)" );
			return;
		}

		var prefabPath = Lada2107PrefabPath;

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
		undo.Name = "Spawn Lada 2107";
		undo.Add( go );

		Log.Info( $"[{player.DisplayName}] xcarbb {slot}" );
	}
}
