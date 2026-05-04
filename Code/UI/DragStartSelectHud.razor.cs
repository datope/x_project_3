using System;
using System.Collections.Generic;
using Sandbox;

namespace Sandbox.UI;

[Title( "Drag start selector" )]
[Category( "UI" )]
public sealed partial class DragStartSelectHud : PanelComponent
{
	private static DragStartSelectHud _instance;
	private const int LeaderboardPageSize = 15;

	public static bool IsOpen { get; private set; }

	private int _statsRevision = -1;
	private int _leaderboardRevision = -1;
	private DragDistance _hoverDistance = DragDistance.OneQuarter;
	private readonly HashSet<string> _requestedLeaderboardKeys = new( StringComparer.Ordinal );

	public static void Open()
	{
		if ( _instance is not { IsValid: true } || !Game.IsPlaying )
			return;

		IsOpen = true;
		_instance.RefreshRecords();
		Mouse.Visibility = MouseVisibility.Visible;
		_instance.Panel.AcceptsFocus = true;
		_instance._uiRev++;
	}

	private int _uiRev;

	protected override void OnStart()
	{
		_instance = this;
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _instance == this )
			_instance = null;

		if ( IsOpen )
			Close();
	}

	protected override void OnUpdate()
	{
		var scene = Game.ActiveScene;
		var canShow = IsOpen
			&& scene is { IsValid: true }
			&& DragSession.IsLocalPlayerInAnyStartZone( scene )
			&& !DragSession.IsActive
			&& !(Player.FindLocalPlayer()?.WantsHideHud ?? false);

		if ( IsOpen && !canShow )
			Close();

		if ( IsOpen && (PlayerStatsHttp.Revision != _statsRevision || LeaderboardsHttp.Revision != _leaderboardRevision) )
			RefreshRecords();

		Panel.AcceptsFocus = IsOpen;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0;
		Panel.Style.Top = 0;
		Panel.Style.Right = 0;
		Panel.Style.Bottom = 0;
		Panel.Style.ZIndex = 130;
		SetClass( "hide", !IsOpen );
	}

	private void SelectDistance( DragDistance distance )
	{
		var scene = Game.ActiveScene;
		if ( scene is not { IsValid: true } )
			return;

		if ( DragSession.TryStart( scene, distance ) )
			Close();
	}

	private void Close()
	{
		IsOpen = false;
		InputFocus.Clear();
		Mouse.Visibility = MouseVisibility.Auto;
		Panel.AcceptsFocus = false;
		_requestedLeaderboardKeys.Clear();
		_uiRev++;
	}

	private void RefreshRecords()
	{
		_statsRevision = PlayerStatsHttp.Revision;
		_leaderboardRevision = LeaderboardsHttp.Revision;
		EnsureLeaderboardPages();
		_uiRev++;
	}

	private void EnsureLeaderboardPages()
	{
		var localSteamId = GetLocalSteamId();
		if ( localSteamId == 0L )
			return;

		foreach ( var distance in DragData.AllDistances )
		{
			var recordId = DragData.GetRecordId( distance );
			var cacheKey = LeaderboardsHttp.MakeCacheKey( "drag", recordId, 0, LeaderboardPageSize, localSteamId );
			if ( _requestedLeaderboardKeys.Contains( cacheKey ) )
				continue;

			if ( LeaderboardsHttp.TryGetCachedPage( "drag", recordId, 0, LeaderboardPageSize, localSteamId, out _ ) )
				continue;

			_requestedLeaderboardKeys.Add( cacheKey );
			_ = LeaderboardsHttp.GetPageAsync( "drag", recordId, 0, LeaderboardPageSize, localSteamId );
		}
	}

	private string ButtonClass( DragDistance distance )
	{
		return _hoverDistance == distance ? "drag-distance-card is-hover" : "drag-distance-card";
	}

	private void SetHover( DragDistance distance )
	{
		_hoverDistance = distance;
		_uiRev++;
	}

	private string FormatSeconds( float seconds )
	{
		if ( seconds <= 0f || float.IsNaN( seconds ) )
			return "--:--.---";

		var m = (int)(seconds / 60f);
		var s = seconds - m * 60f;
		return $"{m:00}:{s:00.000}";
	}

	private float? GetPb( DragDistance distance )
	{
		var steamId = GetLocalSteamId();
		if ( steamId == 0L )
			return null;

		var recordId = DragData.GetRecordId( distance );
		return PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row )
		       && row?.DragRecords?.TryGetValue( recordId, out var record ) == true
		       && record is { TotalSeconds: > 0f }
			? record.TotalSeconds
			: null;
	}

	private float? GetWr( DragDistance distance )
	{
		var steamId = GetLocalSteamId();
		if ( steamId == 0L )
			return null;

		var recordId = DragData.GetRecordId( distance );
		return LeaderboardsHttp.TryGetCachedPage( "drag", recordId, 0, LeaderboardPageSize, steamId, out var page )
		       && page.Rows.Count > 0
		       && page.Rows[0].Value > 0d
			? (float)page.Rows[0].Value
			: null;
	}

	private static long GetLocalSteamId()
	{
		var player = Player.FindLocalPlayer();
		var data = player?.PlayerData;
		return data is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( data.SteamId )
			? data.SteamId
			: 0L;
	}

	protected override int BuildHash()
	{
		var hash = new HashCode();
		hash.Add( IsOpen );
		hash.Add( _uiRev );
		hash.Add( _statsRevision );
		hash.Add( _leaderboardRevision );
		hash.Add( _hoverDistance );
		return hash.ToHashCode();
	}
}
