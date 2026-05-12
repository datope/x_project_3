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
	private const string DiscordInviteUrl = "https://discord.gg/ZhDw5M9xPY";
	private int _discordRevision;

	public string DiscordInviteDisplay
	{
		get => "discord.gg/ZhDw5M9xPY";
		set => _discordRevision++;
	}

	private WebPanel _discordWeb;
	private Panel _discordWebCloseHost;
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
	private static Texture _texJobTruck;

	public static Texture TexFlagRu => _texFlagRu ??= LoadF4TextureSafe( "ui/f4/flag-ru.png" );
	public static Texture TexFlagGb => _texFlagGb ??= LoadF4TextureSafe( "ui/f4/flag-gb.png" );
	public static Texture TexFlagFr => _texFlagFr ??= LoadF4TextureSafe( "ui/f4/flag-fr.png" );
	public static Texture TexDiscord => _texDiscord ??= LoadF4TextureSafe( "ui/f4/discord.png" );
	private static Texture _texDiscordBg;
	public static Texture TexDiscordBg => _texDiscordBg ??= LoadF4TextureSafe( "ui/f4/discord_bg.png" );
	public static Texture TexCrown => _texCrown ??= LoadF4TextureSafe( "ui/f4/icon-crown.png" );
	public static Texture TexJobRacer => _texJobRacer ??= LoadF4TextureSafe( "ui/f4/job-racer.png" );
	public static Texture TexJobPolice => _texJobPolice ??= LoadF4TextureSafe( "ui/f4/job-police.png" );
	public static Texture TexJobTaxi => _texJobTaxi ??= LoadF4TextureSafe( "ui/f4/job-taxi.png" );
	public static Texture TexJobTruck => _texJobTruck ??= TexJobTaxi;

	public static Texture JobCardTexture( string jobId ) => jobId switch
	{
		"racer" => TexJobRacer,
		"police" => TexJobPolice,
		"taxi" => TexJobTaxi,
		"truck" => TexJobTruck,
		_ => TexJobRacer
	};

	public static readonly (string Id, string ThemeClass)[] JobDefs =
	{
		("racer", "job-racer"),
		("police", "job-police"),
		("taxi", "job-taxi"),
		("truck", "job-truck")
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

	private const int LbPageSize = 5;

	/// <summary> 0-based indices for pagination controls; <c>-1</c> = ellipsis. </summary>
	private IReadOnlyList<int> GetLbPageButtons( int currentPage0, int totalPages ) =>
		LeaderboardPagination.GetPageIndicesWithEllipsis( currentPage0, totalPages );

	private int _playtimePage;
	private int _skillChainPage;
	private int _speedPage;
	private int _moneyPage;
	private int _speedTrapPage;
	private int _timeTrialPage;
	private int _dragstripPage;
	private int _dragyPage;
	private int _cakesPage;
	private string _speedTrapTab = "trap_1";
	private string _timeTrialTab = TimeTrial1Data.TrialId;
	private string _dragstripTab = DragData.GetRecordId( DragDistance.OneEighth );
	private string _dragyTab = "0_60";
	private Dictionary<string, F4LeaderboardPageState> _f4LeaderboardPages;
	private HashSet<string> _f4LeaderboardFetches;
	private int _f4LeaderboardRevision;
	private int _f4LeaderboardNameRevision = -1;
	private int _leaderboardsRefreshGeneration;
	private float _leaderboardsRefreshCooldownUntil;

	private static readonly LbTab[] SpeedTrapTabs =
	{
		new( "trap_1", "1" ),
		new( "trap_2", "2" ),
		new( "trap_3", "3" ),
		new( "trap_4", "4" ),
		new( "trap_5", "5" )
	};

	private static readonly LbTab[] TimeTrialTabs =
	{
		new( TimeTrial1Data.TrialId, "Parking Uphill" ),
		new( TimeTrial2Data.TrialId, "Circuit" ),
		new( TimeTrial3Data.TrialId, "City Trial" )
	};

	private static readonly LbTab[] DragstripTabs =
	{
		new( DragData.GetRecordId( DragDistance.OneEighth ), "1/8 mile" ),
		new( DragData.GetRecordId( DragDistance.OneQuarter ), "1/4 mile" ),
		new( DragData.GetRecordId( DragDistance.OneHalf ), "1/2 mile" )
	};

	private static readonly LbTab[] DragyTabs =
	{
		new( "0_60", "0-60" ),
		new( "0_100", "0-100" ),
		new( "0_200", "0-200" ),
		new( "0_300", "0-300" ),
		new( "0_400", "0-400" ),
		new( "0_500", "0-500" )
	};

	private object _steamXmlLock;
	private Queue<(long SteamId, string Xml)> _steamXmlReady;

	private sealed class F4LeaderboardPageState
	{
		public List<LbViewRow> Rows { get; set; } = new();
		public LbViewRow? SelfRow { get; set; }
		public int TotalPages { get; set; } = 1;
		public int Page { get; set; }
	}

	private void EnsureSteamXmlLocks()
	{
		_steamXmlLock ??= new object();
		_steamXmlReady ??= new Queue<(long SteamId, string Xml)>();
	}

	private void EnsureF4LeaderboardCache()
	{
		_f4LeaderboardPages ??= new Dictionary<string, F4LeaderboardPageState>( StringComparer.Ordinal );
		_f4LeaderboardFetches ??= new HashSet<string>( StringComparer.Ordinal );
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
		EnsureF4LeaderboardCache();
		var seen = new HashSet<long>();
		foreach ( var r in _f4LeaderboardPages.Values.SelectMany( page => page.SelfRow.HasValue
			? page.Rows.Concat( new[] { page.SelfRow.Value } )
			: page.Rows ) )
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
			return XAdmin.GetVisibleRank( steamId, playerData );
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
		try
		{
			var fromHud = Scene?.GetAllComponents<PersistentLeaderboardState>().FirstOrDefault();
			if ( fromHud is not null && fromHud.IsValid() )
				return fromHud;

			// Fallback: HUD may live in a different loaded scene than Game.ActiveScene.
			return Game.ActiveScene?.GetAllComponents<PersistentLeaderboardState>().FirstOrDefault();
		}
		catch ( Exception e )
		{
			Log.Warning( e, "F4MenuRazor: GetLeaderboardState" );
			return null;
		}
	}

	private IEnumerable<KeyValuePair<long, PlayerStatsHttp.PlayerLocalStatsData>> GetStatsSnapshotRows()
	{
		var source = PlayerStatsHttp.LastSnapshot;
		foreach ( var kv in source )
		{
			if ( !IsLeaderboardSteamId( kv.Key ) || kv.Value is null )
				continue;

			yield return kv;
		}
	}

	private static string F4LeaderboardCacheKey( string kind, string key, int page ) =>
		$"{kind}:{key}:{page}";

	private void QueueF4LeaderboardFetches()
	{
		QueueF4LeaderboardFetchesWithGeneration( _leaderboardsRefreshGeneration );
	}

	private void QueueF4LeaderboardFetchesWithGeneration( int refreshGeneration )
	{
		EnsureF4LeaderboardCache();

		QueueF4LeaderboardFetch( "playtime", "", _playtimePage, refreshGeneration );
		QueueF4LeaderboardFetch( "skillchain", "", _skillChainPage, refreshGeneration );
		QueueF4LeaderboardFetch( "speed", "", _speedPage, refreshGeneration );
		QueueF4LeaderboardFetch( "money", "", _moneyPage, refreshGeneration );
		QueueF4LeaderboardFetch( "speedtrap", _speedTrapTab, _speedTrapPage, refreshGeneration );
		QueueF4LeaderboardFetch( "timetrial", _timeTrialTab, _timeTrialPage, refreshGeneration );
		QueueF4LeaderboardFetch( "drag", _dragstripTab, _dragstripPage, refreshGeneration );
		QueueF4LeaderboardFetch( "dragy", _dragyTab, _dragyPage, refreshGeneration );
		QueueF4LeaderboardFetch( "cakes", "", _cakesPage, refreshGeneration );
	}

	private void RefreshLeaderboardsClicked()
	{
		if ( (float)Time.Now < _leaderboardsRefreshCooldownUntil )
			return;

		_leaderboardsRefreshCooldownUntil = (float)Time.Now + 0.75f;
		_leaderboardsRefreshGeneration++;
		LeaderboardsHttp.InvalidatePageCache();
		EnsureF4LeaderboardCache();
		_f4LeaderboardPages.Clear();
		_f4LeaderboardFetches.Clear();
		_f4LeaderboardRevision++;
		QueueF4LeaderboardFetchesWithGeneration( _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void QueueF4LeaderboardFetch( string kind, string key, int page, int refreshGeneration )
	{
		EnsureF4LeaderboardCache();
		var cacheKey = F4LeaderboardCacheKey( kind, key, page );
		if ( _f4LeaderboardPages.ContainsKey( cacheKey ) || _f4LeaderboardFetches.Contains( cacheKey ) )
			return;

		_f4LeaderboardFetches.Add( cacheKey );
		_ = FetchF4LeaderboardPageAsync( kind, key, page, cacheKey, refreshGeneration );
	}

	private async Task FetchF4LeaderboardPageAsync( string kind, string key, int pageIndex, string cacheKey, int refreshGeneration )
	{
		try
		{
			var page = await LeaderboardsHttp.GetPageAsync( kind, key, pageIndex, LbPageSize, Connection.Local?.SteamId.Value ?? 0L );
			await GameTask.MainThread();
			if ( refreshGeneration != _leaderboardsRefreshGeneration )
				return;

			EnsureF4LeaderboardCache();

			if ( page is not null )
			{
				_f4LeaderboardPages[cacheKey] = ConvertF4LeaderboardPage( kind, page );
				_f4LeaderboardRevision++;
			}
			else
			{
				_f4LeaderboardPages[cacheKey] = new F4LeaderboardPageState
				{
					Page = pageIndex,
					TotalPages = 1
				};
				_f4LeaderboardRevision++;
			}
		}
		finally
		{
			if ( refreshGeneration == _leaderboardsRefreshGeneration )
			{
				EnsureF4LeaderboardCache();
				_f4LeaderboardFetches.Remove( cacheKey );
			}
		}
	}

	private F4LeaderboardPageState ConvertF4LeaderboardPage( string kind, LeaderboardsHttp.LeaderboardPage page )
	{
		var rows = page.Rows.Select( row => ConvertF4LeaderboardRow( kind, row ) ).ToList();
		return new F4LeaderboardPageState
		{
			Rows = rows,
			SelfRow = page.SelfRow is null ? null : ConvertF4LeaderboardRow( kind, page.SelfRow ),
			TotalPages = Math.Max( 1, page.TotalPages ),
			Page = page.PageIndex
		};
	}

	private void RefreshF4LeaderboardNames()
	{
		if ( _f4LeaderboardPages is null )
			return;

		foreach ( var page in _f4LeaderboardPages.Values )
		{
			for ( var i = 0; i < page.Rows.Count; i++ )
			{
				var row = page.Rows[i];
				page.Rows[i] = row with { Name = ResolveLeaderboardDisplayName( row.SteamId, row.Name ) };
			}

			if ( page.SelfRow.HasValue )
			{
				var self = page.SelfRow.Value;
				page.SelfRow = self with { Name = ResolveLeaderboardDisplayName( self.SteamId, self.Name ) };
			}
		}
	}

	private LbViewRow ConvertF4LeaderboardRow( string kind, LeaderboardsHttp.Row row )
	{
		SteamPersonaCache.EnsureFetched( row.SteamId );
		var name = ResolveLeaderboardDisplayName( row.SteamId, row.DisplayName ?? "" );
		var stat = kind switch
		{
			"playtime" => FormatPlaytime( row.Value ),
			"speed" or "speedtrap" => FormatMaxSpeed( (float)row.Value ),
			"skillchain" => $"{(long)row.Value:N0} PTS",
			"money" => FormatMoney( (long)row.Value ),
			"timetrial" or "drag" or "dragy" => FormatRaceTime( (float)row.Value ),
			"cakes" => $"{(int)row.Value}/{CakeCollectionTracker.TotalCakes}",
			_ => row.Value.ToString( "0.##" )
		};
		var detail = kind switch
		{
			"playtime" => long.TryParse( row.Detail, out var firstJoin ) ? FormatFirstJoin( firstJoin ) : "-",
			"speed" or "speedtrap" or "skillchain" or "timetrial" or "drag" or "dragy" => VehicleDisplayName( row.VehicleId ?? row.Detail ),
			_ => ""
		};
		return new LbViewRow( row.Place, name, row.SteamId, stat, detail, IsLocalSteamId( row.SteamId ) );
	}

	private F4LeaderboardPageState GetF4LeaderboardState( string kind, string key, int page )
	{
		EnsureF4LeaderboardCache();
		var cacheKey = F4LeaderboardCacheKey( kind, key, page );
		if ( _f4LeaderboardPages.TryGetValue( cacheKey, out var state ) )
			return state;

		QueueF4LeaderboardFetch( kind, key, page, _leaderboardsRefreshGeneration );
		return FindCachedF4LeaderboardState( kind, key ) is { } cached
			? new F4LeaderboardPageState
			{
				Page = page,
				TotalPages = cached.TotalPages,
				SelfRow = cached.SelfRow
			}
			: new F4LeaderboardPageState { Page = page };
	}

	private F4LeaderboardPageState FindCachedF4LeaderboardState( string kind, string key )
	{
		EnsureF4LeaderboardCache();
		var prefix = $"{kind}:{key}:";
		foreach ( var kv in _f4LeaderboardPages )
		{
			if ( kv.Key.StartsWith( prefix, StringComparison.Ordinal ) )
				return kv.Value;
		}

		return null;
	}

	private IReadOnlyList<LbViewRow> GetF4LeaderboardRows( string kind, string key, int page ) =>
		GetF4LeaderboardState( kind, key, page ).Rows;

	private int GetF4LeaderboardTotalPages( string kind, string key, int page ) =>
		GetF4LeaderboardState( kind, key, page ).TotalPages;

	private bool IsF4LeaderboardLoading( string kind, string key, int page )
	{
		EnsureF4LeaderboardCache();
		return _f4LeaderboardFetches.Contains( F4LeaderboardCacheKey( kind, key, page ) );
	}

	private static int[] F4LeaderboardSkeletonRows => new[] { 0, 1, 2, 3, 4 };

	private (bool HasPin, bool Above, LbViewRow Row) GetF4LeaderboardPin( string kind, string key, int page )
	{
		var state = GetF4LeaderboardState( kind, key, page );
		if ( !state.SelfRow.HasValue )
			return default;
		var self = state.SelfRow.Value;

		var firstPlace = page * LbPageSize + 1;
		var lastPlace = firstPlace + LbPageSize - 1;
		if ( self.Place >= firstPlace && self.Place <= lastPlace )
			return default;

		return (true, self.Place < firstPlace, self);
	}

	private IReadOnlyList<LbViewRow> ToViewRows( IEnumerable<LbRow> rows ) =>
		rows.Select( ( row, i ) => new LbViewRow( i + 1, row.Name, row.SteamId, row.Stat, row.Detail, IsLocalSteamId( row.SteamId ) ) )
			.ToList();

	private bool IsLocalSteamId( long steamId ) => Connection.Local?.SteamId.Value == steamId;

	private IReadOnlyList<LbViewRow> GetSpeedTrapLeaderboardView()
	{
		var rows = new List<(long SteamId, SpeedtrapRecordCloudDto Record)>();
		foreach ( var kv in GetStatsSnapshotRows() )
		{
			if ( kv.Value.SpeedtrapRecords?.TryGetValue( _speedTrapTab, out var record ) == true && record is { SpeedKmh: > 0f } )
				rows.Add( (kv.Key, record) );
		}

		return ToViewRows( rows
			.OrderByDescending( x => x.Record.SpeedKmh )
			.Select( x => new LbRow(
				ResolveLeaderboardDisplayName( x.SteamId, "" ),
				x.SteamId,
				FormatMaxSpeed( x.Record.SpeedKmh ),
				VehicleDisplayName( x.Record.VehicleId )
			) ) );
	}

	private IReadOnlyList<LbViewRow> GetTimeTrialLeaderboardView()
	{
		var rows = new List<(long SteamId, TimeTrialPbCloudDto Record)>();
		foreach ( var kv in GetStatsSnapshotRows() )
		{
			if ( kv.Value.TimeTrialRecords?.TryGetValue( _timeTrialTab, out var record ) == true && record is { TotalSeconds: > 0f } )
				rows.Add( (kv.Key, record) );
		}

		return ToViewRows( rows
			.OrderBy( x => x.Record.TotalSeconds )
			.Select( x => new LbRow(
				ResolveLeaderboardDisplayName( x.SteamId, "" ),
				x.SteamId,
				FormatRaceTime( x.Record.TotalSeconds ),
				VehicleDisplayName( x.Record.VehicleId )
			) ) );
	}

	private IReadOnlyList<LbViewRow> GetDragstripLeaderboardView()
	{
		var rows = new List<(long SteamId, DragRecordCloudDto Record)>();
		foreach ( var kv in GetStatsSnapshotRows() )
		{
			if ( kv.Value.DragRecords?.TryGetValue( _dragstripTab, out var record ) == true && record is { TotalSeconds: > 0f } )
				rows.Add( (kv.Key, record) );
		}

		return ToViewRows( rows
			.OrderBy( x => x.Record.TotalSeconds )
			.Select( x => new LbRow(
				ResolveLeaderboardDisplayName( x.SteamId, "" ),
				x.SteamId,
				FormatRaceTime( x.Record.TotalSeconds ),
				VehicleDisplayName( x.Record.VehicleId )
			) ) );
	}

	private IReadOnlyList<LbViewRow> GetDragyLeaderboardView()
	{
		var rows = new List<(long SteamId, float Seconds, string VehicleId)>();
		foreach ( var kv in GetStatsSnapshotRows() )
		{
			if ( kv.Value.VehicleDragy is null )
				continue;

			float best = 0f;
			var bestVehicleId = "";
			foreach ( var vehicle in kv.Value.VehicleDragy )
			{
				var seconds = GetDragyMetric( vehicle.Value, _dragyTab );
				if ( seconds is not > 0f )
					continue;

				if ( best <= 0f || seconds.Value < best )
				{
					best = seconds.Value;
					bestVehicleId = vehicle.Key;
				}
			}

			if ( best > 0f )
				rows.Add( (kv.Key, best, bestVehicleId) );
		}

		return ToViewRows( rows
			.OrderBy( x => x.Seconds )
			.Select( x => new LbRow(
				ResolveLeaderboardDisplayName( x.SteamId, "" ),
				x.SteamId,
				FormatRaceTime( x.Seconds ),
				VehicleDisplayName( x.VehicleId )
			) ) );
	}

	private IReadOnlyList<LbViewRow> GetCakesLeaderboardView()
	{
		return ToViewRows( GetStatsSnapshotRows()
			.Select( kv => new
			{
				SteamId = kv.Key,
				Count = kv.Value.CollectedCakes?
					.Where( id => id >= 1 && id <= CakeCollectionTracker.TotalCakes )
					.Distinct()
					.Count() ?? 0
			} )
			.Where( x => x.Count > 0 )
			.OrderByDescending( x => x.Count )
			.Select( x => new LbRow(
				ResolveLeaderboardDisplayName( x.SteamId, "" ),
				x.SteamId,
				$"{x.Count}/{CakeCollectionTracker.TotalCakes}",
				""
			) ) );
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
					return rows
						.Where( x => IsLeaderboardSteamId( x.SteamId ) )
						.Select( x => new LbRow(
							ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
							x.SteamId,
							FormatPlaytime( x.TotalTime ),
							FormatFirstJoin( x.FirstJoin )
						) ).ToList();
				}
			}
			catch
			{
				// fall back to online-only
			}
		}

		return PlayerData.All
			.Where( pd => IsLeaderboardSteamId( pd.SteamId ) )
			.Select( pd => new
			{
				PlayerData = pd,
				TotalTime = pd.Components.Get<UTimeTracker>()?.TotalTime ?? 0d
			} )
			.OrderByDescending( x => x.TotalTime )
			.Select( x => new LbRow(
				string.IsNullOrWhiteSpace( x.PlayerData.DisplayName ) ? "Unknown Player" : x.PlayerData.DisplayName,
				x.PlayerData.SteamId,
				FormatPlaytime( x.TotalTime ),
				FormatFirstJoin( 0 )
			) )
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
					return rows
						.Where( x => IsLeaderboardSteamId( x.SteamId ) )
						.Select( x => new LbRow(
							ResolveLeaderboardDisplayName( x.SteamId, x.DisplayName ?? "" ),
							x.SteamId,
							FormatMaxSpeed( x.MaxSpeedKmh ),
							VehicleDisplayName( x.MaxSpeedVehicleId )
						) ).ToList();
				}
			}
			catch
			{
				// fall back to online-only
			}
		}

		return PlayerData.All
			.Where( pd => IsLeaderboardSteamId( pd.SteamId ) )
			.Select( pd => new
			{
				PlayerData = pd,
				MaxKmh = Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f )
			} )
			.OrderByDescending( x => x.MaxKmh )
			.Select( x => new LbRow(
				string.IsNullOrWhiteSpace( x.PlayerData.DisplayName ) ? "Unknown Player" : x.PlayerData.DisplayName,
				x.PlayerData.SteamId,
				FormatMaxSpeed( x.MaxKmh ),
				VehicleDisplayName( x.PlayerData.MaxSpeedVehicleIdRecord )
			) )
			.ToList();
	}

	/// <summary>
	/// Full merged leaderboard + optional extra row for local player when not in the main list.
	/// Places are always 1-based positions in the filtered list — no server-side place override,
	/// so 9xx-filtered players do not shift anyone's visible rank.
	/// </summary>
	private IReadOnlyList<LbViewRow> GetPlaytimeLeaderboardView()
	{
		var rows = GetPlaytimeLeaderboard();
		var localSteam = Connection.Local?.SteamId.Value ?? 0L;
		var list = new List<LbViewRow>();
		for ( var i = 0; i < rows.Count; i++ )
		{
			var r = rows[i];
			var isSelf = localSteam > 0 && r.SteamId == localSteam;
			list.Add( new LbViewRow( i + 1, r.Name, r.SteamId, r.Stat, r.Detail, isSelf ) );
		}

		if ( localSteam <= 0 || rows.Any( x => x.SteamId == localSteam ) )
			return list;

		var pd = PlayerData.For( Connection.Local );
		if ( pd is null || !pd.IsValid() )
			return list;

		var selfPlace = GetFallbackPlaytimeRank( localSteam );
		if ( selfPlace <= 0 )
			return list;

		var stat = FormatPlaytime( pd.Components.Get<UTimeTracker>()?.TotalTime ?? 0d );
		var detail = FormatFirstJoin( GetSnapshotFirstJoin( localSteam ) );
		var name = string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Player" : pd.DisplayName;
		list.Add( new LbViewRow( selfPlace, name, localSteam, stat, detail, true ) );
		return list;
	}

	private IReadOnlyList<LbViewRow> GetSpeedLeaderboardView()
	{
		var rows = GetSpeedLeaderboard();
		var localSteam = Connection.Local?.SteamId.Value ?? 0L;
		var list = new List<LbViewRow>();
		for ( var i = 0; i < rows.Count; i++ )
		{
			var r = rows[i];
			var isSelf = localSteam > 0 && r.SteamId == localSteam;
			list.Add( new LbViewRow( i + 1, r.Name, r.SteamId, r.Stat, r.Detail, isSelf ) );
		}

		if ( localSteam <= 0 || rows.Any( x => x.SteamId == localSteam ) )
			return list;

		var pd = PlayerData.For( Connection.Local );
		if ( pd is null || !pd.IsValid() )
			return list;

		var selfPlace = GetFallbackSpeedRank( localSteam );
		if ( selfPlace <= 0 )
			return list;

		var kmh = Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f );
		var stat = FormatMaxSpeed( kmh );
		var detail = VehicleDisplayName( pd.MaxSpeedVehicleIdRecord );
		var name = string.IsNullOrWhiteSpace( pd.DisplayName ) ? "Player" : pd.DisplayName;
		list.Add( new LbViewRow( selfPlace, name, localSteam, stat, detail, true ) );
		return list;
	}

	private static int GetFallbackPlaytimeRank( long steamId )
	{
		var ordered = PlayerData.All
			.Where( p => p.IsValid() && SteamIdRules.IsUsableSteam64Id( p.SteamId ) && IsLeaderboardSteamId( p.SteamId ) )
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
			.Where( p => p.IsValid() && SteamIdRules.IsUsableSteam64Id( p.SteamId ) && IsLeaderboardSteamId( p.SteamId ) )
			.Select( p => new { p, k = Math.Max( p.MaxSpeedKmhRecord, p.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f ) } )
			.OrderByDescending( x => x.k )
			.Select( x => x.p )
			.ToList();
		var idx = ordered.FindIndex( p => p.SteamId == steamId );
		return idx >= 0 ? idx + 1 : 0;
	}

	private long GetSnapshotFirstJoin( long steamId )
	{
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row ) && row is not null )
			return row.FirstJoin;
		return 0;
	}

	private static bool IsLeaderboardSteamId( long id ) =>
		id > 0 && !id.ToString().StartsWith( "9" );

	/// <summary>
	/// Finds the self row in <paramref name="all"/> and checks whether it is visible on <paramref name="page"/>.
	/// Returns (HasPin=false) when self is on the current page or not present at all.
	/// AboveOrBelow true → above, false → below.
	/// </summary>
	private static (bool HasPin, bool Above, LbViewRow Row) PinnedSelf( IReadOnlyList<LbViewRow> all, int page, int pageSize )
	{
		for ( var i = 0; i < all.Count; i++ )
		{
			if ( !all[i].IsSelf ) continue;
			var start = page * pageSize;
			if ( i >= start && i < start + pageSize ) return default;
			return (true, i < start, all[i]);
		}
		return default;
	}

	private string FormatFirstJoin( long unixSeconds )
	{
		if ( unixSeconds <= 0 )
			return "-";

		try
		{
			var date = DateTimeOffset.FromUnixTimeSeconds( unixSeconds ).UtcDateTime;
			var currentYear = DateTime.UtcNow.Year;
			string[] monthsRu = { "янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };
			string[] monthsEn = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
			var months = Language == F4Language.Ru ? monthsRu : monthsEn;
			var mon = months[date.Month - 1];
			return date.Year == currentYear
				? $"{date.Day} {mon}"
				: $"{date.Day} {mon} {date.Year}";
		}
		catch
		{
			return "-";
		}
	}

	private static string FormatMaxSpeed( float kmh )
	{
		if ( kmh < 0.5f )
			return "0 km/h";
		return kmh >= 100f ? $"{kmh:0} km/h" : $"{kmh:0} km/h";
	}

	private static string FormatMoney( long money ) => $"{money}$";

	private static string FormatRaceTime( float seconds )
	{
		if ( seconds <= 0f || float.IsNaN( seconds ) )
			return "-";

		var minutes = (int)(seconds / 60f);
		var rest = seconds - minutes * 60f;
		return minutes > 0 ? $"{minutes:00}:{rest:00.000}" : $"{rest:0.000}s";
	}

	private static float? GetDragyMetric( VehicleDragyCloudDto dto, string key )
	{
		if ( dto is null )
			return null;

		return key switch
		{
			"0_60" => dto.Zero60,
			"0_100" => dto.Zero100,
			"0_200" => dto.Zero200,
			"0_300" => dto.Zero300,
			"0_400" => dto.Zero400,
			"0_500" => dto.Zero500,
			_ => null
		};
	}

	private static string VehicleDisplayName( string vehicleId ) => (vehicleId ?? "").Trim().ToLowerInvariant() switch
	{
		"lada2107" => "Lada 2107",
		"kamaz_bort" => "KAMAZ",
		"veloxneo" => "Velox Neo",
		_ => "-"
	};

	private (string Name, string Rank, long SteamId) GetLocalUser()
	{
		try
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
		catch ( Exception e )
		{
			Log.Warning( e, "F4MenuRazor: GetLocalUser" );
			return ("Player", "player", 0);
		}
	}

	private F4Strings T => F4Strings.For( Language );

	private IReadOnlyList<LbViewRow> GetPlaytimePaged()
	{
		var rows = GetPlaytimeLeaderboardView();
		return rows.Skip( _playtimePage * LbPageSize ).Take( LbPageSize ).ToList();
	}

	private IReadOnlyList<LbViewRow> GetSpeedPaged()
	{
		var rows = GetSpeedLeaderboardView();
		return rows.Skip( _speedPage * LbPageSize ).Take( LbPageSize ).ToList();
	}

	private int GetPlaytimeTotalPages() =>
		GetF4LeaderboardTotalPages( "playtime", "", _playtimePage );

	private int GetSpeedTotalPages() =>
		GetF4LeaderboardTotalPages( "speed", "", _speedPage );

	private void GoToPlaytimePage( int page )
	{
		_playtimePage = Math.Clamp( page, 0, GetPlaytimeTotalPages() - 1 );
		QueueF4LeaderboardFetch( "playtime", "", _playtimePage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void GoToSpeedPage( int page )
	{
		_speedPage = Math.Clamp( page, 0, GetSpeedTotalPages() - 1 );
		QueueF4LeaderboardFetch( "speed", "", _speedPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void GoToMoneyPage( int page ) => GoToPage( ref _moneyPage, page, "money", "" );
	private void GoToSkillChainPage( int page ) => GoToPage( ref _skillChainPage, page, "skillchain", "" );
	private void GoToSpeedTrapPage( int page ) => GoToPage( ref _speedTrapPage, page, "speedtrap", _speedTrapTab );
	private void GoToTimeTrialPage( int page ) => GoToPage( ref _timeTrialPage, page, "timetrial", _timeTrialTab );
	private void GoToDragstripPage( int page ) => GoToPage( ref _dragstripPage, page, "drag", _dragstripTab );
	private void GoToDragyPage( int page ) => GoToPage( ref _dragyPage, page, "dragy", _dragyTab );
	private void GoToCakesPage( int page ) => GoToPage( ref _cakesPage, page, "cakes", "" );

	private void GoToPage( ref int currentPage, int page, string kind, string key )
	{
		var pages = GetF4LeaderboardTotalPages( kind, key, currentPage );
		currentPage = Math.Clamp( page, 0, pages - 1 );
		QueueF4LeaderboardFetch( kind, key, currentPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void SetSpeedTrapTab( string id )
	{
		_speedTrapTab = id;
		_speedTrapPage = 0;
		QueueF4LeaderboardFetch( "speedtrap", _speedTrapTab, _speedTrapPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void SetTimeTrialTab( string id )
	{
		_timeTrialTab = id;
		_timeTrialPage = 0;
		QueueF4LeaderboardFetch( "timetrial", _timeTrialTab, _timeTrialPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void SetDragstripTab( string id )
	{
		_dragstripTab = id;
		_dragstripPage = 0;
		QueueF4LeaderboardFetch( "drag", _dragstripTab, _dragstripPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private void SetDragyTab( string id )
	{
		_dragyTab = id;
		_dragyPage = 0;
		QueueF4LeaderboardFetch( "dragy", _dragyTab, _dragyPage, _leaderboardsRefreshGeneration );
		StateHasChanged();
	}

	private static string PlaceClass( int place ) => place switch
	{
		1 => "f4-lb-row--top1",
		2 => "f4-lb-row--top2",
		3 => "f4-lb-row--top3",
		_ => ""
	};

	public void SetTab( string tab )
	{
		ActiveTab = tab;
		if ( tab == "leaderboards" )
		{
			_playtimePage = 0;
			_skillChainPage = 0;
			_speedPage = 0;
			_moneyPage = 0;
			_speedTrapPage = 0;
			_timeTrialPage = 0;
			_dragstripPage = 0;
			_dragyPage = 0;
			_cakesPage = 0;
		}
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

	private bool ControlHintsEnabled => GamePreferences.ControlHints;

	private void ToggleControlHints()
	{
		GamePreferences.ControlHints = !GamePreferences.ControlHints;
		StateHasChanged();
	}

	private bool ComboChainSoundsEnabled => GamePreferences.ComboChainSounds;

	private void ToggleComboChainSounds()
	{
		GamePreferences.ComboChainSounds = !GamePreferences.ComboChainSounds;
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

		EnsureDiscordCloseChrome( screenPanel );

		_discordWeb.Url = DiscordInviteUrl;
		_discordWeb.Style.Display = DisplayMode.Flex;
		_discordWebOpen = true;
		Mouse.Visibility = MouseVisibility.Visible;
		Close();
	}

	private void EnsureDiscordCloseChrome( ScreenPanel screenPanel )
	{
		if ( _discordWebCloseHost != null && _discordWebCloseHost.IsValid )
			return;

		_discordWebCloseHost = new Panel();
		_discordWebCloseHost.Parent = screenPanel.GetPanel();
		_discordWebCloseHost.Style.Position = PositionMode.Absolute;
		_discordWebCloseHost.Style.Top = Length.Pixels( 12 );
		_discordWebCloseHost.Style.Right = Length.Pixels( 12 );
		_discordWebCloseHost.Style.ZIndex = 1101;
		_discordWebCloseHost.Style.PointerEvents = PointerEvents.All;

		var closeBtn = new DiscordWebCloseButton( CloseDiscordWebPanel );
		closeBtn.Parent = _discordWebCloseHost;
	}

	private void CloseDiscordWebPanel()
	{
		if ( _discordWebCloseHost != null && _discordWebCloseHost.IsValid )
		{
			_discordWebCloseHost.Delete();
			_discordWebCloseHost = null;
		}

		if ( _discordWeb != null && _discordWeb.IsValid )
			_discordWeb.Delete();
		_discordWeb = null;

		_discordWebOpen = false;
		InputFocus.Clear();
		Mouse.Visibility = MouseVisibility.Auto;
	}

	protected override void OnDestroy()
	{
		_discordWebCloseHost?.Delete();
		_discordWebCloseHost = null;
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
		EnsureF4LeaderboardCache();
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
			if ( SteamPersonaCache.Revision != _f4LeaderboardNameRevision )
			{
				_f4LeaderboardNameRevision = SteamPersonaCache.Revision;
				RefreshF4LeaderboardNames();
				_f4LeaderboardRevision++;
			}
			QueueF4LeaderboardFetches();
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
		var extraLbHash = 0;

		// Only hash leaderboard rows when that tab is active. Otherwise we still call PlayerData / JSON work every frame
		// and can throw if Game.ActiveScene is briefly null on clients — which breaks the entire Razor tree for all tabs.
		if ( IsOpen && ActiveTab == "leaderboards" )
		{
			try
			{
				ptHash = HashCode.Combine( _playtimePage, _skillChainPage, _speedPage, _f4LeaderboardRevision );
				spHash = HashCode.Combine( _speedTrapTab, _speedTrapPage, _timeTrialTab, _timeTrialPage );
				extraLbHash = HashCode.Combine(
					HashCode.Combine( _dragstripTab, _dragstripPage, _dragyTab, _dragyPage ),
					HashCode.Combine( _moneyPage, _cakesPage, SteamPersonaCache.Revision, LeaderboardsHttp.Revision ) );
			}
			catch ( Exception e )
			{
				Log.Warning( e, "F4MenuRazor: leaderboard hash" );
			}
		}

		var lb = GetLeaderboardState();
		var statsHash = ActiveTab == "stats"
			? HashCode.Combine( _statsTrapTab, _statsTimeTrialTab, _statsDragTab, _statsDragyTab, PlayerStatsHttp.Revision, (int)RealTime.Now )
			: 0;
		var core = HashCode.Combine(
			HashCode.Combine( IsOpen, ActiveTab, Language, user.Name, user.Rank, user.SteamId, ptHash, spHash ),
			extraLbHash,
			_steamNameRevision,
			IsTaxiModeActive,
			statsHash );
		return HashCode.Combine( HashCode.Combine( core, lb?.Revision ?? 0 ), HashCode.Combine( musicPlaylist, _musicPlaylistInput ?? "", _discordRevision, GamePreferences.PostProcessing, GamePreferences.FovSpeedExtra, GamePreferences.ControlHints, GamePreferences.ComboChainSounds ) );
	}

	public readonly record struct LbRow( string Name, long SteamId, string Stat, string Detail );

	public readonly record struct LbViewRow( int Place, string Name, long SteamId, string Stat, string Detail, bool IsSelf );

	public readonly record struct LbTab( string Id, string Label );

	public enum F4Language
	{
		Ru,
		En,
		Fr
	}

	public readonly struct F4Strings
	{
		public string NavJobs { get; init; }
		public string NavStats { get; init; }
		public string NavLeaderboards { get; init; }
		public string NavSettings { get; init; }
		public string NavDonate { get; init; }
		public string NavSocials { get; init; }
		public string JobsTitle { get; init; }
		public string StatsTitle { get; init; }
		public string StatsRecordsTitle { get; init; }
		public string StatsTaxiTitle { get; init; }
		public string StatsTaxiSoonHint { get; init; }
		public string StatsAccelerations { get; init; }
		public string StatPlaytime { get; init; }
		public string StatTopSkillChain { get; init; }
		public string StatMoney { get; init; }
		public string StatFavoriteCar { get; init; }
		public string StatCakes { get; init; }
		public string StatTaxiTrips { get; init; }
		public string StatTaxiEarned { get; init; }
		public string StatTaxiRating { get; init; }
		public string StatsTruckerTitle { get; init; }
		public string StatTruckerCargo { get; init; }
		public string StatTruckerSuccessRate { get; init; }
		public string StatTruckerEarned { get; init; }
		public string LeaderboardsTitle { get; init; }
		public string RefreshLeaderboards { get; init; }
		public string RefreshLeaderboardsHint { get; init; }
		public string TopPlaytime { get; init; }
		public string TopSkillChain { get; init; }
		public string TopMaxSpeed { get; init; }
		public string TopMoney { get; init; }
		public string TopSpeedtraps { get; init; }
		public string TopTimeTrials { get; init; }
		public string TopDragstrip { get; init; }
		public string TopDragy { get; init; }
		public string TopCakes { get; init; }
		public string ColPlace { get; init; }
		public string ColPlayer { get; init; }
		public string ColTime { get; init; }
		public string ColScore { get; init; }
		public string ColMaxSpeed { get; init; }
		public string ColMoney { get; init; }
		public string ColResult { get; init; }
		public string ColCakes { get; init; }
		public string ColFirstJoin { get; init; }
		public string ColVehicle { get; init; }
		public string NoRecordsYet { get; init; }
		public string PremiumPerMonth { get; init; }
		public string SettingsTitle { get; init; }
		public string LanguageTitle { get; init; }
		public string LanguageDescription { get; init; }
		public string PostProcessingTitle { get; init; }
		public string PostProcessingHint { get; init; }
		public string ControlHintsTitle { get; init; }
		public string ControlHintsHint { get; init; }
		public string ComboChainSoundsTitle { get; init; }
		public string ComboChainSoundsHint { get; init; }
		public string MusicPlaylistTitle { get; init; }
		public string MusicPlaylistDescription { get; init; }
		public string MusicPlaylistPlaceholder { get; init; }
		public string MusicPlaylistSave { get; init; }
		public string MusicPlaylistReset { get; init; }
		public string MaxFovTitle { get; init; }
		public string MaxFovHint { get; init; }
		public string PremiumTitle { get; init; }
		public string PremiumPlan { get; init; }
		public string PremiumDescription { get; init; }
		public string PremiumUnavailable { get; init; }
		public string FeatureUnavailableBadge { get; init; }
		public string FeatureUnavailableTitle { get; init; }
		public string FeatureUnavailableDescription { get; init; }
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
			NavStats = "Статистика",
			NavLeaderboards = "Лидеры",
			NavSettings = "Настройки",
			NavDonate = "Премиум",
			NavSocials = "Discord Server",
			JobsTitle = "Доступные работы",
			StatsTitle = "Моя статистика",
			StatsRecordsTitle = "Личные рекорды",
			StatsTaxiTitle = "Таксопарк",
			StatsTaxiSoonHint = "Скоро здесь появится твоя реальная такси-статистика.",
			StatsAccelerations = "Acceleration records",
			StatPlaytime = "Время в игре",
			StatTopSkillChain = "Top skill chain",
			StatMoney = "Баланс",
			StatFavoriteCar = "Любимая машина",
			StatCakes = "Тортики",
			StatTaxiTrips = "Поездок завершено",
			StatTaxiEarned = "Заработано",
			StatTaxiRating = "Средняя оценка",
			StatsTruckerTitle = "Дальнобойщик",
			StatTruckerCargo = "Props delivered",
			StatTruckerSuccessRate = "Успешность",
			StatTruckerEarned = "Заработано",
			LeaderboardsTitle = "Лидерборды",
			RefreshLeaderboards = "Обновить",
			RefreshLeaderboardsHint = "Подгрузить свежие данные лидербордов с сервера",
			TopPlaytime = "Топ по времени",
			TopSkillChain = "Skill Chain",
			TopMaxSpeed = "Максимальная скорость",
			TopMoney = "Деньги",
			TopSpeedtraps = "Спидтрапы",
			TopTimeTrials = "Таймтриалы",
			TopDragstrip = "Драгстрип",
			TopDragy = "Accelerations",
			TopCakes = "Тортики",
			ColPlace = "#",
			ColPlayer = "Игрок",
			ColTime = "Время",
			ColScore = "Очки",
			ColMaxSpeed = "Скорость",
			ColMoney = "Баланс",
			ColResult = "Результат",
			ColCakes = "Тортики",
			ColFirstJoin = "Первый вход",
			ColVehicle = "Автомобиль",
			NoRecordsYet = "Пока нет рекордов",
			PremiumPerMonth = "/ мес",
			SettingsTitle = "Настройки",
			LanguageTitle = "Язык интерфейса",
			LanguageDescription = "Выбери язык для всех надписей в F4 menu.",
			PostProcessingTitle = "Постобработка",
			PostProcessingHint = "Отключите, если у вас есть артефакты изображения.",
			ControlHintsTitle = "Подсказки управления",
			ControlHintsHint = "Показывать нижние полоски, хинт миникарты и хинты музыкального плеера.",
			ComboChainSoundsTitle = "Звуки combo chain",
			ComboChainSoundsHint = "Проигрывать звуки при наборе combo chain.",
			MusicPlaylistTitle = "Плейлист SoundCloud",
			MusicPlaylistDescription = "Вставь ссылку на плейлист или embed SoundCloud. Пустое поле вернет стандартный плейлист сервера.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Сохранить",
			MusicPlaylistReset = "Сбросить",
			MaxFovTitle = "Расширение FOV в машине",
			MaxFovHint = "На сколько градусов FOV расширяется при разгоне. 0 — без эффекта, 60 — по умолчанию.",
			PremiumTitle = "Премиум статус",
			PremiumPlan = "ПРЕМИУМ АККАУНТ",
			PremiumDescription = "Эксклюзивные VIP работы, двойные ежедневные награды и специальный значок в чате!",
			PremiumUnavailable = "Сейчас недоступно",
			FeatureUnavailableBadge = "Скоро",
			FeatureUnavailableTitle = "Пока недоступно",
			FeatureUnavailableDescription = "Раздел еще в разработке. Мы откроем его, когда он будет готов.",
			SocialsTitle = "Discord",
			DiscordTitle = "Наш Discord сервер",
			DiscordDescription = "All racing stuff here.",
			DiscordButton = "Enter x&s&box community",
			SelectJob = "Выбрать",
			MenuLabel = "GAME MENU",
			RankPlayer = "Игрок",
			RankAdmin = "Админ",
			RankSuperadmin = "Суперадмин"
		};

		private static readonly F4Strings En = new()
		{
			NavJobs = "Jobs",
			NavStats = "Player Stats",
			NavLeaderboards = "Leaderboards",
			NavSettings = "Settings",
			NavDonate = "Premium",
			NavSocials = "Discord Server",
			JobsTitle = "Available Jobs",
			StatsTitle = "My Stats",
			StatsRecordsTitle = "Personal Records",
			StatsTaxiTitle = "Taxi Stats",
			StatsTaxiSoonHint = "Real taxi stats will appear here soon.",
			StatsAccelerations = "Acceleration records",
			StatPlaytime = "Playtime",
			StatTopSkillChain = "Top skill chain",
			StatMoney = "Balance",
			StatFavoriteCar = "Favorite Car",
			StatCakes = "Cakes",
			StatTaxiTrips = "Rides completed",
			StatTaxiEarned = "Total earned",
			StatTaxiRating = "Average rating",
			StatsTruckerTitle = "Trucker Stats",
			StatTruckerCargo = "Props delivered",
			StatTruckerSuccessRate = "Success rate",
			StatTruckerEarned = "Total earned",
			LeaderboardsTitle = "Leaderboards",
			RefreshLeaderboards = "Refresh",
			RefreshLeaderboardsHint = "Reload leaderboard data from the server",
			TopPlaytime = "Top Playtime",
			TopSkillChain = "Skill Chain",
			TopMaxSpeed = "Max Speed",
			TopMoney = "Money",
			TopSpeedtraps = "Speedtraps",
			TopTimeTrials = "Time Trials",
			TopDragstrip = "Dragstrip",
			TopDragy = "Accelerations",
			TopCakes = "Cakes",
			ColPlace = "#",
			ColPlayer = "Player",
			ColTime = "Time",
			ColScore = "Score",
			ColMaxSpeed = "Speed",
			ColMoney = "Balance",
			ColResult = "Result",
			ColCakes = "Cakes",
			ColFirstJoin = "First join",
			ColVehicle = "Car",
			NoRecordsYet = "No records yet",
			PremiumPerMonth = "/ mo",
			SettingsTitle = "Settings",
			LanguageTitle = "Interface Language",
			LanguageDescription = "Choose the language for all F4 menu labels.",
			PostProcessingTitle = "Post-processing",
			PostProcessingHint = "Turn off if you have image artifacts.",
			ControlHintsTitle = "Control hints",
			ControlHintsHint = "Show the bottom hint strips, minimap hint, and vehicle music hints.",
			ComboChainSoundsTitle = "Combo chain sounds",
			ComboChainSoundsHint = "Play sounds when building a combo chain.",
			MusicPlaylistTitle = "SoundCloud Playlist",
			MusicPlaylistDescription = "Paste a SoundCloud playlist link or embed. Leave it empty to use the server default playlist.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Save",
			MusicPlaylistReset = "Reset",
			MaxFovTitle = "Car FOV Speed Effect",
			MaxFovHint = "How many degrees the FOV expands during acceleration. 0 = no effect, 60 = default.",
			PremiumTitle = "Premium Status",
			PremiumPlan = "PREMIUM MEMBER",
			PremiumDescription = "Exclusive VIP jobs, double daily rewards, and a special chat badge!",
			PremiumUnavailable = "Currently Unavailable",
			FeatureUnavailableBadge = "Coming soon",
			FeatureUnavailableTitle = "Not available yet",
			FeatureUnavailableDescription = "Still in development. This page will open when it is ready.",
			SocialsTitle = "Discord",
			DiscordTitle = "Join our Discord Server",
			DiscordDescription = "All racing stuff here.",
			DiscordButton = "Enter x&s&box community",
			SelectJob = "Select",
			MenuLabel = "GAME MENU",
			RankPlayer = "Player",
			RankAdmin = "Admin",
			RankSuperadmin = "Superadmin"
		};

		private static readonly F4Strings Fr = new()
		{
			NavJobs = "Metiers",
			NavStats = "Statistiques",
			NavLeaderboards = "Classements",
			NavSettings = "Parametres",
			NavDonate = "Premium",
			NavSocials = "Discord Server",
			JobsTitle = "Metiers disponibles",
			StatsTitle = "Mes statistiques",
			StatsRecordsTitle = "Records personnels",
			StatsTaxiTitle = "Stats taxi",
			StatsTaxiSoonHint = "Tes vraies stats de taxi arriveront bientot ici.",
			StatsAccelerations = "Acceleration records",
			StatPlaytime = "Temps de jeu",
			StatTopSkillChain = "Top skill chain",
			StatMoney = "Solde",
			StatFavoriteCar = "Voiture preferee",
			StatCakes = "Gateaux",
			StatTaxiTrips = "Courses terminees",
			StatTaxiEarned = "Total gagne",
			StatTaxiRating = "Note moyenne",
			StatsTruckerTitle = "Stats routier",
			StatTruckerCargo = "Props delivered",
			StatTruckerSuccessRate = "Taux de reussite",
			StatTruckerEarned = "Total gagne",
			LeaderboardsTitle = "Classements",
			RefreshLeaderboards = "Actualiser",
			RefreshLeaderboardsHint = "Recharger les classements depuis le serveur",
			TopPlaytime = "Top temps de jeu",
			TopSkillChain = "Skill Chain",
			TopMaxSpeed = "Vitesse max",
			TopMoney = "Argent",
			TopSpeedtraps = "Speedtraps",
			TopTimeTrials = "Time trials",
			TopDragstrip = "Dragstrip",
			TopDragy = "Accelerations",
			TopCakes = "Gâteaux",
			ColPlace = "#",
			ColPlayer = "Joueur",
			ColTime = "Temps",
			ColScore = "Score",
			ColMaxSpeed = "Vitesse",
			ColMoney = "Solde",
			ColResult = "Resultat",
			ColCakes = "Gateaux",
			ColFirstJoin = "Premiere entree",
			ColVehicle = "Voiture",
			NoRecordsYet = "Aucun record pour l'instant",
			PremiumPerMonth = "/ mois",
			SettingsTitle = "Parametres",
			LanguageTitle = "Langue de l interface",
			LanguageDescription = "Choisis la langue de toutes les inscriptions du menu F4.",
			PostProcessingTitle = "Post-traitement",
			PostProcessingHint = "Desactivez si vous avez des artefacts d'image.",
			ControlHintsTitle = "Aides des controles",
			ControlHintsHint = "Affiche les barres d'aide, l'aide de la minimap et les aides du lecteur musique.",
			ComboChainSoundsTitle = "Sons combo chain",
			ComboChainSoundsHint = "Joue les sons pendant la construction du combo chain.",
			MusicPlaylistTitle = "Playlist SoundCloud",
			MusicPlaylistDescription = "Colle un lien de playlist SoundCloud ou un embed. Laisse vide pour utiliser la playlist par defaut du serveur.",
			MusicPlaylistPlaceholder = "https://soundcloud.com/.../sets/...",
			MusicPlaylistSave = "Enregistrer",
			MusicPlaylistReset = "Reinitialiser",
			MaxFovTitle = "Effet FOV en voiture",
			MaxFovHint = "De combien le FOV s'elargit a l'acceleration. 0 = aucun effet, 60 = defaut.",
			PremiumTitle = "Statut Premium",
			PremiumPlan = "MEMBRE PREMIUM",
			PremiumDescription = "Metiers VIP exclusifs, recompenses quotidiennes doublees et badge special dans le chat !",
			PremiumUnavailable = "Indisponible pour le moment",
			FeatureUnavailableBadge = "Bientot",
			FeatureUnavailableTitle = "Pas encore disponible",
			FeatureUnavailableDescription = "Cette page est encore en developpement. Elle ouvrira quand elle sera prete.",
			SocialsTitle = "Discord",
			DiscordTitle = "Rejoindre notre serveur Discord",
			DiscordDescription = "All racing stuff here.",
			DiscordButton = "Enter x&s&box community",
			SelectJob = "Choisir",
			MenuLabel = "GAME MENU",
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
		(F4Language.En, "truck") => "Truck Driver",
		(F4Language.Fr, "racer") => "Pilote",
		(F4Language.Fr, "police") => "Policier",
		(F4Language.Fr, "taxi") => "Chauffeur de taxi",
		(F4Language.Fr, "truck") => "Chauffeur routier",
		(_, "racer") => "Гонщик",
		(_, "police") => "Полицейский",
		(_, "taxi") => "Таксист",
		(_, "truck") => "Дальнобойщик",
		_ => "—"
	};

	public static string JobDesc( F4Language lang, string jobId ) => (lang, jobId) switch
	{
		(F4Language.En, "racer") => "Street and track racing, fastest lines, pure adrenaline.",
		(F4Language.En, "police") => "Patrol the city, respond to calls, keep traffic in check.",
		(F4Language.En, "taxi") => "Pick up passengers and get them across town on time.",
		(F4Language.En, "truck") => "Drive your personal KamAZ and haul heavy cargo around the city.",
		(F4Language.Fr, "racer") => "Courses de rue et circuit, vitesse et precision.",
		(F4Language.Fr, "police") => "Patrouille, interventions, securite sur la route.",
		(F4Language.Fr, "taxi") => "Transportez les passagers dans toute la ville.",
		(F4Language.Fr, "truck") => "Conduisez votre KamAZ personnel pour les livraisons lourdes.",
		(_, "racer") => "Уличные заезды и трасса: скорость, траектория, адреналин.",
		(_, "police") => "Патруль, выезды по вызовам, порядок на дорогах.",
		(_, "taxi") => "Вози пассажиров по городу и успевай к заказам.",
		(_, "truck") => "Езди на личном КамАЗе и вози тяжёлые грузы по городу.",
		_ => ""
	};

	private static bool IsTaxiModeActive
	{
		get
		{
			var pd = PlayerData.For( Connection.Local );
			return pd is { IsValid: true } && pd.JobTitle == GameManager.TaxiDriverJobTitle;
		}
	}

	private static bool IsTruckModeActive
	{
		get
		{
			var pd = PlayerData.For( Connection.Local );
			return pd is { IsValid: true } && pd.JobTitle == GameManager.TruckDriverJobTitle;
		}
	}

	private void SelectTaxiJob()
	{
		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/ui/hint-success.sound" );
		ConsoleSystem.Run( IsTaxiModeActive ? "taxijob_select 0" : "taxijob_select 1" );
		Close();
	}

	private void SelectTruckJob()
	{
		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/ui/hint-success.sound" );
		ConsoleSystem.Run( IsTruckModeActive ? "truckjob_select 0" : "truckjob_select 1" );
		Close();
	}

	public string RankLabel( string rank ) => rank?.ToLowerInvariant() switch
	{
		"superadmin" => T.RankSuperadmin,
		"admin" => T.RankAdmin,
		_ => T.RankPlayer
	};

	public static string AvatarSrc( long steamId ) => steamId > 0 ? $"avatar:{(ulong)steamId}" : "";

	private sealed class DiscordWebCloseButton : Button
	{
		private readonly Action _onClose;

		public DiscordWebCloseButton( Action onClose )
		{
			_onClose = onClose;
			Text = "\u2715";
			AddClass( "f4-discord-web-close" );
			Style.Width = Length.Pixels( 48 );
			Style.Height = Length.Pixels( 48 );
			Style.FontSize = Length.Pixels( 26 );
			Style.FontColor = Color.White;
			Style.BackgroundColor = new Color( 0.12f, 0.12f, 0.14f, 0.92f );
			Style.JustifyContent = Justify.Center;
			Style.AlignItems = Align.Center;
		}

		protected override void OnClick( MousePanelEvent e )
		{
			_onClose?.Invoke();
			e.StopPropagation();
		}
	}
}
