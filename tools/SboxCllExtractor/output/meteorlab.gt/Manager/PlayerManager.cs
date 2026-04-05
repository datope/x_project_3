using Sandbox.Database.Dto;
using Sandbox.Database.Storage;
using System.Threading.Tasks;

public sealed partial class PlayerManager : GameObjectSystem<PlayerManager>
{
	public PlayerManager( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishFixedUpdate, 1000, SaveMe, "SaveMe" );
	}

	private readonly IStorage Storage = new LocalStorage();
	private RealTimeUntil timeUntilSave;

	private void SavePlayers()
	{
		if ( timeUntilSave )
		{
			timeUntilSave = 60;
			var datas = Game.ActiveScene.GetAll<PlayerData>();
			foreach ( var data in datas )
				Save( data );
		}
	}

	private void SaveMe()
	{
		if ( timeUntilSave )
		{
			timeUntilSave = 60;
			if ( PlayerData.Local.IsValid() )
				Save( PlayerData.Local );
		}
	}

	internal void Save( PlayerData data )
	{
		Storage.UpdatePlayer( data );
	}

	internal Task Create( PlayerData data )
	{
		return Storage.CreatePlayer( data );
	}

	public bool Exists( PlayerData data )
	{
		return Storage.Exists( data.SteamId );
	}


	internal async Task Load( PlayerData data )
	{
		var dto = await GetDto( data );
		data.FromDto( dto );
	}

	internal async Task<PlayerDataDto> GetDto( PlayerData data )
	{
		if ( !Exists( data ) )
			await Create( data );
		return await Storage.GetPlayer( data.SteamId );
	}

	//[Rpc.Host]
	internal void Load( PlayerData data, PlayerDataDto dto )
	{
		//if ( !Application.IsDedicatedServer )
		data.FromDto( dto );
	}

	//[ConCmd( "wallet" )]
	//internal static void SetMoney( Connection caller, ulong steamId, ulong money )
	//{

	//	//caller.HasPermission( "wallet" );
	//	if ( caller.SteamId != 76561198333433184 )
	//		return;

	//	var data = PlayerData.All.FirstOrDefault( x => (ulong)x.SteamId == steamId );
	//	if ( data.IsValid() )
	//	{
	//		data.WalletBalance = money;
	//		data.Save();
	//		Log.Info( $"[Wallet] {caller} set money {data.SteamId}({data.DisplayName}) to {money}" );
	//	}
	//	else
	//	{
	//		Log.Info( $"[Wallet] {caller} not found {steamId}" );
	//	}
	//}
}
