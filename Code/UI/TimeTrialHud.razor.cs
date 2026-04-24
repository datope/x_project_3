using System;
using System.Collections.Generic;
using Sandbox;

namespace Sandbox.UI;

[Title( "Time trial HUD" )]
[Category( "UI" )]
public sealed partial class TimeTrialHud : PanelComponent
{
	private static TimeTrialHud _instance;

	private bool _finished;
	private float _finishDisplayUntil;
	private float _splitFlashUntil;
	private int _lastSplitCp;
	/// <summary> Кумулятивное время от старта к моменту отсечки. </summary>
	private float _lastSplitCumulative;
	private List<float> _finishedSectors = new();

	public static void NotifyStateChanged()
	{
		if ( _instance is { IsValid: true } )
			_instance._uiRev++;
	}

	public static void NotifySplit( int checkpoint1Based, float elapsedFromStart )
	{
		if ( _instance is not { IsValid: true } )
			return;
		_instance._lastSplitCp = checkpoint1Based;
		_instance._lastSplitCumulative = elapsedFromStart;
		_instance._splitFlashUntil = (float)Time.Now + 2.4f;
		_instance._uiRev++;
	}

	public static void NotifyFinished( float totalSeconds, IReadOnlyList<float> sectorTimes )
	{
		if ( _instance is not { IsValid: true } )
			return;
		_instance._finished = true;
		_instance._finishDisplayUntil = (float)Time.Now + 12f;
		_instance._finishedSectors = new List<float>( sectorTimes );
		_instance._finishedTotal = totalSeconds;
		_instance._uiRev++;
	}

	private int _uiRev;

	private float _finishedTotal;

	public bool ShowSplitFlash => (float)Time.Now < _splitFlashUntil;
	public bool ShowFinished => _finished && (float)Time.Now < _finishDisplayUntil;
	public float FinishedTotal => _finishedTotal;
	public IReadOnlyList<float> FinishedSectors => _finishedSectors;
	public int LastSplitCheckpoint => _lastSplitCp;
	public float LastSplitCumulative => _lastSplitCumulative;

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
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = null;
		Panel.Style.Right = 24f * Hud.Scale;
		Panel.Style.Top = 24f * Hud.Scale;
		Panel.Style.ZIndex = 114;

		if ( _finished && (float)Time.Now >= _finishDisplayUntil )
			_finished = false;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		var show = (TimeTrial1Session.IsActive || ShowSplitFlash || ShowFinished) && !hideHud;
		SetClass( "hide", !show );
	}

	protected override int BuildHash() => HashCode.Combine(
		_uiRev,
		TimeTrial1Session.IsActive,
		TimeTrial1Session.ElapsedSeconds,
		TimeTrial1Session.ProgressCompleted,
		TimeTrial1Session.SectorTimes.Count,
		ShowSplitFlash,
		ShowFinished,
		_finishedTotal );
}
