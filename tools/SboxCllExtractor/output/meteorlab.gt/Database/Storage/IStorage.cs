using Sandbox.Database.Dto;
using System.Threading.Tasks;

namespace Sandbox.Database.Storage;

public interface IStorage
{
	public Task CreatePlayer( PlayerData data );
	public Task UpdatePlayer( PlayerData data );
	public Task<PlayerDataDto> GetPlayer( SteamId steamId );
	public bool Exists( SteamId steamId );
}
