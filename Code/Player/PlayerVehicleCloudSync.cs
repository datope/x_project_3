using Sandbox;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary> POST vehicle tune / Dragy PB to Railway; periodic <see cref="PlayerStatsCloudSync"/> does not send these fields. </summary>
public static class PlayerVehicleCloudSync
{
	/// <summary> Save suspension after Tune HUD apply (owner client). </summary>
	public static async Task PushVehicleTuneAsync( long steamId, string vehicleId, VehicleWheelTuneCloudDto tune )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( vehicleId ) || tune is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleTunes = new Dictionary<string, VehicleWheelTuneCloudDto>( StringComparer.Ordinal )
		{
			[vehicleId] = tune
		};

		var merged = await PlayerStatsHttp.PostMergeAsync( new Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData> { [steamId] = row } );
		PlayerStatsHttp.ReplaceSnapshot( merged );
	}

	/// <summary> Merge Dragy PBs (server keeps minimum per split). Call only when a split improved. </summary>
	public static async Task PushVehicleDragyAsync( long steamId, string vehicleId, VehicleDragyCloudDto dragy )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( vehicleId ) || dragy is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleDragy = new Dictionary<string, VehicleDragyCloudDto>( StringComparer.Ordinal )
		{
			[vehicleId] = dragy
		};

		var merged = await PlayerStatsHttp.PostMergeAsync( new Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData> { [steamId] = row } );
		PlayerStatsHttp.ReplaceSnapshot( merged );
	}

	private static PlayerStatsHttp.PlayerLocalStatsData BuildRowWithExistingEconomy( long steamId )
	{
		var row = new PlayerStatsHttp.PlayerLocalStatsData { SteamId = steamId };

		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var prev ) && prev is not null )
		{
			row.TotalTime             = prev.TotalTime;
			row.MaxSpeedKmh           = prev.MaxSpeedKmh;
			row.Money                 = prev.Money;
			row.SoundCloudPlaylistUrl = prev.SoundCloudPlaylistUrl ?? "";
		}
		else
			row.Money = PlayerStatsHttp.DefaultStartingMoney;

		if ( PlayerData.For( steamId ) is { IsValid: true } pd )
		{
			row.Money = pd.Money;
			if ( !string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl ) )
				row.SoundCloudPlaylistUrl = pd.SoundCloudPlaylistUrl.Trim();
		}

		return row;
	}
}
