namespace Sandbox.Database.Dto;

public class PlayerDataDto
{
	public ulong SteamId { get; set; } = 0;
	public ulong WalletBalance { get; set; } = 5000;
	public ulong BankBalance { get; set; } = 0;
	public float Experience { get; set; } = 0;
	public List<VehicleDto> Vehicles { get; set; } = [];
	public DailyRewardDto DailyReward { get; set; } = new();
}
