using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;

namespace Sandbox.UI;

[Title( "Drag HUD" )]
[Category( "UI" )]
public sealed partial class DragHud : PanelComponent
{
	private static DragHud _instance;

	public sealed class LbRow
	{
		public long SteamId { get; init; }
		public int Place { get; init; }
		public string Name { get; init; } = "";
		public float Time { get; init; }
		public bool IsLocal { get; init; }
		public bool IsTop1 { get; init; }
		public bool GapAbove { get; init; }
	}

	private int _uiRev;
	private int _statsRevision = -1;
	private int _nameRevision = -1;
	private DragRecordCloudDto _pb;
	private DragRecordCloudDto _wr;

	private bool _finished;
	private float _finishDisplayUntil;
	private float _splitFlashUntil;
	private int _lastSplitGate;
	private float _lastSplitCumulative;
	private float? _lastSplitDeltaPb;
	private float? _lastSplitDeltaWr;
	private List<float> _finishedSplits = new();
	private float _finishedTotal;
	private long _finishedRecordSteamId;
	private DragDistance _finishedDistance = DragDistance.OneQuarter;
	private DragDistance _splitFlashDistance = DragDistance.OneQuarter;
	private bool _finishIsNewPb;
	private bool _finishIsNewWr;
	private float _newPbFlashUntil;
	private float _newWrFlashUntil;
	private List<LbRow> _finishLbRows = new();
	private readonly Dictionary<string, LeaderboardsHttp.LeaderboardPage> _preloadedFinishPages = new( StringComparer.Ordinal );

	public static void NotifyStateChanged()
	{
		if ( _instance is { IsValid: true } )
			_instance._uiRev++;
	}

	public static void NotifyMirroredRaceCancelled()
	{
		if ( _instance is not { IsValid: true } )
			return;
		_instance._finished = false;
		_instance._splitFlashUntil = 0;
		_instance._newPbFlashUntil = 0;
		_instance._newWrFlashUntil = 0;
		_instance._finishDisplayUntil = 0;
		_instance._finishedRecordSteamId = 0L;
		_instance._uiRev++;
	}

	public static void NotifySplit( int gate1Based, float elapsedFromStart, DragDistance distance )
	{
		if ( _instance is not { IsValid: true } )
			return;

		_instance._splitFlashDistance = distance;
		_instance._lastSplitGate = gate1Based;
		_instance._lastSplitCumulative = elapsedFromStart;
		_instance.RefreshRecords();

		var pbTime = _instance._pb?.Splits?.Count >= gate1Based ? _instance._pb.Splits[gate1Based - 1] : (float?)null;
		var wrTime = _instance._wr?.Splits?.Count >= gate1Based ? _instance._wr.Splits[gate1Based - 1] : (float?)null;

		_instance._lastSplitDeltaPb = pbTime.HasValue ? elapsedFromStart - pbTime.Value : null;
		_instance._lastSplitDeltaWr = wrTime.HasValue ? elapsedFromStart - wrTime.Value : null;

		if ( _instance._lastSplitDeltaPb.HasValue && _instance._lastSplitDeltaPb.Value < -0.001f )
			_instance._newPbFlashUntil = (float)Time.Now + 2.4f;

		if ( _instance._lastSplitDeltaWr.HasValue && _instance._lastSplitDeltaWr.Value < -0.001f )
			_instance._newWrFlashUntil = (float)Time.Now + 2.4f;

		_instance._splitFlashUntil = (float)Time.Now + 2.4f;
		_instance._uiRev++;
	}

	public static void NotifyFinished( float totalSeconds, IReadOnlyList<float> splits, DragDistance distance, Task cloudWrite = null )
	{
		if ( _instance is not { IsValid: true } )
			return;

		_instance._finishedDistance = distance;
		_instance._finished = true;
		_instance._finishDisplayUntil = (float)Time.Now + 12f;
		_instance._finishedSplits = new List<float>( splits );
		_instance._finishedTotal = totalSeconds;
		_instance._finishedRecordSteamId = RaceUiMirror.GetRecordSteamIdForUi();
		_instance.RefreshRecords();

		var pbTotal = _instance._pb?.TotalSeconds ?? float.MaxValue;
		var wrTotal = _instance._wr?.TotalSeconds ?? float.MaxValue;
		_instance._finishIsNewPb = totalSeconds < pbTotal;
		_instance._finishIsNewWr = totalSeconds < wrTotal;

		_instance._finishLbRows = new List<LbRow>();
		_instance.TryApplyPreloadedFinishLeaderboard( totalSeconds );
		_instance.RefreshFinishLeaderboardFromApi( cloudWrite );
		_instance._uiRev++;
	}

	public static void PreloadLeaderboard( DragDistance distance )
	{
		if ( _instance is not { IsValid: true } )
			return;

		var recordId = DragData.GetRecordId( distance );
		if ( string.IsNullOrWhiteSpace( recordId ) )
			return;

		_ = _instance.PreloadLeaderboardAsync( recordId );
	}

	private async Task PreloadLeaderboardAsync( string recordId )
	{
		var localSteamId = GetLocalSteamId();
		var page = await LeaderboardsHttp.GetPageAsync( "drag", recordId, 0, 3, localSteamId );
		await GameTask.MainThread();

		if ( page is not null )
			_preloadedFinishPages[recordId] = page;
	}

	private bool TryApplyPreloadedFinishLeaderboard( float totalSeconds )
	{
		var recordId = DragData.GetRecordId( _finishedDistance );
		if ( !_preloadedFinishPages.TryGetValue( recordId, out var page ) || page is null )
			return false;

		ApplyFinishLeaderboardPage( page, _finishedRecordSteamId, totalSeconds );
		return true;
	}

	private void RefreshFinishLeaderboardFromApi( Task cloudWrite = null )
	{
		var recordId = DragData.GetRecordId( _finishedDistance );
		if ( string.IsNullOrWhiteSpace( recordId ) )
			return;

		_ = RefreshFinishLeaderboardFromApiAsync( recordId, _finishedTotal, _finishedRecordSteamId, cloudWrite );
	}

	private async Task RefreshFinishLeaderboardFromApiAsync( string recordId, float totalSeconds, long localSteamId, Task cloudWrite )
	{
		if ( cloudWrite is not null )
			await cloudWrite;

		var page = await LeaderboardsHttp.GetPageAsync( "drag", recordId, 0, 3, localSteamId );
		await GameTask.MainThread();

		if ( !_finished || recordId != DragData.GetRecordId( _finishedDistance ) || Math.Abs( totalSeconds - _finishedTotal ) > 0.001f )
			return;
		if ( page is null )
			return;

		_preloadedFinishPages[recordId] = page;
		ApplyFinishLeaderboardPage( page, localSteamId, totalSeconds );
		_uiRev++;
	}

	private void ApplyFinishLeaderboardPage( LeaderboardsHttp.LeaderboardPage page, long localSteamId, float totalSeconds )
	{
		_finishLbRows = BuildFinishRowsFromPage( page, localSteamId, totalSeconds );
		_nameRevision = SteamPersonaCache.Revision;
		if ( page.Rows.Count > 0 )
			_wr = new DragRecordCloudDto { TotalSeconds = (float)page.Rows[0].Value };
		if ( page.SelfRow is not null )
			_pb = new DragRecordCloudDto { TotalSeconds = Math.Min( (float)page.SelfRow.Value, totalSeconds ) };
	}

	private static List<LbRow> BuildFinishRowsFromPage( LeaderboardsHttp.LeaderboardPage page, long localSteamId, float totalSeconds )
	{
		var rows = page.Rows.Select( row =>
		{
			SteamPersonaCache.EnsureFetched( row.SteamId );
			return new LbRow
			{
				SteamId = row.SteamId,
				Place = row.Place,
				Name = ResolveLeaderboardName( row.SteamId, row.DisplayName ),
				Time = (float)row.Value,
				IsLocal = row.SteamId == localSteamId,
				IsTop1 = row.Place == 1,
			};
		} ).ToList();

		if ( page.SelfRow is not null && rows.All( row => !row.IsLocal ) )
		{
			SteamPersonaCache.EnsureFetched( page.SelfRow.SteamId );
			rows.Add( new LbRow
			{
				SteamId = page.SelfRow.SteamId,
				Place = page.SelfRow.Place,
				Name = ResolveLeaderboardName( page.SelfRow.SteamId, page.SelfRow.DisplayName ),
				Time = Math.Min( (float)page.SelfRow.Value, totalSeconds ),
				IsLocal = true,
				IsTop1 = page.SelfRow.Place == 1,
				GapAbove = page.SelfRow.Place > 4,
			} );
		}

		return rows;
	}

	private static string ResolveLeaderboardName( long id, string fallback )
	{
		foreach ( var pd in PlayerData.All )
		{
			if ( pd is { IsValid: true } && pd.SteamId == id && !string.IsNullOrWhiteSpace( pd.DisplayName ) )
				return pd.DisplayName;
		}

		var cached = SteamPersonaCache.Resolve( id );
		return string.IsNullOrWhiteSpace( cached ) || cached.StartsWith( "#" ) ? (string.IsNullOrWhiteSpace( fallback ) ? cached : fallback) : cached;
	}

	public bool ShowSplitFlash => (float)Time.Now < _splitFlashUntil;
	public bool ShowFinished => _finished && (float)Time.Now < _finishDisplayUntil;
	public bool FinishIsNewPb => _finishIsNewPb;
	public bool FinishIsNewWr => _finishIsNewWr;
	public bool ShowNewPbFlash => (float)Time.Now < _newPbFlashUntil;
	public bool ShowNewWrFlash => (float)Time.Now < _newWrFlashUntil;
	public float FinishedTotal => _finishedTotal;
	public float? FinishDeltaPb => _pb is { TotalSeconds: > 0f } ? _finishedTotal - _pb.TotalSeconds : null;
	public float? FinishDeltaWr => _wr is { TotalSeconds: > 0f } ? _finishedTotal - _wr.TotalSeconds : null;
	public IReadOnlyList<float> FinishedSplits => _finishedSplits;
	public int LastSplitGate => _lastSplitGate;
	public float LastSplitCumulative => _lastSplitCumulative;
	public float? LastSplitDeltaPb => _lastSplitDeltaPb;
	public float? LastSplitDeltaWr => _lastSplitDeltaWr;
	public IReadOnlyList<LbRow> FinishLeaderboard => _finishLbRows;

	public bool UiDragRunning =>
		DragSession.IsRunning
		|| (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.Drag && RaceUiMirror.PassengerRunActive);

	public bool UiDragCountdownVisible =>
		DragSession.IsCountdownActive
		|| (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.Drag && RaceUiMirror.PassengerCountdownActive);

	public float UiDragElapsed =>
		DragSession.IsRunning ? DragSession.ElapsedSeconds : RaceUiMirror.PassengerRunElapsed;

	public IReadOnlyList<float> UiDragSplits =>
		DragSession.IsRunning ? DragSession.SplitTimes : RaceUiMirror.SectorOrSplitTimes;

	public int UiDragProgress =>
		DragSession.IsRunning ? DragSession.ProgressCompleted : RaceUiMirror.ProgressCompleted;

	public string DragCountdownTextUi =>
		DragSession.IsCountdownActive ? DragSession.CountdownText : RaceUiMirror.PassengerCountdownText;

	public float DragCountdownStepProgressUi =>
		DragSession.IsCountdownActive ? DragSession.CountdownStepProgress : RaceUiMirror.PassengerCountdownStepProgress;

	public DragDistance DisplayDistance
	{
		get
		{
			if ( DragSession.IsActive ) return DragSession.ActiveDistance;
			if ( RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.Drag
			     && (RaceUiMirror.PassengerRunActive || RaceUiMirror.PassengerCountdownActive) )
				return RaceUiMirror.DragDistanceValue;
			if ( ShowFinished ) return _finishedDistance;
			if ( ShowSplitFlash ) return _splitFlashDistance;
			return DragDistance.OneQuarter;
		}
	}

	public int TotalGates => DragData.GetGateCount( DisplayDistance );
	public string PanelTitle => $"Dragstrip {DragData.GetDistanceLabel( DisplayDistance )}";

	protected override void OnStart()
	{
		_instance = this;
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _instance == this )
			_instance = null;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;

		if ( PlayerStatsHttp.Revision != _statsRevision )
		{
			_statsRevision = PlayerStatsHttp.Revision;
			RefreshRecords();
		}

		if ( ShowFinished && SteamPersonaCache.Revision != _nameRevision )
		{
			_finishLbRows = RefreshRowNames( _finishLbRows );
			_nameRevision = SteamPersonaCache.Revision;
		}

		if ( _finished && (float)Time.Now >= _finishDisplayUntil )
		{
			_finished = false;
			_finishedRecordSteamId = 0L;
		}

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		var show = (DragSession.IsActive || UiDragRunning || UiDragCountdownVisible || ShowSplitFlash || ShowFinished) && !hideHud;

		if ( show )
		{
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left = 0;
			Panel.Style.Right = 0;
			Panel.Style.Top = 0;
			Panel.Style.Bottom = 0;
			Panel.Style.Width = Length.Percent( 100 );
			Panel.Style.Height = Length.Percent( 100 );
			Panel.Style.ZIndex = 114;
		}

		SetClass( "hide", !show );
	}

	private void RefreshRecords()
	{
		_pb = null;
		_wr = null;
		var recordId = DragData.GetRecordId( DisplayDistance );
		var recordSteamId = GetRecordSteamIdForCurrentView();

		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.DragRecords?.TryGetValue( recordId, out var record ) != true || record is not { TotalSeconds: > 0f } )
				continue;

			if ( kv.Key == recordSteamId )
				_pb = record;

			if ( _wr == null || record.TotalSeconds < _wr.TotalSeconds )
				_wr = record;
		}
	}

	private void RebuildFinishLeaderboard( float myTotal )
	{
		_nameRevision = SteamPersonaCache.Revision;
		var localSteamId = GetRecordSteamIdForCurrentView();
		var recordId = DragData.GetRecordId( DisplayDistance );
		var entries = new List<(long steamId, float time)>();

		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.DragRecords?.TryGetValue( recordId, out var record ) != true || record is not { TotalSeconds: > 0f } )
				continue;

			entries.Add( (kv.Key, record.TotalSeconds) );
			SteamPersonaCache.EnsureFetched( kv.Key );
		}

		if ( localSteamId != 0L )
		{
			var idx = entries.FindIndex( entry => entry.steamId == localSteamId );
			if ( idx >= 0 )
			{
				if ( myTotal < entries[idx].time )
					entries[idx] = (localSteamId, myTotal);
			}
			else if ( myTotal > 0f )
			{
				entries.Add( (localSteamId, myTotal) );
				SteamPersonaCache.EnsureFetched( localSteamId );
			}
		}

		if ( entries.Count == 0 )
		{
			_finishLbRows = new List<LbRow>();
			return;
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

		var all = entries.Select( (entry, i) => new LbRow
		{
			SteamId = entry.steamId,
			Place = i + 1,
			Name = ResolveName( entry.steamId ),
			Time = entry.time,
			IsLocal = entry.steamId == localSteamId,
			IsTop1 = i == 0,
		} ).ToList();

		var localPlace = all.FirstOrDefault( row => row.IsLocal )?.Place ?? 0;
		_finishLbRows = localPlace == 0 ? all.Take( 3 ).ToList() : SelectVisibleRows( all, localPlace );
	}

	private long GetRecordSteamIdForCurrentView()
	{
		if ( ShowFinished && _finishedRecordSteamId != 0L )
			return _finishedRecordSteamId;

		return RaceUiMirror.GetRecordSteamIdForUi();
	}

	private static long GetLocalSteamId()
	{
		var pd = Player.FindLocalPlayer()?.PlayerData;
		return pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId )
			? pd.SteamId
			: RaceUiMirror.GetRecordSteamIdForUi();
	}

	private static List<LbRow> RefreshRowNames( IEnumerable<LbRow> rows ) =>
		rows.Select( row => new LbRow
		{
			SteamId = row.SteamId,
			Place = row.Place,
			Name = row.SteamId > 0 ? ResolveLeaderboardName( row.SteamId, row.Name ) : row.Name,
			Time = row.Time,
			IsLocal = row.IsLocal,
			IsTop1 = row.IsTop1,
			GapAbove = row.GapAbove,
		} ).ToList();

	private static List<LbRow> SelectVisibleRows( List<LbRow> all, int localPlace )
	{
		if ( localPlace <= 2 )
			return all.Take( 3 ).ToList();

		var result = new List<LbRow>();
		var top1 = all[0];
		var above = all[localPlace - 2];
		var me = all[localPlace - 1];
		var below = localPlace < all.Count ? all[localPlace] : null;

		result.Add( top1 );
		result.Add( new LbRow
		{
			SteamId = above.SteamId,
			Place = above.Place,
			Name = above.Name,
			Time = above.Time,
			IsLocal = above.IsLocal,
			IsTop1 = above.IsTop1,
			GapAbove = above.Place > top1.Place + 1,
		} );
		result.Add( me );

		if ( below is not null )
			result.Add( below );

		return result;
	}

	protected override int BuildHash()
	{
		var hash = new HashCode();
		hash.Add( _uiRev );
		hash.Add( DragSession.IsActive );
		hash.Add( DragSession.IsRunning );
		hash.Add( DragSession.IsCountdownActive );
		hash.Add( DragCountdownTextUi );
		hash.Add( DragCountdownStepProgressUi );
		hash.Add( UiDragElapsed );
		hash.Add( UiDragProgress );
		hash.Add( UiDragSplits.Count );
		hash.Add( RaceUiMirror.IsMirroring );
		hash.Add( (int)RaceUiMirror.ActiveKind );
		hash.Add( RaceUiMirror.PassengerCountdownActive );
		hash.Add( RaceUiMirror.PassengerRunActive );
		hash.Add( ShowSplitFlash );
		hash.Add( ShowFinished );
		hash.Add( _finishedTotal );
		hash.Add( FinishDeltaPb );
		hash.Add( FinishDeltaWr );
		hash.Add( DisplayDistance );
		return hash.ToHashCode();
	}
}
