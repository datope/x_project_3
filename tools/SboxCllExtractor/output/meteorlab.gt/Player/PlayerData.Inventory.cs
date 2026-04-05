using Sandbox.Database.Dto;
using System;

public sealed partial class PlayerData
{
	public List<VehicleDto> Inventory { get; set; } = [];
	public DailyRewardDto DailyReward { get; set; } = new();

	internal void FromDto( PlayerDataDto dto )
	{
		WalletBalance = dto.WalletBalance;
		BankBalance = dto.BankBalance;
		Experience = dto.Experience;
		if ( dto.Vehicles is not null )
			Inventory = dto.Vehicles;
		if ( dto.DailyReward is not null )
			DailyReward = dto.DailyReward;

		InitializeBalanceGuard();
	}

	/// <summary>
	/// Finds a vehicle DTO in the inventory by its unique id.
	/// Returns <see langword="null"/> if not found or <paramref name="id"/> is empty.
	/// </summary>
	public VehicleDto FindVehicle( Guid id )
	{
		if ( id == Guid.Empty ) return null;
		return Inventory.FirstOrDefault( x => x.Id == id );
	}

	public VehicleDto FindVehicle( string path )
	{
		return Inventory.FirstOrDefault( x => x.PrefabPath == path );
	}


	/// <summary>
	/// Adds a vehicle to the inventory. Assigns a new <see cref="Guid"/> if empty.
	/// </summary>
	public void AddVehicle( VehicleDto vehicle )
	{
		if ( vehicle is null ) return;
		if ( vehicle.Id == Guid.Empty )
			vehicle.Id = Guid.NewGuid();
		Inventory.Add( vehicle );
	}

	/// <summary>
	/// Removes a vehicle from the inventory by reference.
	/// Returns <see langword="true"/> if the vehicle was found and removed.
	/// </summary>
	public bool RemoveVehicle( VehicleDto vehicle )
	{
		if ( vehicle is null ) return false;
		return Inventory.Remove( vehicle );
	}

	internal PlayerDataDto ToDto()
	{
		PlayerDataDto playerDataDto = new()
		{
			SteamId = (ulong)SteamId,
			WalletBalance = WalletBalance,
			BankBalance = BankBalance,
			Experience = Experience,
			Vehicles = Inventory,
			DailyReward = DailyReward
		};
		return playerDataDto;
	}

}
