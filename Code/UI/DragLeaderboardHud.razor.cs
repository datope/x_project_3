using System;
using System.Collections.Generic;
using System.Linq;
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

	public static bool IsLeaderboardOpen { get; private set; }

	private int TotalPages => _allRows.Count == 0 ? 0 : (_allRows.Count + PageSize - 1) / PageSize;

	private List<LbRow> PageRows =>
		_allRows.Skip( _currentPage * PageSize ).Take( PageSize ).ToList();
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

			if ( SteamPersonaCache.Revision != _nameRevision || PlayerStatsHttp.Revision != _statsRevision )
				RebuildRows();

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
		RebuildRows();
		_uiRev++;
	}

	private void RebuildRows()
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
			Name = ResolveName( entry.steamId ),
			TotalSeconds = entry.time,
			IsLocal = entry.steamId == localSteamId,
			IsTop1 = i == 0,
		} ).ToList();

		var selfEntry = _allRows.FirstOrDefault( row => row.IsLocal );
		if ( selfEntry is not null )
			_selfRow = selfEntry;
		else if ( localSteamId != 0L )
			_selfRow = new LbRow { Place = 0, Name = ResolveName( localSteamId ), TotalSeconds = 0f, IsLocal = true };
		else
			_selfRow = null;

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
