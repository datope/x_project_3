using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;

namespace Sandbox.UI;

[Title( "Time trial HUD" )]
[Category( "UI" )]
public sealed partial class TimeTrialHud : PanelComponent
{
	private static TimeTrialHud _instance;

	public sealed class LbRow
	{
		public long   SteamId  { get; init; }
		public int    Place    { get; init; }
		public string Name     { get; init; } = "";
		public float  Time     { get; init; }
		public bool   IsLocal  { get; init; }
		public bool   IsTop1   { get; init; }
		public bool   GapAbove { get; init; }
	}

	private bool _finished;
	private float _finishDisplayUntil;
	private float _splitFlashUntil;
	private int _lastSplitCp;
	private float _lastSplitCumulative;
	private float? _lastSplitDeltaPb;
	private float? _lastSplitDeltaWr;
	private List<float> _finishedSectors = new();
	private float _finishedTotal;
	private long _finishedRecordSteamId;
	private bool _finishIsNewPb;
	private bool _finishIsNewWr;

	private float _newPbFlashUntil;
	private float _newWrFlashUntil;

	private int _statsRevision = -1;
	private TimeTrialPbCloudDto _pb;
	private TimeTrialPbCloudDto _wr;
	private int _nameRevision = -1;
	private List<LbRow> _finishLbRows = new();
	private string _finishedTrialId = TimeTrial1Data.TrialId;
	private string _splitFlashTrialId = TimeTrial1Data.TrialId;
	private readonly Dictionary<string, LeaderboardsHttp.LeaderboardPage> _preloadedFinishPages = new( StringComparer.Ordinal );

	public static void NotifyStateChanged()
	{
		if ( _instance is { IsValid: true } )
			_instance._uiRev++;
	}

	/// <summary> Сброс всплывашек при отмене забега на клиенте пассажира. </summary>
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

	public static void NotifySplit( int checkpoint1Based, float elapsedFromStart, string trialId )
	{
		if ( _instance is not { IsValid: true } )
			return;

		_instance._splitFlashTrialId = string.IsNullOrEmpty( trialId ) ? TimeTrial1Data.TrialId : trialId;
		_instance._lastSplitCp = checkpoint1Based;
		_instance._lastSplitCumulative = elapsedFromStart;

		_instance.RefreshRecords();

		var pbTime = _instance._pb?.Splits?.Count >= checkpoint1Based ? _instance._pb.Splits[checkpoint1Based - 1] : (float?)null;
		var wrTime = _instance._wr?.Splits?.Count >= checkpoint1Based ? _instance._wr.Splits[checkpoint1Based - 1] : (float?)null;

		_instance._lastSplitDeltaPb = pbTime.HasValue ? elapsedFromStart - pbTime.Value : null;
		_instance._lastSplitDeltaWr = wrTime.HasValue ? elapsedFromStart - wrTime.Value : null;

		if ( _instance._lastSplitDeltaPb.HasValue && _instance._lastSplitDeltaPb.Value < -0.001f )
			_instance._newPbFlashUntil = (float)Time.Now + 2.4f;
		if ( _instance._lastSplitDeltaWr.HasValue && _instance._lastSplitDeltaWr.Value < -0.001f )
			_instance._newWrFlashUntil = (float)Time.Now + 2.4f;

		_instance._splitFlashUntil = (float)Time.Now + 2.4f;
		_instance._uiRev++;
	}

	public static void NotifyFinished( float totalSeconds, IReadOnlyList<float> sectorTimes, string trialId, Task cloudWrite = null )
	{
		if ( _instance is not { IsValid: true } )
			return;
		_instance._finishedTrialId = string.IsNullOrEmpty( trialId ) ? TimeTrial1Data.TrialId : trialId;
		_instance._finished = true;
		_instance._finishDisplayUntil = (float)Time.Now + 12f;
		_instance._finishedSectors = new List<float>( sectorTimes );
		_instance._finishedTotal = totalSeconds;
		_instance._finishedRecordSteamId = RaceUiMirror.GetRecordSteamIdForUi();

		_instance.RefreshRecords();

		var pbTot = _instance._pb?.TotalSeconds ?? float.MaxValue;
		var wrTot = _instance._wr?.TotalSeconds ?? float.MaxValue;
		_instance._finishIsNewPb = totalSeconds < pbTot;
		_instance._finishIsNewWr = totalSeconds < wrTot;

		_instance._finishLbRows = new List<LbRow>();
		_instance.TryApplyPreloadedFinishLeaderboard( totalSeconds );
		_instance.RefreshFinishLeaderboardFromApi( cloudWrite );
		_instance._uiRev++;
	}

	public static void PreloadLeaderboard( string trialId )
	{
		if ( _instance is not { IsValid: true } || string.IsNullOrWhiteSpace( trialId ) )
			return;

		_ = _instance.PreloadLeaderboardAsync( trialId );
	}

	private async Task PreloadLeaderboardAsync( string trialId )
	{
		var localSteamId = GetLocalSteamId();
		var page = await LeaderboardsHttp.GetPageAsync( "timetrial", trialId, 0, 3, localSteamId );
		await GameTask.MainThread();

		if ( page is not null )
			_preloadedFinishPages[trialId] = page;
	}

	private bool TryApplyPreloadedFinishLeaderboard( float totalSeconds )
	{
		if ( !_preloadedFinishPages.TryGetValue( _finishedTrialId, out var page ) || page is null )
			return false;

		ApplyFinishLeaderboardPage( page, _finishedRecordSteamId, totalSeconds );
		return true;
	}

	private void RefreshFinishLeaderboardFromApi( Task cloudWrite = null )
	{
		if ( string.IsNullOrWhiteSpace( _finishedTrialId ) )
			return;

		_ = RefreshFinishLeaderboardFromApiAsync( _finishedTrialId, _finishedTotal, _finishedRecordSteamId, cloudWrite );
	}

	private async Task RefreshFinishLeaderboardFromApiAsync( string trialId, float totalSeconds, long localSteamId, Task cloudWrite )
	{
		if ( cloudWrite is not null )
			await cloudWrite;

		var page = await LeaderboardsHttp.GetPageAsync( "timetrial", trialId, 0, 3, localSteamId );
		await GameTask.MainThread();

		if ( !_finished || trialId != _finishedTrialId || Math.Abs( totalSeconds - _finishedTotal ) > 0.001f )
			return;
		if ( page is null )
			return;

		_preloadedFinishPages[trialId] = page;
		ApplyFinishLeaderboardPage( page, localSteamId, totalSeconds );
		_uiRev++;
	}

	private void ApplyFinishLeaderboardPage( LeaderboardsHttp.LeaderboardPage page, long localSteamId, float totalSeconds )
	{
		_finishLbRows = BuildFinishRowsFromPage( page, localSteamId, totalSeconds );
		_nameRevision = SteamPersonaCache.Revision;
		if ( page.Rows.Count > 0 )
			_wr = new TimeTrialPbCloudDto { TotalSeconds = (float)page.Rows[0].Value };
		if ( page.SelfRow is not null )
			_pb = new TimeTrialPbCloudDto { TotalSeconds = Math.Min( (float)page.SelfRow.Value, totalSeconds ) };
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

	private int _uiRev;

	public bool ShowSplitFlash => (float)Time.Now < _splitFlashUntil;
	public bool ShowFinished => _finished && (float)Time.Now < _finishDisplayUntil;
	public bool FinishIsNewPb => _finishIsNewPb;
	public bool FinishIsNewWr => _finishIsNewWr;
	public float FinishedTotal => _finishedTotal;
	public IReadOnlyList<float> FinishedSectors => _finishedSectors;
	public int LastSplitCheckpoint => _lastSplitCp;
	public float LastSplitCumulative => _lastSplitCumulative;
	public float? LastSplitDeltaPb => _lastSplitDeltaPb;
	public float? LastSplitDeltaWr => _lastSplitDeltaWr;

	public bool ShowNewPbFlash => (float)Time.Now < _newPbFlashUntil;
	public bool ShowNewWrFlash => (float)Time.Now < _newWrFlashUntil;

	public bool UiTimeTrial1 =>
		TimeTrial1Session.IsActive
		|| (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial1
			&& (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive));

	public bool UiTimeTrial2 =>
		TimeTrial2Session.IsActive
		|| (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial2
			&& (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive));

	public bool UiTimeTrial3 =>
		TimeTrial3Session.IsActive
		|| (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial3
			&& (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive));

	public int UiProgressCompleted =>
		TimeTrial1Session.IsActive ? TimeTrial1Session.ProgressCompleted
			: TimeTrial2Session.IsActive ? TimeTrial2Session.ProgressCompleted
			: TimeTrial3Session.IsActive ? TimeTrial3Session.ProgressCompleted
			: RaceUiMirror.ProgressCompleted;

	public IReadOnlyList<float> UiSectorTimes =>
		TimeTrial1Session.IsActive ? TimeTrial1Session.SectorTimes
			: TimeTrial2Session.IsActive ? TimeTrial2Session.SectorTimes
			: TimeTrial3Session.IsActive ? TimeTrial3Session.SectorTimes
			: RaceUiMirror.SectorOrSplitTimes;

	public float UiElapsedSeconds =>
		TimeTrial1Session.IsActive ? TimeTrial1Session.ElapsedSeconds
			: TimeTrial2Session.IsActive ? TimeTrial2Session.ElapsedSeconds
			: TimeTrial3Session.IsActive ? TimeTrial3Session.ElapsedSeconds
			: RaceUiMirror.PassengerRunElapsed;

	public int TotalSectors
	{
		get
		{
			if ( TimeTrial1Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial1 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
				return TimeTrial1Data.CheckpointWorldPositions.Count;
			if ( TimeTrial2Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial2 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
				return TimeTrial2Data.CheckpointWorldPositions.Count;
			if ( TimeTrial3Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial3 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
				return TimeTrial3Data.CheckpointWorldPositions.Count;
			if ( ShowFinished && _finishedTrialId == TimeTrial2Data.TrialId )
				return TimeTrial2Data.CheckpointWorldPositions.Count;
			if ( ShowFinished && _finishedTrialId == TimeTrial3Data.TrialId )
				return TimeTrial3Data.CheckpointWorldPositions.Count;
			if ( ShowSplitFlash && _splitFlashTrialId == TimeTrial2Data.TrialId )
				return TimeTrial2Data.CheckpointWorldPositions.Count;
			if ( ShowSplitFlash && _splitFlashTrialId == TimeTrial3Data.TrialId )
				return TimeTrial3Data.CheckpointWorldPositions.Count;
			return TimeTrial1Data.CheckpointWorldPositions.Count;
		}
	}

	/// <summary> Заголовок панели и хинта для текущего трека. </summary>
	public string PanelTitle
	{
		get
		{
			if ( TimeTrial3Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial3 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive))
			     || (ShowFinished && _finishedTrialId == TimeTrial3Data.TrialId) || (ShowSplitFlash && _splitFlashTrialId == TimeTrial3Data.TrialId) )
				return "City time trial";
			if ( TimeTrial2Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial2 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive))
			     || (ShowFinished && _finishedTrialId == TimeTrial2Data.TrialId) || (ShowSplitFlash && _splitFlashTrialId == TimeTrial2Data.TrialId) )
				return "Circuit time trial";
			return "Parking uphill time trial";
		}
	}

	public IReadOnlyList<LbRow> FinishLeaderboard => _finishLbRows;

	public bool ShowStartCountdown =>
		(RaceStartCountdown.IsActive
		 && RaceStartCountdown.Mode is RaceStartCountdown.CountdownMode.TimeTrial1
			 or RaceStartCountdown.CountdownMode.TimeTrial2
			 or RaceStartCountdown.CountdownMode.TimeTrial3)
		|| (RaceUiMirror.PassengerCountdownActive
			&& RaceUiMirror.PassengerCountdownMode is RaceStartCountdown.CountdownMode.TimeTrial1
				or RaceStartCountdown.CountdownMode.TimeTrial2
				or RaceStartCountdown.CountdownMode.TimeTrial3);

	public string StartCountdownTitle
	{
		get
		{
			var mode = RaceStartCountdown.IsActive
				? RaceStartCountdown.Mode
				: RaceUiMirror.PassengerCountdownMode;
			return mode switch
			{
				RaceStartCountdown.CountdownMode.TimeTrial3 => "City time trial",
				RaceStartCountdown.CountdownMode.TimeTrial2 => "Circuit time trial",
				_ => "Parking uphill time trial"
			};
		}
	}

	public float CountdownStepProgressUi =>
		RaceStartCountdown.IsActive ? RaceStartCountdown.CountdownStepProgress : RaceUiMirror.PassengerCountdownStepProgress;

	public string CountdownTextUi =>
		RaceStartCountdown.IsActive ? RaceStartCountdown.CountdownText : RaceUiMirror.PassengerCountdownText;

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
		var show = (UiTimeTrial1 || UiTimeTrial2 || UiTimeTrial3 || ShowSplitFlash || ShowFinished) && !hideHud;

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
		var trialId = SelectRecordsTrialId();
		var recordSteamId = GetRecordSteamIdForCurrentView();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.TimeTrialRecords?.TryGetValue( trialId, out var tt ) == true
				&& tt is { TotalSeconds: > 0f } )
			{
				if ( kv.Key == recordSteamId )
					_pb = tt;

				if ( _wr == null || tt.TotalSeconds < _wr.TotalSeconds )
					_wr = tt;
			}
		}
	}

	private string SelectRecordsTrialId()
	{
		if ( TimeTrial1Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial1 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
			return TimeTrial1Data.TrialId;
		if ( TimeTrial2Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial2 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
			return TimeTrial2Data.TrialId;
		if ( TimeTrial3Session.IsActive || (RaceUiMirror.IsMirroring && RaceUiMirror.ActiveKind == RaceUiMirror.Kind.TimeTrial3 && (RaceUiMirror.PassengerCountdownActive || RaceUiMirror.PassengerRunActive)) )
			return TimeTrial3Data.TrialId;
		if ( _finished && !string.IsNullOrEmpty( _finishedTrialId ) ) return _finishedTrialId;
		if ( ShowSplitFlash && !string.IsNullOrEmpty( _splitFlashTrialId ) ) return _splitFlashTrialId;
		return TimeTrial1Data.TrialId;
	}

	private void RebuildFinishLeaderboard( float myTotal )
	{
		_nameRevision = SteamPersonaCache.Revision;
		var localSteamId = GetRecordSteamIdForCurrentView();
		var trialId = SelectRecordsTrialId();

		var entries = new List<(long steamId, float time)>();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.TimeTrialRecords?.TryGetValue( trialId, out var tt ) == true
				&& tt is { TotalSeconds: > 0f } )
			{
				entries.Add( (kv.Key, tt.TotalSeconds) );
				SteamPersonaCache.EnsureFetched( kv.Key );
			}
		}

		if ( localSteamId != 0L )
		{
			var idx = entries.FindIndex( e => e.steamId == localSteamId );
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
			nameOverrides.TryGetValue( id, out var n ) && !string.IsNullOrWhiteSpace( n )
				? n
				: SteamPersonaCache.Resolve( id );

		var all = entries.Select( (e, i) => new LbRow
		{
			SteamId = e.steamId,
			Place   = i + 1,
			Name    = ResolveName( e.steamId ),
			Time    = e.time,
			IsLocal = e.steamId == localSteamId,
			IsTop1  = i == 0,
		} ).ToList();

		var localPlace = all.FirstOrDefault( r => r.IsLocal )?.Place ?? 0;
		if ( localPlace == 0 )
		{
			_finishLbRows = all.Take( 3 ).ToList();
			return;
		}

		_finishLbRows = SelectVisibleRows( all, localPlace );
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

		var gapAbove = above.Place > top1.Place + 1;
		result.Add( new LbRow
		{
			SteamId  = above.SteamId,
			Place    = above.Place,
			Name     = above.Name,
			Time     = above.Time,
			IsLocal  = above.IsLocal,
			IsTop1   = above.IsTop1,
			GapAbove = gapAbove,
		} );

		result.Add( me );
		if ( below is not null )
			result.Add( below );

		return result;
	}

	protected override int BuildHash()
	{
		var h = new HashCode();
		h.Add( _uiRev );
		h.Add( UiTimeTrial1 );
		h.Add( UiElapsedSeconds );
		h.Add( UiProgressCompleted );
		h.Add( UiSectorTimes.Count );
		h.Add( UiTimeTrial2 );
		h.Add( UiTimeTrial3 );
		h.Add( RaceUiMirror.IsMirroring );
		h.Add( (int)RaceUiMirror.ActiveKind );
		h.Add( RaceUiMirror.PassengerCountdownActive );
		h.Add( RaceUiMirror.PassengerRunActive );
		h.Add( RaceUiMirror.SectorOrSplitTimes.Count );
		h.Add( ShowSplitFlash );
		h.Add( ShowFinished );
		h.Add( _finishedTotal );
		h.Add( _splitFlashTrialId );
		h.Add( _finishedTrialId );
		h.Add( RaceStartCountdown.IsActive );
		h.Add( (int)RaceStartCountdown.Mode );
		h.Add( CountdownTextUi );
		h.Add( CountdownStepProgressUi );
		return h.ToHashCode();
	}
}
