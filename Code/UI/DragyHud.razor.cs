using System;
using VeloxNeo;
using VeloxNeo.Driving;
using Sandbox;

namespace Sandbox.UI;

[Title( "Dragy HUD" )]
[Category( "UI" )]
public sealed partial class DragyHud : PanelComponent
{
	// в”Ђв”Ђв”Ђ Static toggle (survives frame boundaries) в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
	public static bool IsOpen { get; private set; }

	// в”Ђв”Ђв”Ђ Session state в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
	private bool  _hasSession;
	private float _sessionStart;    // Time.Now when session began
	private float _currentElapsed;  // frozen when stopped, counts while running
	private bool  _wasAtRest = true;
	private bool  _isStopped;
	private float _stopTimer;       // seconds since speed dropped to 0

	// в”Ђв”Ђв”Ђ Milestones в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
	private static readonly float[] MilestoneKmh = { 60f, 100f, 200f, 300f, 400f, 500f };
	private readonly bool[]  _milestoneReached   = new bool[6];
	private readonly float[] _milestoneTime      = new float[6];

	// в”Ђв”Ђв”Ђ Display helpers в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
	private string MainTimeDisplay =>
		_hasSession ? FormatTime( _currentElapsed ) : "--";

	private bool HasAnyMilestone =>
		_milestoneReached[0] || _milestoneReached[1] || _milestoneReached[2] ||
		_milestoneReached[3] || _milestoneReached[4] || _milestoneReached[5];

	private static string FormatTime( float s ) => $"{s:0.00}s";

	private static void TryPushDragyPbIfImproved( VeloxNeoChassis chassis, int milestoneIndex, float timeSec )
	{
		if ( chassis is not { IsValid: true } || chassis.IsProxy )
			return;
		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd )
			return;
		if ( !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		if ( !chassis.Components.TryGet<VeloxNeoVehicle>( out var v ) || !v.IsValid() )
			return;

		var vid = VehicleCloudId.Resolve( v.GameObject );
		float? prevBest = null;
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row )
		     && row?.VehicleDragy is { } dmap
		     && dmap.TryGetValue( vid, out var prevDto )
		     && prevDto is not null )
			prevBest = GetDragyMetric( prevDto, milestoneIndex );

		if ( prevBest.HasValue && timeSec >= prevBest.Value - 0.0001f )
			return;

		var patch = new VehicleDragyCloudDto();
		SetDragyMetric( patch, milestoneIndex, timeSec );
		_ = PlayerVehicleCloudSync.PushVehicleDragyAsync( pd.SteamId, vid, patch );
	}

	private static float? GetDragyMetric( VehicleDragyCloudDto d, int i ) =>
		i switch
		{
			0 => d.Zero60,
			1 => d.Zero100,
			2 => d.Zero200,
			3 => d.Zero300,
			4 => d.Zero400,
			5 => d.Zero500,
			_ => null
		};

	private static void SetDragyMetric( VehicleDragyCloudDto d, int i, float t )
	{
		switch ( i )
		{
			case 0: d.Zero60 = t; break;
			case 1: d.Zero100 = t; break;
			case 2: d.Zero200 = t; break;
			case 3: d.Zero300 = t; break;
			case 4: d.Zero400 = t; break;
			case 5: d.Zero500 = t; break;
		}
	}

	// в”Ђв”Ђв”Ђ Session control в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
	private void StartSession()
	{
		_hasSession     = true;
		_sessionStart   = Time.Now;
		_currentElapsed = 0f;
		_isStopped      = false;
		_stopTimer      = 0f;
		for ( int i = 0; i < MilestoneKmh.Length; i++ )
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
		_wasAtRest      = false;
		for ( int i = 0; i < MilestoneKmh.Length; i++ )
		{
			_milestoneReached[i] = false;
			_milestoneTime[i]    = 0f;
		}
	}

	// в”Ђв”Ђв”Ђ Lifecycle в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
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

		// в”Ђв”Ђв”Ђ Speed в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
		var chassis  = VeloxNeoDriveTuneHud.ResolveChassis();
		float speedKmh = chassis is { IsValid: true }
			? MathX.InchToMeter( chassis.TotalSpeed ) * 3.6f
			: 0f;

		// Toggle on "0" вЂ” only while in seat.
		// When opening while already moving, require a full stop before tracking starts.
		if ( inSeat && Input.Keyboard.Pressed( "0" ) )
		{
			IsOpen = !IsOpen;
			if ( IsOpen )
				_wasAtRest = speedKmh < 2f;
		}

		if ( !IsOpen )
			return;

		// в”Ђв”Ђв”Ђ State machine в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ
		if ( _hasSession )
		{
			// Timer always counts from session start вЂ” never freezes mid-run
			_currentElapsed = Time.Now - _sessionStart;

			// Milestone capture + cloud PB (POST only when split improves)
			for ( int i = 0; i < MilestoneKmh.Length; i++ )
			{
				if ( !_milestoneReached[i] && speedKmh >= MilestoneKmh[i] )
				{
					_milestoneReached[i] = true;
					_milestoneTime[i]    = _currentElapsed;
					TryPushDragyPbIfImproved( chassis, i, _currentElapsed );
				}
			}

			if ( _currentElapsed >= 180f )
			{
				ResetSession();
				return;
			}

			// Stop detection в†’ 3-second reset countdown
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
		(int)(_currentElapsed * 30f),   // 30 updates/s вЂ” smooth centisecond display
		HashCode.Combine(
			_milestoneReached[0],
			_milestoneReached[1],
			_milestoneReached[2],
			_milestoneReached[3],
			_milestoneReached[4],
			_milestoneReached[5]
		)
	);
}
