using System;
using Sandbox;
using Lada2108.Driving;

namespace Sandbox.UI;

[Title( "Dragy HUD" )]
[Category( "UI" )]
public sealed partial class DragyHud : PanelComponent
{
	// ─── Static toggle (survives frame boundaries) ────────────────────────────
	public static bool IsOpen { get; private set; }

	// ─── Session state ────────────────────────────────────────────────────────
	private bool  _hasSession;
	private float _sessionStart;    // Time.Now when session began
	private float _currentElapsed;  // frozen when stopped, counts while running
	private bool  _wasAtRest = true;
	private bool  _isStopped;
	private float _stopTimer;       // seconds since speed dropped to 0

	// ─── Milestones ───────────────────────────────────────────────────────────
	private static readonly float[] MilestoneKmh = { 60f, 100f, 200f, 300f };
	private readonly bool[]  _milestoneReached   = new bool[4];
	private readonly float[] _milestoneTime      = new float[4];

	// ─── Display helpers ──────────────────────────────────────────────────────
	private string MainTimeDisplay =>
		_hasSession ? FormatTime( _currentElapsed ) : "--";

	private bool HasAnyMilestone =>
		_milestoneReached[0] || _milestoneReached[1] || _milestoneReached[2] || _milestoneReached[3];

	private static string FormatTime( float s ) => $"{s:0.00}s";

	// ─── Session control ──────────────────────────────────────────────────────
	private void StartSession()
	{
		_hasSession     = true;
		_sessionStart   = Time.Now;
		_currentElapsed = 0f;
		_isStopped      = false;
		_stopTimer      = 0f;
		for ( int i = 0; i < 4; i++ )
		{
			_milestoneReached[i] = false;
			_milestoneTime[i]    = 0f;
		}
	}

	private void ResetSession()
	{
		_hasSession     = false;
		_currentElapsed = 0f;
		_isStopped      = false;
		_stopTimer      = 0f;
		for ( int i = 0; i < 4; i++ )
		{
			_milestoneReached[i] = false;
			_milestoneTime[i]    = 0f;
		}
	}

	// ─── Lifecycle ────────────────────────────────────────────────────────────
	protected override void OnStart()
	{
		Panel.AcceptsFocus = false;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;

		// Position: top-right corner, scaled properly
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Right    = 24f * Hud.Scale;
		Panel.Style.Top      = 24f * Hud.Scale;
		Panel.Style.ZIndex   = 110;

		// Hide with HUD
		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		SetClass( "hide", hideHud );

		// Close (and wipe session) the moment player leaves the seat
		var inSeat = Player.IsLocalPlayerInSeat();
		if ( !inSeat && IsOpen )
		{
			IsOpen = false;
			ResetSession();
		}

		// ─── Speed ──────────────────────────────────────────────────────────
		var chassis  = Lada2108DriveTuneHud.ResolveChassis();
		float speedKmh = chassis is { IsValid: true }
			? MathX.InchToMeter( chassis.TotalSpeed ) * 3.6f
			: 0f;

		// Toggle on "0" — only while in seat.
		// When opening while already moving, require a full stop before tracking starts.
		if ( inSeat && Input.Keyboard.Pressed( "0" ) )
		{
			IsOpen = !IsOpen;
			if ( IsOpen )
				_wasAtRest = speedKmh < 2f;
		}

		if ( !IsOpen )
			return;

		// ─── State machine ──────────────────────────────────────────────────
		if ( _hasSession )
		{
			// Timer always counts from session start — never freezes mid-run
			_currentElapsed = Time.Now - _sessionStart;

			// Milestone capture
			for ( int i = 0; i < 4; i++ )
			{
				if ( !_milestoneReached[i] && speedKmh >= MilestoneKmh[i] )
				{
					_milestoneReached[i] = true;
					_milestoneTime[i]    = _currentElapsed;
				}
			}

			// Stop detection → 3-second reset countdown
			if ( speedKmh < 2f )
			{
				if ( !_isStopped )
				{
					_isStopped = true;
					_stopTimer = 0f;
				}
				_stopTimer += Time.Delta;
				if ( _stopTimer >= 3f )
					ResetSession();
			}
			else
			{
				_isStopped = false;
				_stopTimer = 0f;
			}
		}
		else
		{
			// Wait for departure from rest
			if ( speedKmh < 2f )
				_wasAtRest = true;
			else if ( _wasAtRest && speedKmh > 5f )
			{
				StartSession();
				_wasAtRest = false;
			}
		}
	}

	protected override int BuildHash() => HashCode.Combine(
		IsOpen,
		_hasSession,
		(int)(_currentElapsed * 30f),   // 30 updates/s — smooth centisecond display
		_milestoneReached[0], _milestoneReached[1],
		_milestoneReached[2], _milestoneReached[3]
	);
}
