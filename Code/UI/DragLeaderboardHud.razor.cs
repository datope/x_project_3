using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;

namespace Sandbox.UI;

[Title( "Drag leaderboard" )]
[Category( "UI" )]
public sealed partial class DragLeaderboardHud : PanelComponent
{
	private const int PageSize = 15;

	private sealed class LbRow
	{
		public int Place { get; init; }
		public long SteamId { get; init; }
		public string Name { get; init; } = "";
		public float TotalSeconds { get; init; }
		public bool IsLocal { get; init; }
		public bool IsTop1 { get; init; }
	}

	private bool _inZone;
	private DragDistance _boardDistance = DragDistance.OneQuarter;
	private List<LbRow> _allRows = new();
	private LbRow _selfRow;
	private int _nameRevision = -1;
	private int _statsRevision = -1;
	private int _uiRev;
	private int _currentPage;
	private int _totalPages;
	private bool _fetchInFlight;
	private string _loadedRequestKey = "";
	private LeaderboardsHttp.LeaderboardPage _loadedPage;

	public static bool IsLeaderboardOpen { get; private set; }

	private int TotalPages => _totalPages;

	private List<LbRow> PageRows =>
		_allRows;
	private bool ShowSelfRow => HasSelf && !PageRows.Any( row => row.IsLocal );

	public bool ShowBoard => _inZone
		&& !TimeTrials.IsAnyActive
		&& !DragStartSelectHud.IsOpen
		&& !(Player.FindLocalPlayer()?.WantsHideHud ?? false);

	public string BoardTitle => $"Dragstrip {DragData.GetDistanceLabel( _boardDistance )}";

	protected override void OnStart()
	{
		Panel.AcceptsFocus = false;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;

		var scene = Game.ActiveScene;
		_inZone = scene is { IsValid: true } && DragSession.IsLocalPlayerInAnyStartZone( scene );

		IsLeaderboardOpen = ShowBoard;

		if ( ShowBoard )
		{
			HandleDistanceInput();

			if ( SteamPersonaCache.Revision != _nameRevision )
				ApplyLoadedPage();

			if ( _loadedRequestKey != CurrentRequestKey )
				RequestRows();

			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left = 24f * Hud.Scale;
			Panel.Style.Top = 24f * Hud.Scale;
			Panel.Style.Bottom = null;
			Panel.Style.Right = null;
			Panel.Style.Width = null;
			Panel.Style.ZIndex = 116;
		}

		SetClass( "hide", !ShowBoard );
	}

	protected override void OnDestroy()
	{
		IsLeaderboardOpen = false;
	}

	private void HandleDistanceInput()
	{
		if ( Input.Keyboard.Pressed( "[" ) )
			SelectDistanceOffset( -1 );

		if ( Input.Keyboard.Pressed( "]" ) )
			SelectDistanceOffset( 1 );
	}

	private void SelectDistanceOffset( int offset )
	{
		var distances = DragData.AllDistances;
		var index = 0;
		for ( var i = 0; i < distances.Count; i++ )
		{
			if ( distances[i] != _boardDistance )
				continue;

			index = i;
			break;
		}

		index = (index + offset + distances.Count) % distances.Count;
		_boardDistance = distances[index];
		_currentPage = 0;
		RequestRows();
		_uiRev++;
	}

	private string CurrentRequestKey => $"{DragData.GetRecordId( _boardDistance )}:{_currentPage}";

	private void RequestRows()
	{
		if ( _fetchInFlight )
			return;

		_fetchInFlight = true;
		var recordId = DragData.GetRecordId( _boardDistance );
		var page = _currentPage;
		_ = FetchRowsAsync( recordId, page );
	}

	private async Task FetchRowsAsync( string recordId, int pageIndex )
	{
		var page = await LeaderboardsHttp.GetPageAsync( "drag", recordId, pageIndex, PageSize, GetLocalSteamId() );
		await GameTask.MainThread();

		if ( recordId != DragData.GetRecordId( _boardDistance ) || pageIndex != _currentPage )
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
				TotalSeconds = (float)row.Value,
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
				TotalSeconds = (float)_loadedPage.SelfRow.Value,
				IsLocal = true,
				IsTop1 = _loadedPage.SelfRow.Place == 1,
			}
			: null;

		_currentPage = Math.Clamp( _currentPage, 0, Math.Max( 0, TotalPages - 1 ) );
	}

	private void ClearRows()
	{
		_loadedRequestKey = CurrentRequestKey;
		_loadedPage = null;
		_allRows.Clear();
		_selfRow = null;
		_totalPages = 0;
	}

	private void RebuildRowsFromSnapshot()
	{
		_nameRevision = SteamPersonaCache.Revision;
		_statsRevision = PlayerStatsHttp.Revision;
		var localSteamId = GetLocalSteamId();
		var recordId = DragData.GetRecordId( _boardDistance );

		var entries = new List<(long steamId, float time)>();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.DragRecords?.TryGetValue( recordId, out var record ) == true
			     && record is { TotalSeconds: > 0f } )
			{
				entries.Add( (kv.Key, record.TotalSeconds) );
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
			nameOverrides.TryGetValue( id, out var name ) && !string.IsNullOrWhiteSpace( name )
				? name
				: SteamPersonaCache.Resolve( id );

		_allRows = entries.Select( (entry, i) => new LbRow
		{
			Place = i + 1,
			SteamId = entry.steamId,
			Name = ResolveName( entry.steamId ),
			TotalSeconds = entry.time,
			IsLocal = entry.steamId == localSteamId,
			IsTop1 = i == 0,
		} ).ToList();
		_totalPages = _allRows.Count == 0 ? 0 : (_allRows.Count + PageSize - 1) / PageSize;

		var selfEntry = _allRows.FirstOrDefault( row => row.IsLocal );
		if ( selfEntry is not null )
			_selfRow = selfEntry;
		else if ( localSteamId != 0L )
			_selfRow = new LbRow { Place = 0, SteamId = localSteamId, Name = ResolveName( localSteamId ), TotalSeconds = 0f, IsLocal = true };
		else
			_selfRow = null;

		_currentPage = Math.Clamp( _currentPage, 0, Math.Max( 0, TotalPages - 1 ) );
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

	private void GoToPage( int page )
	{
		_currentPage = Math.Clamp( page, 0, Math.Max( 0, TotalPages - 1 ) );
		RequestRows();
	}

	private List<int> GetPageNumbers() =>
		LeaderboardPagination.GetPageIndicesWithEllipsis( _currentPage, TotalPages );

	private static long GetLocalSteamId()
	{
		var player = Player.FindLocalPlayer();
		var data = player?.PlayerData;
		return data is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( data.SteamId )
			? data.SteamId
			: 0L;
	}

	private string FormatSeconds( float seconds )
	{
		if ( seconds <= 0f || float.IsNaN( seconds ) )
			return "—";

		var m = (int)(seconds / 60f);
		var s = seconds - m * 60f;
		return $"{m:00}:{s:00.000}";
	}

	private string SelfPlaceText => _selfRow?.Place > 0 ? $"{_selfRow.Place}." : "—";
	private bool HasSelf => _selfRow is not null;
	private bool HasRows => _allRows.Count > 0;

	private static string RowClasses( LbRow row )
	{
		var cls = "dglb-row";
		if ( row.IsLocal )
			cls += " is-local";
		if ( row.IsTop1 )
			cls += " is-top1";
		return cls;
	}

	protected override int BuildHash()
	{
		var hash = new HashCode();
		hash.Add( _uiRev );
		hash.Add( BoardTitle );
		hash.Add( _inZone );
		hash.Add( _boardDistance );
		hash.Add( TimeTrials.IsAnyActive );
		hash.Add( DragStartSelectHud.IsOpen );
		hash.Add( _allRows.Count );
		hash.Add( _currentPage );
		hash.Add( _nameRevision );
		hash.Add( _statsRevision );
		return hash.ToHashCode();
	}
}
