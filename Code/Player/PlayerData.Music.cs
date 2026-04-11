using Sandbox;

public sealed partial class PlayerData
{
	[Sync( SyncFlags.FromHost )]
	public string SoundCloudPlaylistUrl { get; set; } = SoundCloudPlaylistHelper.DefaultPlaylistUrl;

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RpcSetSoundCloudPlaylistUrl( string url )
	{
		if ( !Networking.IsHost )
			return;

		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;

		var normalized = SoundCloudPlaylistHelper.NormalizePlaylistInput( url );
		if ( string.IsNullOrWhiteSpace( normalized ) )
			return; // invalid URL — ignore, don't overwrite with default

		SoundCloudPlaylistUrl = normalized;
		PlayerStatsCloudSync.RequestImmediateSyncFromScene( GameObject.Scene );
	}
}
