using Sandbox;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Railway f4menu-web: GET/POST <c>/api/player-stats</c> (no local FileSystem.Data).
/// </summary>
public static class PlayerStatsHttp
{
	public const float MaxLegitSpeedKmh = 1000f;

	/// <summary> Matches f4menu-web default <c>money</c> for new rows. </summary>
	public const long DefaultStartingMoney = 5000L;

	public const string DefaultApiBaseUrl = "https://f4menu-web-production.up.railway.app";

	/// <summary> Same shape as f4menu-web <c>player_stats.json</c>. </summary>
	public sealed class PlayerLocalStatsData
	{
		public long SteamId { get; set; }
		public float TotalTime { get; set; }
		public float MaxSpeedKmh { get; set; }
		public long Money { get; set; }
	}

	private sealed class VaultDto
	{
		public Dictionary<string, PlayerLocalStatsData> Players { get; set; } = new();
	}

	public static string ApiBaseUrl { get; set; } = DefaultApiBaseUrl;

	/// <summary> Optional; must match Railway <c>PLAYER_STATS_SECRET</c>. </summary>
	public static string SharedSecret { get; set; } = "";

	/// <summary> Last successful GET/POST merge snapshot (host) for leaderboards. </summary>
	public static Dictionary<long, PlayerLocalStatsData> LastSnapshot { get; } = new();

	public static void ReplaceSnapshot( Dictionary<long, PlayerLocalStatsData> next )
	{
		LastSnapshot.Clear();
		foreach ( var kv in next )
			LastSnapshot[kv.Key] = kv.Value;
	}

	public static async Task<Dictionary<long, PlayerLocalStatsData>> GetSnapshotAsync()
	{
		var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats";
		var json = await Http.RequestStringAsync( url );
		if ( string.IsNullOrWhiteSpace( json ) )
			return new Dictionary<long, PlayerLocalStatsData>();

		var doc = JsonSerializer.Deserialize<VaultDto>( json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true } );
		var dict = new Dictionary<long, PlayerLocalStatsData>();
		if ( doc?.Players is null )
			return dict;

		foreach ( var kv in doc.Players )
		{
			if ( !long.TryParse( kv.Key, out var sid ) || sid <= 0 )
				continue;
			if ( kv.Value is null )
				continue;
			kv.Value.SteamId = sid;
			kv.Value.MaxSpeedKmh = kv.Value.MaxSpeedKmh > MaxLegitSpeedKmh ? 0f : kv.Value.MaxSpeedKmh;
			dict[sid] = kv.Value;
		}

		return dict;
	}

	/// <summary> POST merge, then GET merged snapshot (server may require <c>X-Player-Stats-Secret</c> when set on Railway). </summary>
	public static async Task<Dictionary<long, PlayerLocalStatsData>> PostMergeAsync( Dictionary<long, PlayerLocalStatsData> batch )
	{
		var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats";
		var payload = new VaultDto { Players = new Dictionary<string, PlayerLocalStatsData>( StringComparer.Ordinal ) };
		foreach ( var kv in batch )
		{
			if ( kv.Key <= 0 )
				continue;
			payload.Players[kv.Key.ToString()] = kv.Value;
		}

		var body = JsonSerializer.Serialize( payload );
		try
		{
			await Http.RequestAsync( url, "POST", new StringContent( body, System.Text.Encoding.UTF8, "application/json" ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"PlayerStatsHttp: POST failed: {e.Message}" );
		}

		return await GetSnapshotAsync();
	}
}
