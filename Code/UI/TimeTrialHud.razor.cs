using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Sandbox.UI;

[Title( "Time trial HUD" )]
[Category( "UI" )]
public sealed partial class TimeTrialHud : PanelComponent
{
	private static TimeTrialHud _instance;

	public sealed class LbRow
	{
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

	public static void NotifyStateChanged()
	{
		if ( _instance is { IsValid: true } )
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

	public static void NotifyFinished( float totalSeconds, IReadOnlyList<float> sectorTimes, string trialId )
	{
		if ( _instance is not { IsValid: true } )
			return;
		_instance._finishedTrialId = string.IsNullOrEmpty( trialId ) ? TimeTrial1Data.TrialId : trialId;
		_instance._finished = true;
		_instance._finishDisplayUntil = (float)Time.Now + 12f;
		_instance._finishedSectors = new List<float>( sectorTimes );
		_instance._finishedTotal = totalSeconds;

		_instance.RefreshRecords();

		var pbTot = _instance._pb?.TotalSeconds ?? float.MaxValue;
		var wrTot = _instance._wr?.TotalSeconds ?? float.MaxValue;
		_instance._finishIsNewPb = totalSeconds < pbTot;
		_instance._finishIsNewWr = totalSeconds < wrTot;

		_instance.RebuildFinishLeaderboard( totalSeconds );
		_instance._uiRev++;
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

	public int TotalSectors
	{
		get
		{
			if ( TimeTrial1Session.IsActive ) return TimeTrial1Data.CheckpointWorldPositions.Count;
			if ( TimeTrial2Session.IsActive ) return TimeTrial2Data.CheckpointWorldPositions.Count;
			if ( TimeTrial3Session.IsActive ) return TimeTrial3Data.CheckpointWorldPositions.Count;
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
			if ( TimeTrial3Session.IsActive || (ShowFinished && _finishedTrialId == TimeTrial3Data.TrialId) || (ShowSplitFlash && _splitFlashTrialId == TimeTrial3Data.TrialId) )
				return "City time trial";
			if ( TimeTrial2Session.IsActive || (ShowFinished && _finishedTrialId == TimeTrial2Data.TrialId) || (ShowSplitFlash && _splitFlashTrialId == TimeTrial2Data.TrialId) )
				return "Circuit time trial";
			return "Parking uphill time trial";
		}
	}

	public IReadOnlyList<LbRow> FinishLeaderboard => _finishLbRows;

	public bool ShowStartCountdown =>
		RaceStartCountdown.IsActive
		&& RaceStartCountdown.Mode is RaceStartCountdown.CountdownMode.TimeTrial1
			or RaceStartCountdown.CountdownMode.TimeTrial2
			or RaceStartCountdown.CountdownMode.TimeTrial3;

	public string StartCountdownTitle => RaceStartCountdown.Mode switch
	{
		RaceStartCountdown.CountdownMode.TimeTrial3 => "City time trial",
		RaceStartCountdown.CountdownMode.TimeTrial2 => "Circuit time trial",
		_ => "Parking uphill time trial"
	};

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
			RebuildFinishLeaderboard( _finishedTotal );

		if ( _finished && (float)Time.Now >= _finishDisplayUntil )
			_finished = false;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		var show = (TimeTrial1Session.IsActive || TimeTrial2Session.IsActive || TimeTrial3Session.IsActive || ShowSplitFlash || ShowFinished) && !hideHud;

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
		var localSteamId = GetLocalSteamId();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.TimeTrialRecords?.TryGetValue( trialId, out var tt ) == true
				&& tt is { TotalSeconds: > 0f } )
			{
				if ( kv.Key == localSteamId )
					_pb = tt;

				if ( _wr == null || tt.TotalSeconds < _wr.TotalSeconds )
					_wr = tt;
			}
		}
	}

	private string SelectRecordsTrialId()
	{
		if ( TimeTrial1Session.IsActive ) return TimeTrial1Data.TrialId;
		if ( TimeTrial2Session.IsActive ) return TimeTrial2Data.TrialId;
		if ( TimeTrial3Session.IsActive ) return TimeTrial3Data.TrialId;
		if ( _finished && !string.IsNullOrEmpty( _finishedTrialId ) ) return _finishedTrialId;
		if ( ShowSplitFlash && !string.IsNullOrEmpty( _splitFlashTrialId ) ) return _splitFlashTrialId;
		return TimeTrial1Data.TrialId;
	}

	private void RebuildFinishLeaderboard( float myTotal )
	{
		_nameRevision = SteamPersonaCache.Revision;
		var localSteamId = GetLocalSteamId();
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

	private static long GetLocalSteamId()
	{
		var pl = Player.FindLocalPlayer();
		var pd = pl?.PlayerData;
		return pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId )
			? pd.SteamId
			: 0L;
	}

	protected override int BuildHash()
	{
		var h = new HashCode();
		h.Add( _uiRev );
		h.Add( TimeTrial1Session.IsActive );
		h.Add( TimeTrial1Session.ElapsedSeconds );
		h.Add( TimeTrial1Session.ProgressCompleted );
		h.Add( TimeTrial1Session.SectorTimes.Count );
		h.Add( TimeTrial2Session.IsActive );
		h.Add( TimeTrial2Session.ElapsedSeconds );
		h.Add( TimeTrial2Session.ProgressCompleted );
		h.Add( TimeTrial2Session.SectorTimes.Count );
		h.Add( TimeTrial3Session.IsActive );
		h.Add( TimeTrial3Session.ElapsedSeconds );
		h.Add( TimeTrial3Session.ProgressCompleted );
		h.Add( TimeTrial3Session.SectorTimes.Count );
		h.Add( ShowSplitFlash );
		h.Add( ShowFinished );
		h.Add( _finishedTotal );
		h.Add( _splitFlashTrialId );
		h.Add( _finishedTrialId );
		h.Add( RaceStartCountdown.IsActive );
		h.Add( (int)RaceStartCountdown.Mode );
		h.Add( RaceStartCountdown.CountdownText );
		h.Add( RaceStartCountdown.CountdownStepProgress );
		return h.ToHashCode();
	}
}
