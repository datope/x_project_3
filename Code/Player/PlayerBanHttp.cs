using Sandbox;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Railway f4menu-web: <c>/api/player-bans/:steamId</c>. Writes require same optional secret as player-stats POST.
/// </summary>
public static class PlayerBanHttp
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	private sealed record CachedBan( DateTimeOffset? BannedUntilUtc, string Reason );
	private static readonly Dictionary<long, CachedBan> LocalBanCache = new();

	private sealed class BanStatusDto
	{
		public bool Banned { get; set; }

		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public string Reason { get; set; }

		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public DateTimeOffset? BannedUntil { get; set; }

		/// <summary>Minutes remaining from DB view. Null = permanent ban.</summary>
		public int? MinutesLeft { get; set; }
	}

	public readonly record struct BanStatus( bool Banned, string Reason )
	{
		public DateTimeOffset? BannedUntilUtc { get; init; }

		/// <summary>Minutes remaining as reported by the DB view. Null = permanent.</summary>
		public int? MinutesLeft { get; init; }
	}

	public readonly record struct BanWriteResult( bool Success, string Reason )
	{
		public DateTimeOffset? BannedUntilUtc { get; init; }
	}

	private static BanStatus ToBanStatus( CachedBan ban )
	{
		if ( ban is null )
			return new BanStatus( false, "" );

		if ( ban.BannedUntilUtc is DateTimeOffset untilUtc && untilUtc <= DateTimeOffset.UtcNow )
			return new BanStatus( false, "" );

		int? minutesLeft = null;
		if ( ban.BannedUntilUtc is DateTimeOffset until )
			minutesLeft = (int)Math.Max( 0, Math.Ceiling( (until - DateTimeOffset.UtcNow).TotalMinutes ) );

		var reason = ban.Reason?.Trim() ?? "";
		return new BanStatus( true, string.IsNullOrEmpty( reason ) ? "Banned" : reason )
		{
			BannedUntilUtc = ban.BannedUntilUtc,
			MinutesLeft = minutesLeft
		};
	}

	public static void CacheBan( long steamId, string reason, int durationMinutes )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		DateTimeOffset? until = null;
		if ( durationMinutes > 0 )
			until = DateTimeOffset.UtcNow.AddMinutes( durationMinutes );

		lock ( LocalBanCache )
		{
			LocalBanCache[steamId] = new CachedBan( until, reason ?? "" );
		}
	}

	public static bool TryGetCachedBanStatus( long steamId, out BanStatus status )
	{
		status = new BanStatus( false, "" );
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return false;

		lock ( LocalBanCache )
		{
			if ( !LocalBanCache.TryGetValue( steamId, out var ban ) )
				return false;

			status = ToBanStatus( ban );
			if ( !status.Banned )
				LocalBanCache.Remove( steamId );
			return true;
		}
	}

	private static Dictionary<string, string> BuildWriteHeaders()
	{
		var secret = PlayerStatsHttp.SharedSecret?.Trim() ?? "";
		if ( string.IsNullOrEmpty( secret ) )
			return null;

		return new Dictionary<string, string>( StringComparer.Ordinal )
		{
			["X-Player-Stats-Secret"] = secret
		};
	}

	public static async Task<BanStatus> TryGetBanStatusAsync( long steamId )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return new BanStatus( false, "" );

		if ( TryGetCachedBanStatus( steamId, out var cached ) )
			return cached;

		try
		{
			var url = $"{PlayerStatsHttp.ApiBaseUrl.TrimEnd( '/' )}/api/player-bans/{steamId}/status";
			var json = await Http.RequestStringAsync( url, "GET", null, null );
			if ( string.IsNullOrWhiteSpace( json ) )
				return new BanStatus( false, "" );

			var dto = JsonSerializer.Deserialize<BanStatusDto>( json, JsonOptions );
			if ( dto is null || !dto.Banned )
				return new BanStatus( false, "" );

			var reason = dto.Reason?.Trim() ?? "";
			return new BanStatus( true, string.IsNullOrEmpty( reason ) ? "Banned" : reason )
			{
				BannedUntilUtc = dto.BannedUntil,
				MinutesLeft = dto.MinutesLeft
			};
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerBanHttp: GET ban status canceled" );
			return new BanStatus( false, "" );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerBanHttp: GET ban status failed" );
			return new BanStatus( false, "" );
		}
	}

	/// <param name="durationMinutes">&gt;0 for timed ban; &lt;= 0 for permanent.</param>
	public static async Task<BanWriteResult> TryUpsertBanAsync( ulong steamId, string reason, int durationMinutes )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( (long)steamId ) )
			return new BanWriteResult( false, "" );

		try
		{
			var url = $"{PlayerStatsHttp.ApiBaseUrl.TrimEnd( '/' )}/api/player-bans/{steamId}";
			var payload = new Dictionary<string, object> { ["reason"] = reason ?? "" };
			if ( durationMinutes > 0 )
				payload["durationMinutes"] = durationMinutes;

			var body = JsonSerializer.Serialize( payload );
			var content = new StringContent( body, Encoding.UTF8, "application/json" );
			var response = await Http.RequestAsync( url, "POST", content, BuildWriteHeaders() );

			if ( !response.IsSuccessStatusCode )
			{
				Log.Warning( $"PlayerBanHttp: POST ban HTTP {(int)response.StatusCode}" );
				return new BanWriteResult( false, "" );
			}

			DateTimeOffset? bannedUntilUtc = null;
			if ( durationMinutes > 0 )
				bannedUntilUtc = DateTimeOffset.UtcNow.AddMinutes( durationMinutes );

			CacheBan( (long)steamId, reason ?? "", durationMinutes );

			return new BanWriteResult( true, reason ?? "" )
			{
				BannedUntilUtc = bannedUntilUtc
			};
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerBanHttp: POST ban canceled" );
			return new BanWriteResult( false, "" );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerBanHttp: POST ban failed" );
			return new BanWriteResult( false, "" );
		}
	}
}
