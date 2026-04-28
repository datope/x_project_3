using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo.Driving;

namespace Sandbox.UI;

[Title( "Time trial leaderboard" )]
[Category( "UI" )]
public sealed partial class TimeTrialLeaderboardHud : PanelComponent
{
	private const int PageSize = 15;

	private sealed class LbRow
	{
		public int    Place        { get; init; }
		public string Name         { get; init; } = "";
		public float  TotalSeconds { get; init; }
		public bool   IsLocal      { get; init; }
		public bool   IsTop1       { get; init; }
	}

	private bool        _inZone;
	private List<LbRow> _allRows        = new();
	private LbRow       _selfRow;
	private int         _nameRevision   = -1;
	private int         _statsRevision  = -1;
	private string      _boardTrialId   = TimeTrial1Data.TrialId;
	private int         _currentPage;

	public static bool IsLeaderboardOpen { get; private set; }

	private int TotalPages => _allRows.Count == 0 ? 0 : (_allRows.Count + PageSize - 1) / PageSize;

	private List<LbRow> PageRows =>
		_allRows.Skip( _currentPage * PageSize ).Take( PageSize ).ToList();

	private bool ShowSelfRow => HasSelf && !PageRows.Any( r => r.IsLocal );
	public bool ShowBoard => _inZone && !TimeTrial1Session.IsActive && !TimeTrial2Session.IsActive && !TimeTrial3Session.IsActive
		&& !(Player.FindLocalPlayer()?.WantsHideHud ?? false);

	public string BoardTitle
	{
		get
		{
			if ( _boardTrialId == TimeTrial3Data.TrialId ) return "City time trial";
			if ( _boardTrialId == TimeTrial2Data.TrialId ) return "Circuit time trial";
			return "Parking uphill time trial";
		}
	}

	protected override void OnStart()
	{
		Panel.AcceptsFocus = false;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;
		
		var sc = Game.ActiveScene;
		_inZone = false;
		if ( sc is { IsValid: true } )
		{
			if ( TimeTrial1Session.IsLocalPlayerInAnyStartZone( sc ) )
			{
				_inZone = true;
				_boardTrialId = TimeTrial1Data.TrialId;
			}
			else if ( TimeTrial2Session.IsLocalPlayerInAnyStartZone( sc ) )
			{
				_inZone = true;
				_boardTrialId = TimeTrial2Data.TrialId;
			}
			else if ( TimeTrial3Session.IsLocalPlayerInAnyStartZone( sc ) )
			{
				_inZone = true;
				_boardTrialId = TimeTrial3Data.TrialId;
			}
		}

		IsLeaderboardOpen = ShowBoard;

		if ( ShowBoard && (SteamPersonaCache.Revision != _nameRevision || PlayerStatsHttp.Revision != _statsRevision) )
		{
			RebuildRows();
		}

		if ( ShowBoard )
		{
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left     = 24f * Hud.Scale;
			Panel.Style.Top      = 24f * Hud.Scale;
			Panel.Style.Bottom   = null;
			Panel.Style.Right    = null;
			Panel.Style.Width    = null;
			Panel.Style.ZIndex   = 116;
		}

		SetClass( "hide", !ShowBoard );
	}

	protected override void OnDestroy()
	{
		IsLeaderboardOpen = false;
	}

	private void RebuildRows()
	{
		_nameRevision = SteamPersonaCache.Revision;
		_statsRevision = PlayerStatsHttp.Revision;
		var localSteamId = GetLocalSteamId();

		var entries = new List<(long steamId, float time)>();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.TimeTrialRecords?.TryGetValue( _boardTrialId, out var tt ) == true
			     && tt is { TotalSeconds: > 0f } )
			{
				entries.Add( (kv.Key, tt.TotalSeconds) );
				SteamPersonaCache.EnsureFetched( kv.Key );
			}
		}

		entries.Sort( (a, b) => a.time.CompareTo( b.time ) );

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
			Place        = i + 1,
			Name         = ResolveName( e.steamId ),
			TotalSeconds = e.time,
			IsLocal      = e.steamId == localSteamId,
			IsTop1       = i == 0,
		} ).ToList();

		var selfEntry = _allRows.FirstOrDefault( r => r.IsLocal );
		if ( selfEntry is not null )
		{
			_selfRow = selfEntry;
		}
		else if ( localSteamId != 0L )
		{
			_selfRow = new LbRow { Place = 0, Name = ResolveName( localSteamId ), TotalSeconds = 0f, IsLocal = true };
		}
		else
		{
			_selfRow = null;
		}

		_currentPage = Math.Clamp( _currentPage, 0, Math.Max( 0, TotalPages - 1 ) );
	}

	private void GoToPage( int page )
	{
		_currentPage = Math.Clamp( page, 0, Math.Max( 0, TotalPages - 1 ) );
	}

	private List<int> GetPageNumbers() =>
		LeaderboardPagination.GetPageIndicesWithEllipsis( _currentPage, TotalPages );

	private static long GetLocalSteamId()
	{
		var pl = Player.FindLocalPlayer();
		var pd = pl?.PlayerData;
		return pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId )
			? pd.SteamId
			: 0L;
	}

	private string FormatSeconds( float sec )
	{
		if ( sec <= 0f || float.IsNaN( sec ) )
			return "—";
		var m = (int)(sec / 60f);
		var s = sec - m * 60f;
		return $"{m:00}:{s:00.000}";
	}

	private string SelfPlaceText    => _selfRow?.Place > 0 ? $"{_selfRow.Place}." : "—";
	private bool   HasSelf          => _selfRow is not null;
	private bool   HasRows          => _allRows.Count > 0;

	private static string RowClasses( LbRow row )
	{
		var cls = "ttlb-row";
		if ( row.IsLocal )
			cls += " is-local";
		if ( row.IsTop1 )
			cls += " is-top1";
		return cls;
	}

	protected override int BuildHash()
	{
		var hash = new HashCode();
		hash.Add( BoardTitle );
		hash.Add( _inZone );
		hash.Add( _boardTrialId );
		hash.Add( TimeTrial1Session.IsActive );
		hash.Add( TimeTrial2Session.IsActive );
		hash.Add( TimeTrial3Session.IsActive );
		hash.Add( _allRows.Count );
		hash.Add( _currentPage );
		hash.Add( _nameRevision );
		hash.Add( _statsRevision );
		return hash.ToHashCode();
	}
}
