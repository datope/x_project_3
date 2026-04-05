
using Sandbox.Database.Dto;
using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Sandbox.Database.Storage;

public class LocalStorage : IStorage
{
	private readonly BaseFileSystem fileSystem = FileSystem.Data;
	private readonly string playerDataPath = "/players/";

	private async Task<PlayerDataDto> GetOrCreateAsync( SteamId steamId )
	{
		bool keyPreExisted = await StorageCrypto.InitializeKeyAsync( (ulong)steamId );

		string path = playerDataPath + steamId;
		PlayerDataDto playerDataDto = await ReadPlayerDataAsync( steamId, keyPreExisted );

		if ( playerDataDto == null && fileSystem.FileExists( path ) )
		{
			int backupNumber = 0;
			while ( fileSystem.FileExists( path + "_backup" + backupNumber ) )
				backupNumber++;

			fileSystem.WriteAllBytes( path + "_backup" + backupNumber, fileSystem.ReadAllBytes( path ).ToArray() );
			_ = GameTask.RunInThreadAsync( () =>
			{
				throw new Exception( $"{steamId} Save fucked!" );
			} );
		}
		if ( playerDataDto is null )
		{
			if ( !fileSystem.DirectoryExists( playerDataPath ) )
				fileSystem.CreateDirectory( playerDataPath );

			playerDataDto = new()
			{
				SteamId = (ulong)steamId,
				WalletBalance = 15000
			};
			WritePlayerData( path, playerDataDto, (ulong)steamId );
			Log.Info( $"New Player! {steamId}" );
		}

		if ( playerDataDto.WalletBalance == 0 && playerDataDto.Vehicles.Count == 0 )
		{
			playerDataDto = new()
			{
				SteamId = (ulong)steamId,
				WalletBalance = 15000
			};
		}

		return playerDataDto;
	}

	/// <summary>
	/// Reads player data with backward compatibility.
	/// Encrypted files are decrypted; plain JSON files are migrated to encrypted format.
	/// </summary>
	private Task<PlayerDataDto> ReadPlayerDataAsync( SteamId steamId, bool keyPreExisted )
	{
		string path = playerDataPath + steamId;
		if ( !fileSystem.FileExists( path ) )
			return Task.FromResult<PlayerDataDto>( null );

		try
		{
			var rawBytes = fileSystem.ReadAllBytes( path ).ToArray();

			if ( StorageCrypto.IsEncrypted( rawBytes ) )
			{
				var json = StorageCrypto.Decrypt( rawBytes, (ulong)steamId );
				if ( json != null )
					return Task.FromResult( Json.Deserialize<PlayerDataDto>( json ) );

				Log.Warning( $"[LocalStorage] Failed to decrypt data for {steamId}" );
				return Task.FromResult<PlayerDataDto>( null );
			}

			// Reject unencrypted files if a key already existed — possible tampering
			if ( keyPreExisted )
			{
				Log.Warning( $"[LocalStorage] Rejecting unencrypted save for {steamId} — encryption key already exists" );
				return Task.FromResult<PlayerDataDto>( null );
			}

			// Backward compatibility: first-time migration only
			var plainJson = Encoding.UTF8.GetString( rawBytes );

			var dto = Json.Deserialize<PlayerDataDto>( plainJson );
			if ( dto != null )
			{
				Log.Info( $"[LocalStorage] Migrating unencrypted save for {steamId}" );
				WritePlayerData( path, dto, steamId );
			}

			return Task.FromResult( dto );
		}
		catch ( Exception e )
		{
			Log.Warning( $"[LocalStorage] Failed to read data for {steamId}: {e.Message}" );
			return null;
		}
	}

	/// <summary>
	/// Writes player data in encrypted format.
	/// </summary>
	private void WritePlayerData( string path, PlayerDataDto dto, ulong steamId )
	{
		var json = Json.Serialize( dto );
		var encrypted = StorageCrypto.Encrypt( json, steamId );
		fileSystem.WriteAllBytes( path, encrypted );
	}


	public async Task UpdatePlayer( PlayerData data )
	{
		var steamId = (ulong)data.SteamId;
		if ( !StorageCrypto.HasKey( steamId ) )
			await StorageCrypto.InitializeKeyAsync( steamId );
		WritePlayerData( playerDataPath + data.SteamId, data.ToDto(), steamId );
	}

	public Task CreatePlayer( PlayerData data )
	{
		return GetOrCreateAsync( data.SteamId ).ContinueWith( _ => { } );
	}

	public async Task<PlayerDataDto> GetPlayer( SteamId steamId )
	{
		return await GetOrCreateAsync( steamId );
	}

	public bool Exists( SteamId steamId )
	{
		return fileSystem.FileExists( playerDataPath + steamId );
	}
}
