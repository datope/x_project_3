using Sandbox.Diagnostics;
using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static Sandbox.Component;

namespace Sandbox;

public sealed class NetworkManager : GameObjectSystem<NetworkManager>, INetworkListener, ISceneStartup
{
	public static bool IsDedicated { get; private set; }

	public NetworkManager( Scene scene ) : base( scene )
	{

	}

	void ISceneStartup.OnClientInitialize()
	{
		LoadingScreen.Title = "Map Loading...";
		GameObject.GetPrefab( "prefabs/miami.prefab" ).Clone();
		GameObject.GetPrefab( "prefabs/ui.prefab" ).Clone();
	}

	void ISceneStartup.OnHostInitialize()
	{
		IsDedicated = false;// Application.IsDedicatedServer;
							//if ( IsDedicated )
							//	GameObject.GetPrefab( "prefabs/miami.prefab" ).Clone();

		Log.Info( "Server starting" );
		Networking.CreateLobby( new()
		{
			AutoSwitchToBestHost = false,
			DestroyWhenHostLeaves = false,
			Name = Application.IsDedicatedServer ? "Official Server Testing" : "User Server"
		} );

#if SERVER
#endif
	}

#if SERVER
#endif

#if SERVER
#endif

	[ConCmd( "banid", ConVarFlags.Server )]
	internal static void BanId( Connection caller, ulong steamId, ulong time, string reason = "No reason" )
	{
#if SERVER
#endif
	}

	[ConCmd( "unbanid", ConVarFlags.Server )]
	internal static void UnBanId( Connection caller, ulong steamId )
	{
#if SERVER
#endif
	}


	private async Task<PlayerData> CreatePlayerInfo( Connection channel )
	{
		var go = new GameObject( true, $"PlayerInfo - {channel.DisplayName}" );
		var data = go.AddComponent<PlayerData>();
		go.AddComponent<MinimapPlayerIcon>();
		data.SteamId = (long)channel.SteamId;
		data.PlayerId = channel.Id;
		data.DisplayName = channel.DisplayName;

		//if ( Application.IsDedicatedServer )
		//	await PlayerManager.Current.Load( data );

		go.Network.SetOwnerTransfer( OwnerTransfer.Fixed );
		go.Network.SetOrphanedMode( NetworkOrphaned.Destroy );
		go.Flags = go.Flags.WithFlag( GameObjectFlags.DontDestroyOnLoad, true );
		go.Network.AlwaysTransmit = false;
		go.NetworkSpawn( channel );

		return data;
	}

	async void INetworkListener.OnActive( Connection channel )
	{
		Log.Info( $"{channel.Name} Connected, Loading data..." );
		var data = await CreatePlayerInfo( channel );

		if ( channel is null )
		{
			data?.DestroyGameObject();
			return;
		}

		// Player will be spawned after client loads data via PlayerData.RequestSpawn()
	}

	public void SpawnPlayer( Connection connection ) => SpawnPlayer( PlayerData.For( connection ) );

	public void SpawnPlayer( PlayerData playerData )
	{
		Assert.NotNull( playerData, "PlayerData is null" );
		Assert.True( Networking.IsHost, $"Client tried to SpawnPlayer: {playerData.DisplayName}" );

		// does this connection already have a player?
		if ( Scene.GetAll<Player>().Where( x => x.Network.Owner?.Id == playerData.PlayerId ).Any() )
			return;

		// Find a spawn location for this player
		var startLocation = FindSpawnLocation().WithScale( 1 );

		// Spawn this object and make the client the owner
		var playerGo = GameObject.Clone( "prefabs/player.prefab", new CloneConfig { Name = playerData.DisplayName, StartEnabled = true, Transform = startLocation } );
		//playerGo.Flags = playerGo.Flags.WithFlag( GameObjectFlags.DontDestroyOnLoad, true );
		var player = playerGo.Components.Get<Player>( true );

		var owner = Connection.Find( playerData.PlayerId );
		if ( owner is null )
		{
			playerGo?.Destroy();
			return;
		}
		player.PlayerId = owner.Id;
		playerGo.NetworkSpawn( owner );
		//playerGo.Network.AlwaysTransmit = false;

	}

	/// <summary>
	/// Find the most appropriate place to respawn
	/// </summary>
	Transform FindSpawnLocation()
	{
		return Scene.Get<SpawnPoint>().Transform.World;
	}

}
