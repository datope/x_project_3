using Sandbox;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Small paged leaderboard API. Keeps HUDs from downloading the full player stats snapshot.
/// </summary>
public static class LeaderboardsHttp
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public sealed class LeaderboardPage
	{
		public string Kind { get; set; } = "";
		public string Key { get; set; } = "";
		[JsonPropertyName( "page" )]
		public int PageIndex { get; set; }
		public int PageSize { get; set; }
		public int TotalRows { get; set; }
		public int TotalPages { get; set; }
		public List<Row> Rows { get; set; } = new();
		public Row SelfRow { get; set; }
	}

	public sealed class Row
	{
		public int Place { get; set; }

		[JsonNumberHandling( JsonNumberHandling.AllowReadingFromString )]
		public long SteamId { get; set; }

		public string DisplayName { get; set; } = "";
		public double Value { get; set; }
		public string Detail { get; set; } = "";
		public string VehicleId { get; set; } = "";
	}

	public static async Task<LeaderboardPage> GetPageAsync( string kind, string key, int page, int pageSize, long selfSteamId = 0 )
	{
		try
		{
			var url = BuildUrl( kind, key, page, pageSize, selfSteamId );
			var json = await Http.RequestStringAsync( url );
			if ( string.IsNullOrWhiteSpace( json ) )
				return null;

			return JsonSerializer.Deserialize<LeaderboardPage>( json, JsonOptions );
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, $"LeaderboardsHttp: {kind}/{key} canceled" );
			return null;
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"LeaderboardsHttp: {kind}/{key} failed" );
			return null;
		}
	}

	private static string BuildUrl( string kind, string key, int page, int pageSize, long selfSteamId )
	{
		var baseUrl = PlayerStatsHttp.ApiBaseUrl.TrimEnd( '/' );
		var safeKind = Uri.EscapeDataString( kind ?? "" );
		var url = $"{baseUrl}/api/leaderboards/{safeKind}?page={Math.Max( 0, page )}&limit={Math.Clamp( pageSize, 1, 50 )}";
		if ( !string.IsNullOrWhiteSpace( key ) )
			url += $"&key={Uri.EscapeDataString( key )}";
		if ( selfSteamId > 0 )
			url += $"&steamId={selfSteamId}";
		return url;
	}
}
