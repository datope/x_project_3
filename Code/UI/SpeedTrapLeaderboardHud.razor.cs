using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VeloxNeo.Driving;

namespace Sandbox.UI;

[Title( "Speed trap leaderboard" )]
[Category( "UI" )]
public sealed partial class SpeedTrapLeaderboardHud : PanelComponent
{
	// ─── Constants ────────────────────────────────────────────────────────────

	private const int PageSize = 15;

	[Property, Group( "Debug" )] public bool DebugDummyData { get; set; }
	[Property, Group( "Debug" )] public string DebugTrapLabel { get; set; } = "Speed Trap #1";

	private static readonly string[] DummyNames =
	{
		"ShadowDriver", "NightRacer", "TurboKing", "DriftMaster", "VelocityX",
		"BlazeFury", "IronWheel", "StreetKing", "GhostRider", "RedShift",
		"ApexHunter", "MaxThrottle", "AsphaltAce", "SlipStream", "QuickSilver",
		"DarkHorse", "StormPilot", "NeonDash", "UltraSpeed", "CarbonFiber",
		"RevLimiter", "BoostKing", "LapTimer", "FullSend", "ClutchKick",
		"BackfireB", "TurboTom", "DriftQueen", "OverSteer", "RacingMike",
		"PedalDown", "RPMaster", "SideSlide", "AirCooled", "FullThrottle",
	};

	// ─── Row type ─────────────────────────────────────────────────────────────

	private sealed class LbRow
	{
		public int    Place   { get; init; }
		public long   SteamId { get; init; }
		public string Name    { get; init; } = "";
		public float  Kmh     { get; init; }
		public bool   IsLocal { get; init; }
		public bool   IsTop1  { get; init; }
	}

	// ─── State ────────────────────────────────────────────────────────────────

	/// <summary> Read by UTime and other HUD elements to hide when leaderboard is open. </summary>
	public static bool IsLeaderboardOpen { get; private set; }

	private bool        _nearbyFound;
	private bool        _isOpen;
	private string      _hintTrapLabel   = "";
	private string      _activeTrapId    = "";
	private string      _activeTrapLabel = "";

	private List<LbRow> _allRows        = new();
	private LbRow       _selfRow;
	private int         _currentPage;
	private int         _totalPages;
	private int         _nameRevision   = -1;
	private int         _statsRevision  = -1;
	private bool        _fetchInFlight;
	private string      _loadedRequestKey = "";
	private LeaderboardsHttp.LeaderboardPage _loadedPage;

	// ─── Computed ─────────────────────────────────────────────────────────────

	private int TotalPages => _totalPages;

	private List<LbRow> PageRows =>
		_allRows;

	/// <summary> Pinned row is only shown when the local player is NOT visible on the current page. </summary>
	private bool ShowSelfRow => HasSelf && !PageRows.Any( r => r.IsLocal );

	// ─── Lifecycle ────────────────────────────────────────────────────────────

	protected override void OnStart()
	{
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		// Release mouse if destroyed while open
		if ( _isOpen )
			SetOpen( false );
	}

	private void SetOpen( bool open )
	{
		if ( _isOpen == open )
			return;

		_isOpen           = open;
		IsLeaderboardOpen = open;

		if ( open )
		{
			Panel.AcceptsFocus = true;
			// Only capture mouse if pagination is needed
			if ( TotalPages > 1 )
				Mouse.Visibility = MouseVisibility.Visible;
		}
		else
		{
			InputFocus.Clear();
			Mouse.Visibility   = MouseVisibility.Auto;
			Panel.AcceptsFocus = false;
		}
	}

	/// <summary> Call after RebuildRows to sync mouse capture with current page count. </summary>
	private void SyncMouseCapture()
	{
		if ( !_isOpen )
			return;

		if ( TotalPages > 1 )
		{
			Mouse.Visibility = MouseVisibility.Visible;
		}
		else
		{
			InputFocus.Clear();
			Mouse.Visibility = MouseVisibility.Auto;
		}
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = _isOpen;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		if ( hideHud )
		{
			SetClass( "hide", true );
			return;
		}

		// Find nearest SpeedTrapZone within proximity
		SpeedTrapZone nearestZone = null;
		foreach ( var scene in Sandbox.Scene.All )
		{
			if ( !scene.IsValid() )
				continue;
			foreach ( var zone in scene.GetAllComponents<SpeedTrapZone>() )
			{
				if ( zone is { IsValid: true } && zone.IsLocalPlayerNearby() )
				{
					nearestZone = zone;
					break;
				}
			}
			if ( nearestZone is not null )
				break;
		}

		_nearbyFound = nearestZone is not null;
		if ( _nearbyFound )
			_hintTrapLabel = nearestZone.TrapDisplayName;

		// Debug mode: show leaderboard without proximity / T press
		if ( DebugDummyData && !_isOpen )
		{
			_activeTrapLabel = DebugTrapLabel;
			_hintTrapLabel   = DebugTrapLabel;
			RebuildDummyRows();
			SetOpen( true );
		}

		// Auto-close when player walks away
		if ( _isOpen && !_nearbyFound )
			SetOpen( false );

		// Rebuild rows when async Steam names arrive or stats snapshot updates
		if ( _isOpen && SteamPersonaCache.Revision != _nameRevision )
			ApplyLoadedPage();

		if ( _isOpen && _loadedRequestKey != CurrentRequestKey )
			RequestRows();

		// Handle T press
		var canInteract = (_nearbyFound || _isOpen) && !TuneshopTuneSession.IsActive
		                  && VeloxNeoDriveTuneHud.TuneHud == 0;
		if ( canInteract && Input.Pressed( "TuneshopTune" ) )
		{
			if ( _isOpen )
			{
				SetOpen( false );
			}
			else if ( nearestZone is not null )
			{
				OpenLeaderboard( nearestZone.SpeedTrapId, nearestZone.TrapDisplayName );
				SetOpen( true );
			}
		}

		// Layout
		if ( _isOpen )
		{
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left     = 24f * Hud.Scale;
			Panel.Style.Top      = 24f * Hud.Scale;
			Panel.Style.Bottom   = null;
			Panel.Style.Right    = null;
			Panel.Style.Width    = null;
			Panel.Style.ZIndex   = 116;
		}
		else
		{
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left     = 0f;
			Panel.Style.Top      = null;
			Panel.Style.Bottom   = 96f * Hud.Scale;
			Panel.Style.Right    = null;
			Panel.Style.Width    = Length.Percent( 100 );
			Panel.Style.ZIndex   = 115;
		}

		var shown = _nearbyFound || _isOpen || DebugDummyData;
		SetClass( "hide", !shown );
		SetClass( "is-open", _isOpen );
		SetClass( "layout-active", _isOpen );
		SetClass( "layout-zone", _nearbyFound && !_isOpen );
	}

	// ─── Leaderboard open / rebuild ───────────────────────────────────────────

	private void OpenLeaderboard( string trapId, string trapLabel )
	{
		_activeTrapId    = trapId;
		_activeTrapLabel = trapLabel;
		_currentPage     = 0;
		RequestRows();
	}

	private string CurrentRequestKey => $"{_activeTrapId}:{_currentPage}";

	private void RequestRows()
	{
		if ( DebugDummyData )
		{
			RebuildDummyRows();
			return;
		}

		if ( string.IsNullOrWhiteSpace( _activeTrapId ) || _fetchInFlight )
			return;

		_fetchInFlight = true;
		var trapId = _activeTrapId;
		var page = _currentPage;
		_ = FetchRowsAsync( trapId, page );
	}

	private async Task FetchRowsAsync( string trapId, int pageIndex )
	{
		var page = await LeaderboardsHttp.GetPageAsync( "speedtrap", trapId, pageIndex, PageSize, GetLocalSteamId() );
		await GameTask.MainThread();

		if ( trapId != _activeTrapId || pageIndex != _currentPage )
		{
			_fetchInFlight = false;
			return;
		}

		if ( page is not null )
		{
			_loadedPage = page;
			_loadedRequestKey = CurrentRequestKey;
			ApplyLoadedPage();
			_fetchInFlight = false;
			return;
		}

		if ( !LeaderboardSnapshotDebug.DisableSnapshotFallback )
			RebuildRowsFromSnapshot();
		else
			ClearRows();

		_fetchInFlight = false;
	}

	private void ApplyLoadedPage()
	{
		if ( _loadedPage is null )
			return;

		_nameRevision = SteamPersonaCache.Revision;
		_statsRevision = PlayerStatsHttp.Revision;
		_totalPages = _loadedPage.TotalPages;
		var localSteamId = GetLocalSteamId();

		_allRows = _loadedPage.Rows.Select( row =>
		{
			SteamPersonaCache.EnsureFetched( row.SteamId );
			return new LbRow
			{
				Place = row.Place,
				SteamId = row.SteamId,
				Name = ResolveName( row.SteamId, row.DisplayName ),
				Kmh = (float)row.Value,
				IsLocal = row.SteamId == localSteamId,
				IsTop1 = row.Place == 1,
			};
		} ).ToList();

		_selfRow = _loadedPage.SelfRow is not null
			? new LbRow
			{
				Place = _loadedPage.SelfRow.Place,
				SteamId = _loadedPage.SelfRow.SteamId,
				Name = ResolveName( _loadedPage.SelfRow.SteamId, _loadedPage.SelfRow.DisplayName ),
				Kmh = (float)_loadedPage.SelfRow.Value,
				IsLocal = true,
				IsTop1 = _loadedPage.SelfRow.Place == 1,
			}
			: null;

		_currentPage = Math.Clamp( _currentPage, 0, Math.Max( 0, TotalPages - 1 ) );
		SyncMouseCapture();
	}

	private void ClearRows()
	{
		_loadedRequestKey = CurrentRequestKey;
		_loadedPage = null;
		_allRows.Clear();
		_selfRow = null;
		_totalPages = 0;
		SyncMouseCapture();
	}

	private void RebuildRowsFromSnapshot()
	{
		if ( DebugDummyData )
		{
			RebuildDummyRows();
			return;
		}
		_nameRevision = SteamPersonaCache.Revision;
		_statsRevision = PlayerStatsHttp.Revision;
		var localSteamId = GetLocalSteamId();

		var entries = new List<(long steamId, float kmh)>();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.SpeedtrapRecords?.TryGetValue( _activeTrapId, out var st ) == true
			     && st is { SpeedKmh: > 0f } )
			{
				entries.Add( (kv.Key, st.SpeedKmh) );
				SteamPersonaCache.EnsureFetched( kv.Key );
			}
		}

		entries.Sort( (a, b) => b.kmh.CompareTo( a.kmh ) );

		var nameOverrides = new Dictionary<long, string>();
		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || string.IsNullOrWhiteSpace( pd.DisplayName ) )
				continue;
			nameOverrides[pd.SteamId] = pd.DisplayName;
		}

		string ResolveName( long id ) =>
			nameOverrides.TryGetValue( id, out var n ) && !string.IsNullOrWhiteSpace( n )
				? n
				: SteamPersonaCache.Resolve( id );

		_allRows = entries.Select( (e, i) => new LbRow
		{
			Place   = i + 1,
			SteamId = e.steamId,
			Name    = ResolveName( e.steamId ),
			Kmh     = e.kmh,
			IsLocal = e.steamId == localSteamId,
			IsTop1  = i == 0,
		} ).ToList();
		_totalPages = _allRows.Count == 0 ? 0 : (_allRows.Count + PageSize - 1) / PageSize;

		var selfEntry = _allRows.FirstOrDefault( r => r.IsLocal );
		if ( selfEntry is not null )
		{
			_selfRow = selfEntry;
		}
		else if ( localSteamId != 0L )
		{
			_selfRow = new LbRow { Place = 0, SteamId = localSteamId, Name = ResolveName( localSteamId ), Kmh = 0f, IsLocal = true };
		}
		else
		{
			_selfRow = null;
		}

		SyncMouseCapture();
	}

	private static string ResolveName( long id, string fallback = "" )
	{
		foreach ( var pd in PlayerData.All )
		{
			if ( pd is { IsValid: true } && pd.SteamId == id && !string.IsNullOrWhiteSpace( pd.DisplayName ) )
				return pd.DisplayName;
		}

		var cached = SteamPersonaCache.Resolve( id );
		return string.IsNullOrWhiteSpace( cached ) || cached.StartsWith( "#" ) ? (string.IsNullOrWhiteSpace( fallback ) ? cached : fallback) : cached;
	}

	// ─── Pagination ───────────────────────────────────────────────────────────

	private void GoToPage( int page )
	{
		_currentPage = Math.Clamp( page, 0, Math.Max( 0, TotalPages - 1 ) );
		RequestRows();
	}

	/// <summary> Page indices to render, with -1 as a gap sentinel (renders as ···). </summary>
	private List<int> GetPageNumbers() =>
		LeaderboardPagination.GetPageIndicesWithEllipsis( _currentPage, TotalPages );

	// ─── Helpers ──────────────────────────────────────────────────────────────

	private static long GetLocalSteamId()
	{
		var pl = Player.FindLocalPlayer();
		var pd = pl?.PlayerData;
		return pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId )
			? pd.SteamId
			: 0L;
	}

	private void RebuildDummyRows()
	{
		_nameRevision    = SteamPersonaCache.Revision;
		_statsRevision   = PlayerStatsHttp.Revision;
		_activeTrapLabel = string.IsNullOrWhiteSpace( _activeTrapLabel ) ? DebugTrapLabel : _activeTrapLabel;

		var rng  = new Random( 42 );
		var rows = new List<LbRow>();
		var topSpeed = 348f;
		for ( var i = 0; i < DummyNames.Length; i++ )
		{
			var kmh    = topSpeed - i * rng.Next( 4, 11 );
			var isMe   = i == 7; // put local player at rank 8 for demo
			rows.Add( new LbRow
			{
				Place   = i + 1,
				SteamId = i + 1,
				Name    = DummyNames[i],
				Kmh     = MathF.Max( kmh, 80f ),
				IsLocal = isMe,
				IsTop1  = i == 0,
			} );
		}

		_allRows = rows;
		_selfRow = _allRows.First( r => r.IsLocal );
		_totalPages = _allRows.Count == 0 ? 0 : (_allRows.Count + PageSize - 1) / PageSize;
	}

	private static string FormatKmh( float k ) => k > 0f ? $"{k:0.0}" : "—";

	private string SelfPlaceText    => _selfRow?.Place > 0 ? $"{_selfRow.Place}." : "—";
	private string HintActionText   => _isOpen ? "Close leaderboard" : "Leaderboard";
	private bool   HasSelf          => _selfRow is not null;
	private bool   HasRows          => _allRows.Count > 0;

	private static string RowClasses( LbRow row )
	{
		var cls = "slb-row";
		if ( row.IsLocal )
			cls += " is-local";
		// Gold (top1) overrides green (local) — local top1 = gold
		if ( row.IsTop1 )
			cls += " is-top1";
		return cls;
	}

	protected override int BuildHash() => HashCode.Combine(
		_nearbyFound,
		_isOpen,
		_hintTrapLabel,
		_activeTrapLabel,
		_currentPage,
		_allRows.Count,
		_nameRevision,
		_statsRevision
	);}
