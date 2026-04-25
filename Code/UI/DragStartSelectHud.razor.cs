using System;
using Sandbox;

namespace Sandbox.UI;

[Title( "Drag start selector" )]
[Category( "UI" )]
public sealed partial class DragStartSelectHud : PanelComponent
{
	private static DragStartSelectHud _instance;

	public static bool IsOpen { get; private set; }

	private int _statsRevision = -1;
	private DragDistance _hoverDistance = DragDistance.OneQuarter;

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

		if ( IsOpen && PlayerStatsHttp.Revision != _statsRevision )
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
		_uiRev++;
	}

	private void RefreshRecords()
	{
		_statsRevision = PlayerStatsHttp.Revision;
		_uiRev++;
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
		var recordId = DragData.GetRecordId( distance );
		float? best = null;

		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.DragRecords?.TryGetValue( recordId, out var record ) != true || record is not { TotalSeconds: > 0f } )
				continue;

			if ( !best.HasValue || record.TotalSeconds < best.Value )
				best = record.TotalSeconds;
		}

		return best;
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
		hash.Add( _hoverDistance );
		return hash.ToHashCode();
	}
}
