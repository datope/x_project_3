using Sandbox;
using Sandbox.Network;

/// <summary>
/// Dev spawn: Lada 2107 (<c>xcarbb 3</c>). У одного игрока может быть только одна такая лада.
/// </summary>
public sealed partial class GameManager
{
	public const string XCarLadaTag = "xcar_lada";

	private const string Lada2107PrefabPath = "entities/vehicles/lada2107.prefab";

	[ConCmd( "xcarbb", ConVarFlags.Server, Help = "Spawn dev vehicle (developer only). Usage: xcarbb 3 (Lada 2107)" )]
	private static void XCarBenchCommand( Connection source, int slot )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( slot != 3 )
		{
			source.SendLog( LogLevel.Warn, "xcarbb: only slot 3 is supported (Lada 2107)" );
			return;
		}

		if ( !Networking.IsHost )
			return;

		var player = Player.FindForConnection( source );
		if ( player is null )
			return;

		var spawnTransform = ComputeLadaSpawnFromPlayerLook( player );
		SpawnXCarLada2107Core( source, player, slot, spawnTransform, logSpawn: true );
	}

	/// <param name="logSpawn"> Если false — та же логика спавна, но без записи в консоль (кнопка на карте). </param>
	public static void SpawnXCarLada2107AtWorldForHost( Connection caller, int slot, Vector3 worldPosition, Rotation worldRotation, bool logSpawn = true )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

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

		SpawnXCarLada2107Core( caller, player, slot, new Transform( worldPosition, worldRotation ), logSpawn );
	}

	static Transform ComputeLadaSpawnFromPlayerLook( Player player )
	{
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
		return new Transform( trace.EndPosition, facingAngle );
	}

	static void ApplyLadaPrefabGroundOffset( ref Transform spawnTransform )
	{
		var prefabFile = ResourceLibrary.Get<PrefabFile>( Lada2107PrefabPath );
		if ( prefabFile is null )
			return;

		var bounds = SceneUtility.GetPrefabScene( prefabFile ).GetLocalBounds();
		var depth = -bounds.Mins.z;
		spawnTransform.Position += spawnTransform.Up * depth;
	}

	static void DestroyPreviousXCarLadaForOwner( Connection owner, Scene scene )
	{
		if ( owner is null || scene is null || !scene.IsValid )
			return;

		foreach ( var go in scene.FindAllWithTag( XCarLadaTag ) )
		{
			if ( !go.Network.Active )
				continue;

			if ( !IsRemovableMine( go, owner ) )
				continue;

			go.Destroy();
		}
	}

	static void SpawnXCarLada2107Core( Connection caller, Player player, int slot, Transform spawnTransform, bool logSpawn )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( slot != 3 )
			return;

		var scene = Current?.Scene ?? Game.ActiveScene;
		if ( scene is null || !scene.IsValid )
			return;

		var prefabFile = ResourceLibrary.Get<PrefabFile>( Lada2107PrefabPath );
		if ( prefabFile is null )
		{
			Log.Warning( $"xcarbb: could not load prefab '{Lada2107PrefabPath}'" );
			return;
		}

		DestroyPreviousXCarLadaForOwner( caller, scene );

		ApplyLadaPrefabGroundOffset( ref spawnTransform );

		var go = GameObject.Clone( prefabFile, new CloneConfig { Transform = spawnTransform, StartEnabled = false } );
		go.Tags.Add( "removable" );
		go.Tags.Add( XCarLadaTag );
		go.WorldTransform = spawnTransform;

		Ownable.Set( go, caller );
		go.NetworkSpawn( true, caller );

		var pd = PlayerData.For( caller );
		if ( pd is { IsValid: true } && pd.JobTitle == "Taxi Driver" )
		{
			var car = go.Components.Get<VeloxNeo.Driving.VeloxNeoCar>();
			car?.SetTaxiMode( true );
		}

		var undo = player.Undo.Create();
		undo.Name = "Spawn Lada 2107";
		undo.Add( go );

		if ( logSpawn )
			Log.Info( $"[{player.DisplayName}] xcarbb {slot}" );
	}
}
