using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Sandbox;

namespace Sandbox.UI;

[Title( "F4 Menu (Razor)" )]
[Category( "UI" )]
[Icon( "menu" )]
public sealed partial class F4MenuRazor : PanelComponent
{
	private const string DiscordInviteUrl = "https://discord.gg/gg5C2yJR";

	private WebPanel _discordWeb;
	private bool _discordWebOpen;

	[ConCmd( "fmenu" )]
	public static void FMenuCommand( int state = 1 )
	{
		var menu = Scene.All
			.SelectMany( scene => scene.GetAllComponents<F4MenuRazor>() )
			.FirstOrDefault();
		if ( menu == null || !menu.IsValid() )
			return;
		if ( (state == 1 && !menu.IsOpen) || (state == 0 && menu.IsOpen) )
			menu.Toggle();
	}

	/// <summary>
	/// Dedicated servers can lack a client file mount / GPU path; static field init would throw in the type initializer and break all PanelComponents.
	/// </summary>
	private static Texture LoadF4TextureSafe( string path )
	{
		try
		{
			var normalized = FileSystem.NormalizeFilename( path );
			var tex = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
			return tex.IsValid && !tex.IsError ? tex : Texture.White;
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"F4MenuRazor: texture load failed ({path}), using white" );
			return Texture.White;
		}
	}

	private static Texture _texFlagRu;
	private static Texture _texFlagGb;
	private static Texture _texFlagFr;
	private static Texture _texDiscord;
	private static Texture _texCrown;
	private static Texture _texJobRacer;
	private static Texture _texJobPolice;
	private static Texture _texJobTaxi;

	public static Texture TexFlagRu => _texFlagRu ??= LoadF4TextureSafe( "ui/f4/flag-ru.png" );
	public static Texture TexFlagGb => _texFlagGb ??= LoadF4TextureSafe( "ui/f4/flag-gb.png" );
	public static Texture TexFlagFr => _texFlagFr ??= LoadF4TextureSafe( "ui/f4/flag-fr.png" );
	public static Texture TexDiscord => _texDiscord ??= LoadF4TextureSafe( "ui/f4/discord.png" );
	public static Texture TexCrown => _texCrown ??= LoadF4TextureSafe( "ui/f4/icon-crown.png" );
	public static Texture TexJobRacer => _texJobRacer ??= LoadF4TextureSafe( "ui/f4/job-racer.png" );
	public static Texture TexJobPolice => _texJobPolice ??= LoadF4TextureSafe( "ui/f4/job-police.png" );
	public static Texture TexJobTaxi => _texJobTaxi ??= LoadF4TextureSafe( "ui/f4/job-taxi.png" );

	public static Texture JobCardTexture( string jobId ) => jobId switch
	{
		"racer" => TexJobRacer,
		"police" => TexJobPolice,
		"taxi" => TexJobTaxi,
		_ => TexJobRacer
	};

	public static readonly (string Id, string ThemeClass)[] JobDefs =
	{
		("racer", "job-racer"),
		("police", "job-police"),
		("taxi", "job-taxi")
	};

	public bool IsOpen { get; private set; }
	public string ActiveTab { get; set; } = "jobs";
	public F4Language Language { get; set; } = F4Language.En;

	private static readonly object SteamNameCacheLock = new();
	/// <summary> Persona name from <c>steamcommunity.com/profiles/*/ ?xml=1</c> only — primary source for leaderboard display. </summary>
	private static readonly Dictionary<long, string> SteamProfileXmlPersonaCache = new();

	private int _steamNameRevision;
	private RealTimeSince _steamNameFetchGap;
	private readonly HashSet<long> _steamNameFetchPending = new();

	/// <summary> Joined clients: synced PlaytimeJson/SpeedJson often empty; public GET has full table. </summary>
	private Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData> _clientLbSnapshot;
	private int _clientLbRevision;
	private bool _clientLbFetchInFlight;
	private TimeSince _clientLbSinceFetch = 999f;

	private static bool IsClientNotHost => Networking.IsActive && !Networking.IsHost;
	// Scene-instanced components may not run field initializers like a normal ctor; lock must never be null.
	private object _steamXmlLock;
	private Queue<(long SteamId, string Xml)> _steamXmlReady;

	private void EnsureSteamXmlLocks()
	{
		_steamXmlLock ??= new object();
		_steamXmlReady ??= new Queue<(long SteamId, string Xml)>();
	}

	private static string ResolveLeaderboardDisplayName( long steamId, string wireName )
	{
		if ( steamId == SteamIdRules.BotSteamIdSentinel )
			return "Bot";

		lock ( SteamNameCacheLock )
		{
			if ( steamId > 0 && SteamProfileXmlPersonaCache.TryGetValue( steamId, out var xmlName ) && !string.IsNullOrWhiteSpace( xmlName ) )
				return xmlName;
		}

		if ( TryGetLiveConnectionDisplayName( steamId, out var liveName ) )
			return liveName;

		if ( steamId <= 0 )
			return string.IsNullOrWhiteSpace( wireName ) ? "Unknown" : wireName;

		if ( !string.IsNullOrWhiteSpace( wireName ) && !IsWirePlaceholderDisplayName( wireName, steamId ) )
			return wireName;

		try
		{
			var f = new Friend( new SteamId( (ulong)steamId ) );
			if ( !string.IsNullOrWhiteSpace( f.Name ) && !IsUnresolvedSteamworksPersonaName( f.Name, steamId ) )
				return f.Name;
		}
		catch
		{
			// Steamworks lookup unavailable
		}

		return $"#{steamId}";
	}

	/// <summary> Other clients on this session — works when <see cref="PlayerData.DisplayName"/> is not synced yet or empty. </summary>
	private static bool TryGetLiveConnectionDisplayName( long steamId, out string displayName )
	{
		displayName = null;
		if ( steamId <= 0 || !Networking.IsActive )
			return false;

		foreach ( var c in Connection.All )
		{
			if ( c is null || !c.IsActive )
				continue;
			if ( c.SteamId.Value != steamId )
				continue;
			if ( string.IsNullOrWhiteSpace( c.DisplayName ) )
				continue;
			displayName = c.DisplayName.Trim();
			return true;
		}

		return false;
	}

	/// <summary> <see cref="Friend.Name"/> sometimes resolves to the numeric id (or empty) for non-friends — treat as unresolved so XML fetch can run. </summary>
	private static bool LooksLikeSteamIdInsteadOfPersonaName( string name, long steamId )
	{
		if ( string.IsNullOrWhiteSpace( name ) )
			return true;
		var t = name.Trim();
		if ( t == steamId.ToString() )
			return true;
		if ( t.Length >= 15 && t.Length <= 20 && t.All( char.IsDigit ) && long.TryParse( t, out var v ) && v == steamId )
			return true;
		return false;
	}

	/// <summary> Steamworks may return <c>[unknown]</c> / empty for non-friends — ignore and wait for profile XML. </summary>
	private static bool IsUnresolvedSteamworksPersonaName( string name, long steamId ) =>
		LooksLikeSteamIdInsteadOfPersonaName( name, steamId )
		|| name.Trim().Equals( "[unknown]", StringComparison.OrdinalIgnoreCase )
		|| name.Trim().Equals( "unknown", StringComparison.OrdinalIgnoreCase );

	private static bool IsWirePlaceholderDisplayName( string wireName, long steamId )
	{
		if ( string.IsNullOrWhiteSpace( wireName ) )
			return true;
		if ( wireName == $"#{steamId}" )
			return true;
		if ( wireName == steamId.ToString() )
			return true;
		if ( wireName.Length >= 15 && wireName.Length <= 20 && wireName.All( char.IsDigit ) && long.TryParse( wireName, out var v ) && v == steamId )
			return true;
		return wireName.StartsWith( "#", StringComparison.Ordinal ) && wireName.Length > 1 && long.TryParse( wireName.AsSpan( 1 ), out _ );
	}

	private void MaybeQueueSteamPersonaFetch()
	{
		if ( _steamNameFetchGap < 0.05f )
			return;

		_steamNameFetchGap = 0;

		var started = 0;
		foreach ( var steamId in CollectLeaderboardSteamIdsNeedingName() )
		{
			if ( _steamNameFetchPending.Contains( steamId ) )
				continue;
			_steamNameFetchPending.Add( steamId );
			FetchSteamPersonaXml( steamId );
			if ( ++started >= 16 )
				break;
		}
	}

	private IEnumerable<long> CollectLeaderboardSteamIdsNeedingName()
	{
		var seen = new HashSet<long>();
		foreach ( var r in GetPlaytimeLeaderboard().Concat( GetSpeedLeaderboard() ).Concat( GetMoneyLeaderboard() ) )
		{
			if ( r.SteamId <= 0 || !SteamIdRules.IsUsableSteam64Id( r.SteamId ) || !seen.Add( r.SteamId ) )
				continue;
			lock ( SteamNameCacheLock )
			{
				if ( SteamProfileXmlPersonaCache.TryGetValue( r.SteamId, out var have ) && !string.IsNullOrWhiteSpace( have ) )
					continue;
			}

			yield return r.SteamId;
		}
	}

	/// <summary> Same HTTP + error handling as Scoreboard/F4 avatar fetch; enqueue on main thread after <see cref="GameTask.MainThread"/>. </summary>
	private void FetchSteamPersonaXml( long steamId )
	{
		EnsureSteamXmlLocks();
		_ = FetchSteamPersonaXmlAsync( steamId );
	}

	private async Task FetchSteamPersonaXmlAsync( long steamId )
	{
		string xml = null;
		try
		{
			xml = await Http.RequestStringAsync( SteamCommunityProfileXml.ProfileXmlUrl( (ulong)steamId ) );
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"F4MenuRazor: Steam profile XML failed for {steamId}" );
		}

		await GameTask.MainThread();
		EnsureSteamXmlLocks();
		lock ( _steamXmlLock )
		{
			_steamXmlReady.Enqueue( (steamId, xml) );
		}
	}

	private void ApplyPendingSteamPersonaResults()
	{
		EnsureSteamXmlLocks();
		var any = false;
		while ( true )
		{
			(long steamId, string xml) item;
			lock ( _steamXmlLock )
			{
				if ( _steamXmlReady.Count == 0 )
					break;
				item = _steamXmlReady.Dequeue();
			}

			try
			{
				if ( SteamCommunityProfileXml.TryParsePersonaNameFromXml( item.xml, out var name ) && !string.IsNullOrWhiteSpace( name ) )
				{
					lock ( SteamNameCacheLock )
					{
						SteamProfileXmlPersonaCache[item.steamId] = name;
					}

					SteamPersonaCache.Set( item.steamId, name );
					any = true;
				}
			}
			finally
			{
				_steamNameFetchPending.Remove( item.steamId );
			}
		}

		if ( any )
		{
			_steamNameRevision++;
			StateHasChanged();
		}
	}

	private static string GetPlayerRank( ulong steamId, PlayerData playerData )
	{
		if ( (long)steamId == XAdmin.SuperAdminSteamId )
			return "superadmin";

		if ( playerData == null || string.IsNullOrWhiteSpace( playerData.Rank ) )
			return "player";

		return playerData.Rank.ToLowerInvariant();
	}

	private string FormatPlaytime( double totalTime ) =>
		PlaytimeFormat.Format( totalTime, Language switch
		{
			F4Language.En => PlaytimeFormat.Locale.En,
			F4Language.Fr => PlaytimeFormat.Locale.Fr,
			_ => PlaytimeFormat.Locale.Ru,
		} );

	private PersistentLeaderboardState GetLeaderboardState()
	{
		var fromHud = Scene?.GetAllComponents<PersistentLeaderboardState>().FirstOrDefault();
		if ( fromHud is not null && fromHud.IsValid() )
			return fromHud;

		// Fallback: HUD may live in a different loaded scene than Game.ActiveScene.
		return Game.ActiveScene?.GetAllComponents<PersistentLeaderboardState>().FirstOrDefault();
	}

	private bool TryGetMergedFromClientSnapshot( out List<LeaderboardWireRow> merged )
	{
		merged = null;
		if ( !IsClientNotHost )
			return false;
		if ( _clientLbSnapshot is not { Count: > 0 } )
			return false;
		merged = PersistentLeaderboardState.BuildMergedRowsFromSnapshot( _clientLbSnapshot );
		return true;
	}

	private void MaybeQueueClientLeaderboardFetch()
	{
		if ( !IsClientNotHost )
			return;
		if ( _clientLbFetchInFlight )
			return;
		if ( _clientLbSnapshot is not null && _clientLbSinceFetch < 15f )
			return;

		_clientLbFetchInFlight = true;
		_ = FetchClientLeaderboardSnapshotAsync();
	}

	private async Task FetchClientLeaderboardSnapshotAsync()
	{
		try
		{
			var snap = await PlayerStatsHttp.GetSnapshotAsync();
			_clientLbSnapshot = snap;
			_clientLbRevision++;
			StateHasChanged();
		}
		catch ( Exception e )
		{
			Log.Warning( e, "F4MenuRazor: client leaderboard fetch" );
		}
		finally
		{
			_clientLbFetchInFlight = false;
			_clientLbSinceFetch = 0;
		}
	}

	private IReadOnlyList<LbRow> GetPlaytimeLeaderboard()
	{
		var state = GetLeaderboardState();
		if ( state != null && !string.IsNullOrWhiteSpace( state.PlaytimeJson ) )
		{
			try
			{
				var rows = JsonSerializer.Deserialize<List<LeaderboardWireRow>>( state.PlaytimeJson, PersistentLeaderboardState.WireJsonOptions );
				if ( rows is { Count: > 0 } )
				{
					return rows.Select( x =>
					{
						var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
						var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
						return new LbRow(
							ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
							x.SteamId,
							GetPlayerRank( steamId, pd ),
							FormatPlaytime( x.TotalTime )
						);
					} ).ToList();
				}
			}
			catch
			{
				// fall back to online-only
			}
		}

		if ( TryGetMergedFromClientSnapshot( out var mergedPt ) )
		{
			return mergedPt
				.OrderByDescending( x => x.TotalTime )
				.Take( 10 )
				.Select( x =>
				{
					var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
					var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
					return new LbRow(
						ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
						x.SteamId,
						GetPlayerRank( steamId, pd ),
						FormatPlaytime( x.TotalTime )
					);
				} )
				.ToList();
		}

		return PlayerData.All
			.Select( pd => new
			{
				PlayerData = pd,
				TotalTime = pd.Components.Get<UTimeTracker>()?.TotalTime ?? 0d
			} )
			.OrderByDescending( x => x.TotalTime )
			.Take( 10 )
			.Select( x =>
			{
				var steamId = x.PlayerData.SteamId > 0 ? (ulong)x.PlayerData.SteamId : 0UL;
				return new LbRow(
					string.IsNullOrWhiteSpace( x.PlayerData.DisplayName ) ? "Unknown Player" : x.PlayerData.DisplayName,
					x.PlayerData.SteamId,
					GetPlayerRank( steamId, x.PlayerData ),
					FormatPlaytime( x.TotalTime )
				);
			} )
			.ToList();
	}

	private IReadOnlyList<LbRow> GetSpeedLeaderboard()
	{
		var state = GetLeaderboardState();
		if ( state != null && !string.IsNullOrWhiteSpace( state.SpeedJson ) )
		{
			try
			{
				var rows = JsonSerializer.Deserialize<List<LeaderboardWireRow>>( state.SpeedJson, PersistentLeaderboardState.WireJsonOptions );
				if ( rows is { Count: > 0 } )
				{
					return rows.Select( x =>
					{
						var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
						var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
						return new LbRow(
							ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
							x.SteamId,
							GetPlayerRank( steamId, pd ),
							FormatMaxSpeed( x.MaxSpeedKmh )
						);
					} ).ToList();
				}
			}
			catch
			{
				// fall back to online-only
			}
		}

		if ( TryGetMergedFromClientSnapshot( out var mergedSp ) )
		{
			return mergedSp
				.OrderByDescending( x => x.MaxSpeedKmh )
				.Take( 10 )
				.Select( x =>
				{
					var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
					var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
					return new LbRow(
						ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
						x.SteamId,
						GetPlayerRank( steamId, pd ),
						FormatMaxSpeed( x.MaxSpeedKmh )
					);
				} )
				.ToList();
		}

		return PlayerData.All
			.Select( pd => new
			{
				PlayerData = pd,
				MaxKmh = Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f )
			} )
			.OrderByDescending( x => x.MaxKmh )
			.Take( 10 )
			.Select( x =>
			{
				var steamId = x.PlayerData.SteamId > 0 ? (ulong)x.PlayerData.SteamId : 0UL;
				return new LbRow(
					string.IsNullOrWhiteSpace( x.PlayerData.DisplayName ) ? "Unknown Player" : x.PlayerData.DisplayName,
					x.PlayerData.SteamId,
					GetPlayerRank( steamId, x.PlayerData ),
					FormatMaxSpeed( x.MaxKmh )
				);
			} )
			.ToList();
	}

	private IReadOnlyList<LbRow> GetMoneyLeaderboard()
	{
		var state = GetLeaderboardState();
		if ( state != null && !string.IsNullOrWhiteSpace( state.MoneyJson ) )
		{
			try
			{
				var rows = JsonSerializer.Deserialize<List<LeaderboardWireRow>>( state.MoneyJson, PersistentLeaderboardState.WireJsonOptions );
				if ( rows is { Count: > 0 } )
				{
					return rows.Select( x =>
					{
						var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
						var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
						return new LbRow(
							ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
							x.SteamId,
							GetPlayerRank( steamId, pd ),
							FormatMoney( x.Money )
						);
					} ).ToList();
				}
			}
			catch
			{
				// fall back to online-only
			}
		}

		if ( TryGetMergedFromClientSnapshot( out var mergedMn ) )
		{
			return mergedMn
				.OrderByDescending( x => x.Money )
				.Take( 10 )
				.Select( x =>
				{
					var steamId = x.SteamId > 0 ? (ulong)x.SteamId : 0UL;
					var pd = PlayerData.All.FirstOrDefault( p => p.SteamId == x.SteamId );
					return new LbRow(
						ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
						x.SteamId,
						GetPlayerRank( steamId, pd ),
						FormatMoney( x.Money )
					);
				} )
				.ToList();
		}

		return PlayerData.All
			.Where( pd => pd.IsValid() && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			.OrderByDescending( pd => pd.Money )
			.Take( 10 )
			.Select( pd =>
			{
				var steamId = pd.SteamId > 0 ? (ulong)pd.SteamId : 0UL;
				return new LbRow(
					string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Unknown Player" : pd.DisplayName,
					pd.SteamId,
					GetPlayerRank( steamId, pd ),
					FormatMoney( pd.Money )
				);
			} )
			.ToList();
	}

	/// <summary> Up to 10 leaderboard rows + optional 11th row for local player when outside top 10. </summary>
	private IReadOnlyList<LbViewRow> GetPlaytimeLeaderboardView()
	{
		var rows = GetPlaytimeLeaderboard();
		var localSteam = Connection.Local?.SteamId.Value ?? 0L;
		var localPd = localSteam > 0 ? PlayerData.For( Connection.Local ) : null;
		var list = new List<LbViewRow>();
		for ( var i = 0; i < rows.Count; i++ )
		{
			var r = rows[i];
			var isSelf = localSteam > 0 && r.SteamId == localSteam;
			var rowPlace = i + 1;
			if ( isSelf && localPd is { IsValid: true } && localPd.LeaderboardPlaytimePlace > 0 )
				rowPlace = localPd.LeaderboardPlaytimePlace;
			list.Add( new LbViewRow( rowPlace, r.Name, r.SteamId, r.Rank, r.Stat, isSelf ) );
		}

		if ( localSteam <= 0 || rows.Any( x => x.SteamId == localSteam ) )
			return list;

		var pd = PlayerData.For( Connection.Local );
		if ( pd is null || !pd.IsValid() )
			return list;

		var selfGlobalPlace = pd.LeaderboardPlaytimePlace > 0
			? pd.LeaderboardPlaytimePlace
			: GetFallbackPlaytimeRank( localSteam );
		if ( selfGlobalPlace <= 10 )
			return list;

		var stat = FormatPlaytime( pd.Components.Get<UTimeTracker>()?.TotalTime ?? 0d );
		var rank = GetPlayerRank( (ulong)localSteam, pd );
		var name = string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Player" : pd.DisplayName;
		list.Add( new LbViewRow( selfGlobalPlace, name, localSteam, rank, stat, true ) );
		return list;
	}

	private IReadOnlyList<LbViewRow> GetSpeedLeaderboardView()
	{
		var rows = GetSpeedLeaderboard();
		var localSteam = Connection.Local?.SteamId.Value ?? 0L;
		var localPd = localSteam > 0 ? PlayerData.For( Connection.Local ) : null;
		var list = new List<LbViewRow>();
		for ( var i = 0; i < rows.Count; i++ )
		{
			var r = rows[i];
			var isSelf = localSteam > 0 && r.SteamId == localSteam;
			var rowPlace = i + 1;
			if ( isSelf && localPd is { IsValid: true } && localPd.LeaderboardSpeedPlace > 0 )
				rowPlace = localPd.LeaderboardSpeedPlace;
			list.Add( new LbViewRow( rowPlace, r.Name, r.SteamId, r.Rank, r.Stat, isSelf ) );
		}

		if ( localSteam <= 0 || rows.Any( x => x.SteamId == localSteam ) )
			return list;

		var pd = PlayerData.For( Connection.Local );
		if ( pd is null || !pd.IsValid() )
			return list;

		var selfGlobalPlace = pd.LeaderboardSpeedPlace > 0
			? pd.LeaderboardSpeedPlace
			: GetFallbackSpeedRank( localSteam );
		if ( selfGlobalPlace <= 10 )
			return list;

		var kmh = Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f );
		var stat = FormatMaxSpeed( kmh );
		var rank = GetPlayerRank( (ulong)localSteam, pd );
		var name = string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Player" : pd.DisplayName;
		list.Add( new LbViewRow( selfGlobalPlace, name, localSteam, rank, stat, true ) );
		return list;
	}

	private IReadOnlyList<LbViewRow> GetMoneyLeaderboardView()
	{
		var rows = GetMoneyLeaderboard();
		var localSteam = Connection.Local?.SteamId.Value ?? 0L;
		var localPd = localSteam > 0 ? PlayerData.For( Connection.Local ) : null;
		var list = new List<LbViewRow>();
		for ( var i = 0; i < rows.Count; i++ )
		{
			var r = rows[i];
			var isSelf = localSteam > 0 && r.SteamId == localSteam;
			var rowPlace = i + 1;
			if ( isSelf && localPd is { IsValid: true } && localPd.LeaderboardMoneyPlace > 0 )
				rowPlace = localPd.LeaderboardMoneyPlace;
			list.Add( new LbViewRow( rowPlace, r.Name, r.SteamId, r.Rank, r.Stat, isSelf ) );
		}

		if ( localSteam <= 0 || rows.Any( x => x.SteamId == localSteam ) )
			return list;

		var pd = PlayerData.For( Connection.Local );
		if ( pd is null || !pd.IsValid() )
			return list;

		var selfGlobalPlace = pd.LeaderboardMoneyPlace > 0
			? pd.LeaderboardMoneyPlace
			: GetFallbackMoneyRank( localSteam );
		if ( selfGlobalPlace <= 10 )
			return list;

		var stat = FormatMoney( pd.Money );
		var rank = GetPlayerRank( (ulong)localSteam, pd );
		var name = string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Player" : pd.DisplayName;
		list.Add( new LbViewRow( selfGlobalPlace, name, localSteam, rank, stat, true ) );
		return list;
	}

	private static int GetFallbackPlaytimeRank( long steamId )
	{
		var ordered = PlayerData.All
			.Where( p => p.IsValid() && SteamIdRules.IsUsableSteam64Id( p.SteamId ) )
			.Select( p => new { p, t = p.Components.Get<UTimeTracker>()?.TotalTime ?? 0d } )
			.OrderByDescending( x => x.t )
			.Select( x => x.p )
			.ToList();
		var idx = ordered.FindIndex( p => p.SteamId == steamId );
		return idx >= 0 ? idx + 1 : 0;
	}

	private static int GetFallbackSpeedRank( long steamId )
	{
		var ordered = PlayerData.All
			.Where( p => p.IsValid() && SteamIdRules.IsUsableSteam64Id( p.SteamId ) )
			.Select( p => new { p, k = Math.Max( p.MaxSpeedKmhRecord, p.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f ) } )
			.OrderByDescending( x => x.k )
			.Select( x => x.p )
			.ToList();
		var idx = ordered.FindIndex( p => p.SteamId == steamId );
		return idx >= 0 ? idx + 1 : 0;
	}

	private static int GetFallbackMoneyRank( long steamId )
	{
		var ordered = PlayerData.All
			.Where( p => p.IsValid() && SteamIdRules.IsUsableSteam64Id( p.SteamId ) )
			.OrderByDescending( p => p.Money )
			.ToList();
		var idx = ordered.FindIndex( p => p.SteamId == steamId );
		return idx >= 0 ? idx + 1 : 0;
	}

	private static string FormatMoney( long amount ) => $"${amount:N0}";

	private static string FormatMaxSpeed( float kmh )
	{
		if ( kmh < 0.5f )
			return "0 km/h";
		return kmh >= 100f ? $"{kmh:0} km/h" : $"{kmh:0} km/h";
	}

	private (string Name, string Rank, long SteamId) GetLocalUser()
	{
		var c = Connection.Local;
		if ( c == null )
			return ("Player", "player", 0);

		var pd = PlayerData.For( c );
		var sid = c.SteamId;
		var rank = GetPlayerRank( sid.ValueUnsigned, pd );
		var name = c.DisplayName ?? "Player";
		return (name, rank, sid.Value);
	}

	private F4Strings T => F4Strings.For( Language );

	public void SetTab( string tab )
	{
		ActiveTab = tab;
		if ( tab == "leaderboards" && IsClientNotHost )
			_clientLbSinceFetch = 999f;
		if ( tab == "settings" )
			SyncMusicPlaylistDraftFromPlayer();
		StateHasChanged();
	}

	public void SetLanguage( F4Language lang )
	{
		Language = lang;
		StateHasChanged();
	}

	private bool PostProcessingEnabled => GamePreferences.PostProcessing;

	private void TogglePostProcessing()
	{
		GamePreferences.PostProcessing = !GamePreferences.PostProcessing;
		StateHasChanged();
	}

	public void Close()
	{
		if ( !IsOpen )
			return;

		IsOpen = false;
		InputFocus.Clear();
		Mouse.Visibility = MouseVisibility.Auto;
		StateHasChanged();
	}

	private void OpenDiscordInvite()
	{
		if ( Scene.IsEditor )
			return;

		var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
		if ( screenPanel == null )
			return;

		if ( _discordWeb == null || !_discordWeb.IsValid )
		{
			_discordWeb = new WebPanel();
			_discordWeb.Parent = screenPanel.GetPanel();
			_discordWeb.Style.Width = Length.Percent( 100 );
			_discordWeb.Style.Height = Length.Percent( 100 );
			_discordWeb.Style.Position = PositionMode.Absolute;
			_discordWeb.Style.Left = 0;
			_discordWeb.Style.Top = 0;
			_discordWeb.Style.PointerEvents = PointerEvents.All;
			_discordWeb.Style.ZIndex = 1100;
		}

		_discordWeb.Url = DiscordInviteUrl;
		_discordWeb.Style.Display = DisplayMode.Flex;
		_discordWebOpen = true;
		Mouse.Visibility = MouseVisibility.Visible;
		Close();
	}

	private void CloseDiscordWebPanel()
	{
		if ( _discordWeb == null || !_discordWeb.IsValid )
			return;

		_discordWeb.Style.Display = DisplayMode.None;
		_discordWebOpen = false;
		InputFocus.Clear();
		Mouse.Visibility = MouseVisibility.Auto;
	}

	protected override void OnDestroy()
	{
		_discordWeb?.Delete();
		_discordWeb = null;
		_discordWebOpen = false;
		base.OnDestroy();
	}

	public void Toggle()
	{
		if ( Scene.IsEditor )
			return;

		IsOpen = !IsOpen;
		if ( IsOpen )
		{
			Mouse.Visibility = MouseVisibility.Visible;
			Panel.AcceptsFocus = true;
			if ( ActiveTab == "settings" )
				SyncMusicPlaylistDraftFromPlayer();
		}
		else
		{
			InputFocus.Clear();
			Mouse.Visibility = MouseVisibility.Auto;
			Panel.AcceptsFocus = false;
		}

		StateHasChanged();
	}

	protected override void OnStart()
	{
		EnsureSteamXmlLocks();
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0;
		Panel.Style.Top = 0;
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.ZIndex = 1001;
		Panel.AcceptsFocus = false;
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor )
			return;

		ApplyPendingSteamPersonaResults();

		if ( Input.Pressed( "OpenDiscordTab" ) && !_discordWebOpen )
		{
			if ( !IsOpen )
			{
				IsOpen = true;
				Mouse.Visibility = MouseVisibility.Visible;
				Panel.AcceptsFocus = true;
			}

			SetTab( "socials" );
		}
		else if ( Input.Pressed( "F4Menu" ) )
			Toggle();

		if ( IsOpen && ActiveTab == "leaderboards" )
		{
			MaybeQueueSteamPersonaFetch();
			MaybeQueueClientLeaderboardFetch();
		}

		if ( IsOpen && Input.EscapePressed )
		{
			Input.EscapePressed = false;
			Close();
		}

		if ( _discordWebOpen && _discordWeb is { IsValid: true } && Input.EscapePressed )
		{
			Input.EscapePressed = false;
			CloseDiscordWebPanel();
		}
	}

	protected override int BuildHash()
	{
		var user = GetLocalUser();
		var musicPlaylist = GetLocalPlayerMusicPlaylistUrl();
		var ptHash = 0;
		var spHash = 0;

		// Only hash leaderboard rows when that tab is active. Otherwise we still call PlayerData / JSON work every frame
		// and can throw if Game.ActiveScene is briefly null on clients — which breaks the entire Razor tree for all tabs.
		var mhHash = 0;
		if ( IsOpen && ActiveTab == "leaderboards" )
		{
			try
			{
				foreach ( var r in GetPlaytimeLeaderboardView() )
					ptHash = HashCode.Combine( ptHash, r.Place, r.Name, r.SteamId, r.Stat, r.Rank, r.IsSelf );

				foreach ( var r in GetSpeedLeaderboardView() )
					spHash = HashCode.Combine( spHash, r.Place, r.Name, r.SteamId, r.Stat, r.Rank, r.IsSelf );

				foreach ( var r in GetMoneyLeaderboardView() )
					mhHash = HashCode.Combine( mhHash, r.Place, r.Name, r.SteamId, r.Stat, r.Rank, r.IsSelf );
			}
			catch ( Exception e )
			{
				Log.Warning( e, "F4MenuRazor: leaderboard hash" );
			}
		}

		var lb = GetLeaderboardState();
		var core = HashCode.Combine(
			HashCode.Combine( HashCode.Combine( IsOpen, ActiveTab, Language, user.Name, user.Rank, user.SteamId, ptHash, spHash ), mhHash ),
			_steamNameRevision );
		return HashCode.Combine( HashCode.Combine( core, lb?.Revision ?? 0 ), HashCode.Combine( _clientLbRevision, musicPlaylist, _musicPlaylistInput ?? "", GamePreferences.PostProcessing ) );
	}

	public readonly record struct LbRow( string Name, long SteamId, string Rank, string Stat );

	public readonly record struct LbViewRow( int Place, string Name, long SteamId, string Rank, string Stat, bool IsSelf );

	public enum F4Language
	{
		Ru,
		En,
		Fr
	}

	public readonly struct F4Strings
	{
		public string NavJobs { get; init; }
		public string NavLeaderboards { get; init; }
		public string NavSettings { get; init; }
		public string NavDonate { get; init; }
		public string NavSocials { get; init; }
		public string JobsTitle { get; init; }
		public string LeaderboardsTitle { get; init; }
		public string TopPlaytime { get; init; }
		public string TopMaxSpeed { get; init; }
		public string TopMoney { get; init; }
		public string ColPlace { get; init; }
		public string ColPlayer { get; init; }
		public string ColTime { get; init; }
		public string ColMaxSpeed { get; init; }
		public string ColMoney { get; init; }
		public string ColRank { get; init; }
		public string PremiumPerMonth { get; init; }
		public string SettingsTitle { get; init; }
		public string LanguageTitle { get; init; }
		public string LanguageDescription { get; init; }
		public string PostProcessingTitle { get; init; }
		public string PostProcessingHint { get; init; }
		public string MusicPlaylistTitle { get; init; }
		public string MusicPlaylistDescription { get; init; }
		public string MusicPlaylistPlaceholder { get; init; }
		public string MusicPlaylistSave { get; init; }
		public string MusicPlaylistReset { get; init; }
		public string PremiumTitle { get; init; }
		public string PremiumPlan { get; init; }
		public string PremiumDescription { get; init; }
		public string PremiumUnavailable { get; init; }
		public string SocialsTitle { get; init; }
		public string DiscordTitle { get; init; }
		public string DiscordDescription { get; init; }
		public string DiscordButton { get; init; }
		public string SelectJob { get; init; }
		public string MenuLabel { get; init; }
		public string RankPlayer { get; init; }
		public string RankAdmin { get; init; }
		public string RankSuperadmin { get; init; }

		public static F4Strings For( F4Language lang ) => lang switch
		{
			F4Language.En => En,
			F4Language.Fr => Fr,
			_ => Ru
		};

		private static readonly F4Strings Ru = new()
		{
			NavJobs = "Работы",
			NavLeaderboards = "Лидеры",
			NavSettings = "Настройки",
			NavDonate = "Премиум",
			NavSocials = "Соцсети",
			JobsTitle = "Доступные работы",
			LeaderboardsTitle = "Лидеры сервера",
			TopPlaytime = "Топ по времени",
			TopMaxSpeed = "Максимальная скорость",
			TopMoney = "Деньги",
			ColPlace = "#",
			ColPlayer = "Игрок",
			ColTime = "Время",
			ColMaxSpeed = "Скорость",
			ColMoney = "$",
			ColRank = "Статус",
			PremiumPerMonth = "/ мес",
			SettingsTitle = "Настройки",
			LanguageTitle = "Язык интерфейса",
			LanguageDescription = "Выбери язык для всех надписей в F4 menu.",
			PostProcessingTitle = "Постобработка",
			PostProcessingHint = "Отключите, если у вас есть артефакты изображения.",
			MusicPlaylistTitle = "Плейлист SoundCloud",
			MusicPlaylistDescription = "Вставь ссылку на плейлист или embed SoundCloud. Пустое поле вернет стандартный плейлист сервера.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Сохранить",
			MusicPlaylistReset = "Сбросить",
			PremiumTitle = "Премиум статус",
			PremiumPlan = "ПРЕМИУМ АККАУНТ",
			PremiumDescription = "Эксклюзивные VIP работы, двойные ежедневные награды и специальный значок в чате!",
			PremiumUnavailable = "Сейчас недоступно",
			SocialsTitle = "Discord",
			DiscordTitle = "Наш Discord",
			DiscordDescription = "Ежедневные новости, розыгрыши и активности сообщества.",
			DiscordButton = "Перейти в Discord",
			SelectJob = "Выбрать",
			MenuLabel = "F4 MENU",
			RankPlayer = "Игрок",
			RankAdmin = "Админ",
			RankSuperadmin = "Суперадмин"
		};

		private static readonly F4Strings En = new()
		{
			NavJobs = "Jobs",
			NavLeaderboards = "Leaderboards",
			NavSettings = "Settings",
			NavDonate = "Premium",
			NavSocials = "Socials",
			JobsTitle = "Available Jobs",
			LeaderboardsTitle = "Server Leaderboards",
			TopPlaytime = "Top Playtime",
			TopMaxSpeed = "Max Speed",
			TopMoney = "Money",
			ColPlace = "#",
			ColPlayer = "Player",
			ColTime = "Time",
			ColMaxSpeed = "Speed",
			ColMoney = "$",
			ColRank = "Rank",
			PremiumPerMonth = "/ mo",
			SettingsTitle = "Settings",
			LanguageTitle = "Interface Language",
			LanguageDescription = "Choose the language for all F4 menu labels.",
			PostProcessingTitle = "Post-processing",
			PostProcessingHint = "Turn off if you have image artifacts.",
			MusicPlaylistTitle = "SoundCloud Playlist",
			MusicPlaylistDescription = "Paste a SoundCloud playlist link or embed. Leave it empty to use the server default playlist.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Save",
			MusicPlaylistReset = "Reset",
			PremiumTitle = "Premium Status",
			PremiumPlan = "PREMIUM MEMBER",
			PremiumDescription = "Exclusive VIP jobs, double daily rewards, and a special chat badge!",
			PremiumUnavailable = "Currently Unavailable",
			SocialsTitle = "Discord",
			DiscordTitle = "Join Discord",
			DiscordDescription = "Daily updates, giveaways and community events.",
			DiscordButton = "Open Discord",
			SelectJob = "Select",
			MenuLabel = "F4 MENU",
			RankPlayer = "Player",
			RankAdmin = "Admin",
			RankSuperadmin = "Superadmin"
		};

		private static readonly F4Strings Fr = new()
		{
			NavJobs = "Metiers",
			NavLeaderboards = "Classements",
			NavSettings = "Parametres",
			NavDonate = "Premium",
			NavSocials = "Reseaux",
			JobsTitle = "Metiers disponibles",
			LeaderboardsTitle = "Classements du serveur",
			TopPlaytime = "Top temps de jeu",
			TopMaxSpeed = "Vitesse max",
			TopMoney = "Argent",
			ColPlace = "#",
			ColPlayer = "Joueur",
			ColTime = "Temps",
			ColMaxSpeed = "Vitesse",
			ColMoney = "$",
			ColRank = "Rang",
			PremiumPerMonth = "/ mois",
			SettingsTitle = "Parametres",
			LanguageTitle = "Langue de l interface",
			LanguageDescription = "Choisis la langue de toutes les inscriptions du menu F4.",
			PostProcessingTitle = "Post-traitement",
			PostProcessingHint = "Desactivez si vous avez des artefacts d'image.",
			MusicPlaylistTitle = "Playlist SoundCloud",
			MusicPlaylistDescription = "Colle un lien de playlist SoundCloud ou un embed. Laisse vide pour utiliser la playlist par defaut du serveur.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Enregistrer",
			MusicPlaylistReset = "Reinitialiser",
			PremiumTitle = "Statut Premium",
			PremiumPlan = "MEMBRE PREMIUM",
			PremiumDescription = "Metiers VIP exclusifs, recompenses quotidiennes doublees et badge special dans le chat !",
			PremiumUnavailable = "Indisponible pour le moment",
			SocialsTitle = "Discord",
			DiscordTitle = "Rejoindre Discord",
			DiscordDescription = "Actus quotidiennes, cadeaux et evenements communautaires.",
			DiscordButton = "Ouvrir Discord",
			SelectJob = "Choisir",
			MenuLabel = "F4 MENU",
			RankPlayer = "Joueur",
			RankAdmin = "Admin",
			RankSuperadmin = "Superadmin"
		};
	}

	public static string JobName( F4Language lang, string jobId ) => (lang, jobId) switch
	{
		(F4Language.En, "racer") => "Racer",
		(F4Language.En, "police") => "Police Officer",
		(F4Language.En, "taxi") => "Taxi Driver",
		(F4Language.Fr, "racer") => "Pilote",
		(F4Language.Fr, "police") => "Policier",
		(F4Language.Fr, "taxi") => "Chauffeur de taxi",
		(_, "racer") => "Гонщик",
		(_, "police") => "Полицейский",
		(_, "taxi") => "Таксист",
		_ => "—"
	};

	public static string JobDesc( F4Language lang, string jobId ) => (lang, jobId) switch
	{
		(F4Language.En, "racer") => "Street and track racing, fastest lines, pure adrenaline.",
		(F4Language.En, "police") => "Patrol the city, respond to calls, keep traffic in check.",
		(F4Language.En, "taxi") => "Pick up passengers and get them across town on time.",
		(F4Language.Fr, "racer") => "Courses de rue et circuit, vitesse et precision.",
		(F4Language.Fr, "police") => "Patrouille, interventions, securite sur la route.",
		(F4Language.Fr, "taxi") => "Transportez les passagers dans toute la ville.",
		(_, "racer") => "Уличные заезды и трасса: скорость, траектория, адреналин.",
		(_, "police") => "Патруль, выезды по вызовам, порядок на дорогах.",
		(_, "taxi") => "Вози пассажиров по городу и успевай к заказам.",
		_ => ""
	};

	public string RankLabel( string rank ) => rank?.ToLowerInvariant() switch
	{
		"superadmin" => T.RankSuperadmin,
		"admin" => T.RankAdmin,
		_ => T.RankPlayer
	};

	public static string AvatarSrc( long steamId ) => steamId > 0 ? $"avatar:{(ulong)steamId}" : "";
}
