using Sandbox;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Shared cache for Steam persona names resolved via Steam Community profile XML.
/// Populated by <see cref="Sandbox.UI.F4MenuRazor"/> as a side-effect of normal leaderboard fetches,
/// and by <see cref="Sandbox.UI.SpeedTrapHud"/> for offline players shown in the trap leaderboard.
/// </summary>
public static class SteamPersonaCache
{
	private static readonly object Lock = new();
	private static readonly Dictionary<long, string> Names = new();
	private static readonly HashSet<long> FetchInFlight = new();

	/// <summary> Bumps every time a new name is written; consumers can track this to trigger re-renders. </summary>
	public static int Revision { get; private set; }

	public static void Set( long steamId, string name )
	{
		if ( steamId <= 0 || string.IsNullOrWhiteSpace( name ) )
			return;

		lock ( Lock )
		{
			Names[steamId] = name;
			Revision++;
		}
	}

	public static bool TryGet( long steamId, out string name )
	{
		lock ( Lock )
			return Names.TryGetValue( steamId, out name );
	}

	/// <summary>
	/// Resolve display name in priority order:
	/// 1. Shared XML cache (populated by F4 and standalone fetches)
	/// 2. Live <see cref="Connection"/> (online session)
	/// 3. <see cref="Steamworks.Friend"/> API (self + friends)
	/// 4. <paramref name="wireName"/> fallback (if not a placeholder)
	/// 5. "#steamId"
	/// </summary>
	public static string Resolve( long steamId, string wireName = "" )
	{
		if ( steamId == SteamIdRules.BotSteamIdSentinel )
			return "Bot";

		lock ( Lock )
		{
			if ( steamId > 0 && Names.TryGetValue( steamId, out var xmlName ) && !string.IsNullOrWhiteSpace( xmlName ) )
				return xmlName;
		}

		if ( steamId > 0 && Networking.IsActive )
		{
			foreach ( var c in Connection.All )
			{
				if ( c is null || !c.IsActive || c.SteamId.Value != steamId )
					continue;
				if ( !string.IsNullOrWhiteSpace( c.DisplayName ) )
					return c.DisplayName.Trim();
			}
		}

		if ( steamId <= 0 )
			return string.IsNullOrWhiteSpace( wireName ) ? "Unknown" : wireName;

		if ( !string.IsNullOrWhiteSpace( wireName ) && !IsPlaceholderName( wireName, steamId ) )
			return wireName;

		return $"#{steamId}";
	}

	/// <summary>
	/// Fire-and-forget: fetch persona name from Steam Community profile XML and write to cache.
	/// No-ops if already in cache or fetch already in flight.
	/// </summary>
	public static void EnsureFetched( long steamId )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		lock ( Lock )
		{
			if ( Names.TryGetValue( steamId, out var have ) && !string.IsNullOrWhiteSpace( have ) )
				return;
			if ( !FetchInFlight.Add( steamId ) )
				return;
		}

		_ = FetchInternalAsync( steamId );
	}

	private static async Task FetchInternalAsync( long steamId )
	{
		try
		{
			var xml = await Http.RequestStringAsync( SteamCommunityProfileXml.ProfileXmlUrl( (ulong)steamId ) );
			await GameTask.MainThread();

			if ( SteamCommunityProfileXml.TryParsePersonaNameFromXml( xml, out var name ) && !string.IsNullOrWhiteSpace( name ) )
				Set( steamId, name );
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"SteamPersonaCache: profile XML failed for {steamId}" );
		}
		finally
		{
			lock ( Lock )
				FetchInFlight.Remove( steamId );
		}
	}

	private static bool IsPlaceholderName( string name, long steamId )
	{
		if ( string.IsNullOrWhiteSpace( name ) )
			return true;
		if ( name == $"#{steamId}" || name == steamId.ToString() )
			return true;
		if ( name.Length >= 15 && name.Length <= 20 && name.All( char.IsDigit )
		     && long.TryParse( name, out var v ) && v == steamId )
			return true;
		return name.StartsWith( "#", StringComparison.Ordinal ) && name.Length > 1
		       && long.TryParse( name.AsSpan( 1 ), out _ );
	}
}
