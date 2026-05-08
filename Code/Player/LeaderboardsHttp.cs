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

	private static readonly object CacheLock = new();
	private static readonly Dictionary<string, LeaderboardPage> PageCache = new( StringComparer.Ordinal );
	private static readonly Dictionary<string, Task<LeaderboardPage>> PageRequests = new( StringComparer.Ordinal );

	/// <summary> Bumped on <see cref="InvalidatePageCache"/>; in-flight fetches from before invalidate skip writing <see cref="PageCache"/>. </summary>
	private static int _fetchGeneration;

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

	public static int Revision { get; private set; }

	/// <summary> Drop cached leaderboard pages and abort merging stale HTTP responses into the cache (same effect as restarting the client for leaderboard URLs). </summary>
	public static void InvalidatePageCache()
	{
		lock ( CacheLock )
		{
			PageCache.Clear();
			PageRequests.Clear();
			unchecked { _fetchGeneration++; }
			Revision++;
		}
	}

	public static string MakeCacheKey( string kind, string key, int page, int pageSize, long selfSteamId = 0 )
	{
		return $"{kind ?? ""}|{key ?? ""}|{Math.Max( 0, page )}|{Math.Clamp( pageSize, 1, 50 )}|{Math.Max( 0, selfSteamId )}";
	}

	public static bool TryGetCachedPage( string kind, string key, int page, int pageSize, long selfSteamId, out LeaderboardPage leaderboardPage )
	{
		var cacheKey = MakeCacheKey( kind, key, page, pageSize, selfSteamId );
		lock ( CacheLock )
		{
			return PageCache.TryGetValue( cacheKey, out leaderboardPage );
		}
	}

	public static Task<LeaderboardPage> GetPageAsync( string kind, string key, int page, int pageSize, long selfSteamId = 0 )
	{
		var cacheKey = MakeCacheKey( kind, key, page, pageSize, selfSteamId );
		Task<LeaderboardPage> requestTask;

		lock ( CacheLock )
		{
			if ( PageCache.TryGetValue( cacheKey, out var cachedPage ) )
				return Task.FromResult( cachedPage );

			if ( PageRequests.TryGetValue( cacheKey, out var inFlightRequest ) )
				requestTask = inFlightRequest;
			else
			{
				requestTask = FetchPageAsync( cacheKey, kind, key, page, pageSize, selfSteamId );
				PageRequests[cacheKey] = requestTask;
			}
		}

		return requestTask;
	}

	private static async Task<LeaderboardPage> FetchPageAsync( string cacheKey, string kind, string key, int page, int pageSize, long selfSteamId )
	{
		int genAtStart;
		lock ( CacheLock )
			genAtStart = _fetchGeneration;

		try
		{
			var url = BuildUrl( kind, key, page, pageSize, selfSteamId );
			var json = await Http.RequestStringAsync( url );
			if ( string.IsNullOrWhiteSpace( json ) )
				return null;

			var leaderboardPage = JsonSerializer.Deserialize<LeaderboardPage>( json, JsonOptions );
			if ( leaderboardPage is not null )
			{
				lock ( CacheLock )
				{
					if ( genAtStart != _fetchGeneration )
						return leaderboardPage;

					PageCache[cacheKey] = leaderboardPage;
					Revision++;
				}
			}

			return leaderboardPage;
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
		finally
		{
			lock ( CacheLock )
			{
				PageRequests.Remove( cacheKey );
			}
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
