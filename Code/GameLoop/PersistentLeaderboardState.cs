using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>
/// Host: leaderboard rows from <see cref="PlayerStatsHttp.LastSnapshot"/> (Railway) merged with online players; replicates to clients for F4.
/// </summary>
[Title( "Persistent Leaderboard State" )]
[Category( "Game" )]
public sealed class PersistentLeaderboardState : Component
{
	/// <summary> Shared with F4 for <see cref="LeaderboardWireRow"/> wire format. </summary>
	public static readonly JsonSerializerOptions WireJsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	/// <summary> Bumps each refresh so F4 leaderboard UI invalidates. </summary>
	[Sync( SyncFlags.FromHost )] public int Revision { get; set; }

	[Sync( SyncFlags.FromHost )] public string PlaytimeJson { get; set; }

	[Sync( SyncFlags.FromHost )] public string SpeedJson { get; set; }

	[Sync( SyncFlags.FromHost )] public string MoneyJson { get; set; }

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		if ( IsOfflineOrHost )
			RefreshFromCloud();
	}

	/// <summary> Called from <see cref="PlayerStatsCloudSync"/> after each Railway sync. </summary>
	public void RefreshFromCloud()
	{
		if ( !IsOfflineOrHost )
			return;

		var merged = BuildMergedRowsFull();
		var playtimeFull = merged.OrderByDescending( x => x.TotalTime ).ToList();
		var speedFull = merged.OrderByDescending( x => x.MaxSpeedKmh ).ToList();
		var moneyFull = merged.OrderByDescending( x => x.Money ).ToList();

		ApplyPlaytimePlaces( playtimeFull );
		ApplySpeedPlaces( speedFull );
		ApplyMoneyPlaces( moneyFull );

		var playtime = playtimeFull.Take( 10 ).ToList();
		var speed = speedFull.Take( 10 ).ToList();
		var money = moneyFull.Take( 10 ).ToList();

		PlaytimeJson = JsonSerializer.Serialize( playtime, WireJsonOptions );
		SpeedJson = JsonSerializer.Serialize( speed, WireJsonOptions );
		MoneyJson = JsonSerializer.Serialize( money, WireJsonOptions );
		Revision++;
	}

	private static void ApplyPlaytimePlaces( List<LeaderboardWireRow> full )
	{
		if ( !IsOfflineOrHost )
			return;

		var steamToPlace = new Dictionary<long, int>();
		for ( var i = 0; i < full.Count; i++ )
			steamToPlace[full[i].SteamId] = i + 1;

		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				continue;
			pd.LeaderboardPlaytimePlace = steamToPlace.TryGetValue( pd.SteamId, out var p ) ? p : 0;
		}
	}

	private static void ApplySpeedPlaces( List<LeaderboardWireRow> full )
	{
		if ( !IsOfflineOrHost )
			return;

		var steamToPlace = new Dictionary<long, int>();
		for ( var i = 0; i < full.Count; i++ )
			steamToPlace[full[i].SteamId] = i + 1;

		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				continue;
			pd.LeaderboardSpeedPlace = steamToPlace.TryGetValue( pd.SteamId, out var p ) ? p : 0;
		}
	}

	private static void ApplyMoneyPlaces( List<LeaderboardWireRow> full )
	{
		if ( !IsOfflineOrHost )
			return;

		var steamToPlace = new Dictionary<long, int>();
		for ( var i = 0; i < full.Count; i++ )
			steamToPlace[full[i].SteamId] = i + 1;

		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				continue;
			pd.LeaderboardMoneyPlace = steamToPlace.TryGetValue( pd.SteamId, out var p ) ? p : 0;
		}
	}

	private static List<LeaderboardWireRow> BuildMergedRowsFull()
	{
		return BuildMergedRowsFromSnapshot( PlayerStatsHttp.LastSnapshot );
	}

	/// <summary> Used by host (LastSnapshot) and by F4 on clients via <see cref="PlayerStatsHttp.GetSnapshotAsync"/>. </summary>
	public static List<LeaderboardWireRow> BuildMergedRowsFromSnapshot( Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData> snapshot )
	{
		var bySteam = new Dictionary<long, LeaderboardWireRow>();

		foreach ( var kv in snapshot )
		{
			var sid = kv.Key;
			var data = kv.Value;
			if ( !SteamIdRules.IsUsableSteam64Id( sid ) || data is null )
				continue;

			bySteam[sid] = new LeaderboardWireRow
			{
				SteamId = sid,
				DisplayName = $"#{sid}",
				TotalTime = data.TotalTime,
				FirstJoin = data.FirstJoin,
				MaxSpeedKmh = data.MaxSpeedKmh,
				MaxSpeedVehicleId = data.MaxSpeedVehicleId ?? "",
				Money = data.Money
			};
		}

		void EnsureRow( long steamId )
		{
			if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
				return;
			if ( !bySteam.ContainsKey( steamId ) )
				bySteam[steamId] = new LeaderboardWireRow { SteamId = steamId, DisplayName = $"#{steamId}" };
		}

		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				continue;
			EnsureRow( pd.SteamId );
			var row = bySteam[pd.SteamId];
			row.DisplayName = string.IsNullOrWhiteSpace( pd.DisplayName ) ? row.DisplayName : pd.DisplayName;

			var ut = pd.Components.Get<UTimeTracker>();
			if ( ut.IsValid() )
				row.TotalTime = Math.Max( row.TotalTime, ut.TotalTime );

			ApplySpeedCandidate( row, pd.MaxSpeedKmhRecord, pd.MaxSpeedVehicleIdRecord );
			var mx = pd.Components.Get<UMaxSpeedTracker>();
			if ( mx.IsValid() )
				ApplySpeedCandidate( row, mx.MaxSpeedKmh, mx.MaxSpeedVehicleId );

			row.Money = Math.Max( row.Money, pd.Money );
		}

		return bySteam.Values.ToList();
	}

	private static void ApplySpeedCandidate( LeaderboardWireRow row, float speedKmh, string vehicleId )
	{
		if ( speedKmh <= row.MaxSpeedKmh )
			return;

		row.MaxSpeedKmh = speedKmh;
		row.MaxSpeedVehicleId = vehicleId ?? "";
	}
}

/// <summary> JSON wire row for <see cref="PersistentLeaderboardState"/> (playtime + speed + money). </summary>
public sealed class LeaderboardWireRow
{
	public long SteamId { get; set; }
	public string DisplayName { get; set; }
	public double TotalTime { get; set; }
	public long FirstJoin { get; set; }
	public float MaxSpeedKmh { get; set; }
	public string MaxSpeedVehicleId { get; set; }
	public long Money { get; set; }
}
