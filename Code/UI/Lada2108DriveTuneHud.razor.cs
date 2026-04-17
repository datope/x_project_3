using System;
using System.Linq;
using Sandbox;
using Lada2108;
using Lada2108.Driving;

namespace Sandbox.UI;

[Title( "Lada 2108 Tune HUD" )]
[Category( "UI" )]
public sealed partial class Lada2108DriveTuneHud : PanelComponent
{
	[ConVar( "lada2108_tune_hud", Help = "1 = tune HUD open" )]
	public static int TuneHud { get; set; }

	[ConVar( "lada2108_tune_hud_tab", Help = "Active tab: 0=Suspension 1=Drivetrain 2=Exterior 3=Sound" )]
	public static int TuneHudTab { get; set; }

	public int ActiveTab { get; private set; }

	private int _prevTabForInit = -1;
	private bool _forcedMouse;

	// ─── Suspension sliders (two-way bound via :bind in razor) ───────────────
	public float SliderSpring      { get; set; } = Lada2108Tune.Wheel.SpringStiffness;
	public float SliderRebound     { get; set; } = Lada2108Tune.Wheel.ReboundStiffness;
	public float SliderCompression { get; set; } = Lada2108Tune.Wheel.CompressionStiffness;
	public float SliderRideHeight  { get; set; } = Lada2108Tune.Wheel.RestLengthMeters;
	public float SliderGrip        { get; set; } = Lada2108Tune.Wheel.GripMult;
	public float SliderPeakF       { get; set; } = Lada2108Tune.Wheel.PeakForwardFriction;
	public float SliderPeakS       { get; set; } = Lada2108Tune.Wheel.PeakSideFriction;

	private float _prevSpring, _prevRebound, _prevCompression;
	private float _prevRideHeight, _prevGrip, _prevPeakF, _prevPeakS;

	// ─── Helpers ─────────────────────────────────────────────────────────────

	private static bool OtherUiWantsMouse()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return false;
		if ( scene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;
		if ( scene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;
		return false;
	}

	public static Lada2108Chassis ResolveChassis()
	{
		var pl = Player.FindLocalPlayer();
		if ( pl is { IsValid: true } && pl.Controller.IsValid() )
		{
			for ( var go = pl.Controller.GameObject; go.IsValid(); go = go.Parent )
			{
				if ( go.Components.TryGet<Lada2108Vehicle>( out var v )
				     && v.Controller is Lada2108Chassis ch && ch.IsValid() )
					return ch;
			}
		}
		return Game.ActiveScene?.GetAllComponents<Lada2108Chassis>().FirstOrDefault();
	}

	// ─── Slider state ─────────────────────────────────────────────────────────

	private void PullFromChassis()
	{
		var c      = ResolveChassis();
		var hasTune = c is { IsValid: true } && c.WheelTuneAll is not null;
		var w      = hasTune ? c.WheelTuneAll : null;

		SliderSpring      = hasTune ? w.SpringStiffness      : Lada2108Tune.Wheel.SpringStiffness;
		SliderRebound     = hasTune ? w.ReboundStiffness     : Lada2108Tune.Wheel.ReboundStiffness;
		SliderCompression = hasTune ? w.CompressionStiffness : Lada2108Tune.Wheel.CompressionStiffness;
		SliderRideHeight  = hasTune ? w.RestLength           : Lada2108Tune.Wheel.RestLengthMeters;
		SliderGrip        = hasTune ? w.GripMult             : Lada2108Tune.Wheel.GripMult;
		SliderPeakF       = hasTune ? w.PeakForwardFriction  : Lada2108Tune.Wheel.PeakForwardFriction;
		SliderPeakS       = hasTune ? w.PeakSideFriction     : Lada2108Tune.Wheel.PeakSideFriction;

		StorePrev();
		StateHasChanged();
	}

	private void StorePrev()
	{
		_prevSpring      = SliderSpring;
		_prevRebound     = SliderRebound;
		_prevCompression = SliderCompression;
		_prevRideHeight  = SliderRideHeight;
		_prevGrip        = SliderGrip;
		_prevPeakF       = SliderPeakF;
		_prevPeakS       = SliderPeakS;
	}

	private bool SlidersChanged() =>
		MathF.Abs( SliderSpring      - _prevSpring )      > 0.1f   ||
		MathF.Abs( SliderRebound     - _prevRebound )     > 0.1f   ||
		MathF.Abs( SliderCompression - _prevCompression ) > 0.1f   ||
		MathF.Abs( SliderRideHeight  - _prevRideHeight )  > 0.0001f ||
		MathF.Abs( SliderGrip        - _prevGrip )        > 0.001f ||
		MathF.Abs( SliderPeakF       - _prevPeakF )       > 0.1f   ||
		MathF.Abs( SliderPeakS       - _prevPeakS )       > 0.1f;

	// ─── Public actions (called from Razor template) ──────────────────────────

	public void ApplyToVehicle()
	{
		var c = ResolveChassis();
		if ( c is not { IsValid: true } || c.IsProxy )
			return;

		c.WheelTuneAll ??= new Lada2108WheelTuneData();
		var w = c.WheelTuneAll;

		w.SpringStiffness      = SliderSpring;
		w.ReboundStiffness     = SliderRebound;
		w.CompressionStiffness = SliderCompression;
		w.RestLength           = SliderRideHeight;
		w.GripMult             = SliderGrip;
		w.PeakForwardFriction  = SliderPeakF;
		w.PeakSideFriction     = SliderPeakS;

		c.ApplyWheelTuneFromInspector();
		StorePrev();
	}

	public void ResetToDefaults()
	{
		SliderSpring      = Lada2108Tune.Wheel.SpringStiffness;
		SliderRebound     = Lada2108Tune.Wheel.ReboundStiffness;
		SliderCompression = Lada2108Tune.Wheel.CompressionStiffness;
		SliderRideHeight  = Lada2108Tune.Wheel.RestLengthMeters;
		SliderGrip        = Lada2108Tune.Wheel.GripMult;
		SliderPeakF       = Lada2108Tune.Wheel.PeakForwardFriction;
		SliderPeakS       = Lada2108Tune.Wheel.PeakSideFriction;
		StateHasChanged();
	}

	// ─── Lifecycle ────────────────────────────────────────────────────────────

	protected override void OnStart()
	{
		base.OnStart();
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _forcedMouse )
		{
			_forcedMouse = false;
			if ( !OtherUiWantsMouse() )
				Mouse.Visibility = MouseVisibility.Auto;
		}
		base.OnDestroy();
	}

	protected override void OnUpdate()
	{
		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		SetClass( "hide", hideHud );

		if ( TuneHud != 0 )
		{
			if ( TuneshopTuneSession.TimeSinceOpened > 0.1f && Input.Pressed( "TuneshopTune" ) && !OtherUiWantsMouse() )
				TuneHud = 0;

			var tab = Math.Clamp( TuneHudTab, 0, 3 );
			ActiveTab = tab;

			// Pull fresh values from chassis when first opening or returning to Suspension tab
			if ( _prevTabForInit != tab && tab == 0 )
				PullFromChassis();
			_prevTabForInit = tab;

			// Real-time apply for Suspension tab
			if ( tab == 0 && SlidersChanged() )
				ApplyToVehicle();

			if ( !_forcedMouse )
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_forcedMouse = true;
			}

			Panel.AcceptsFocus = true;
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left = 24f * Hud.Scale;
			Panel.Style.Top  = 112f * Hud.Scale;
			Panel.Style.ZIndex = 116;
		}
		else
		{
			if ( TuneshopTuneSession.IsActive )
				TuneshopTuneSession.End();

			if ( _forcedMouse )
			{
				_forcedMouse = false;
				if ( !OtherUiWantsMouse() )
					Mouse.Visibility = MouseVisibility.Auto;
			}

			_prevTabForInit = -1;
			Panel.AcceptsFocus = false;
		}
	}

	protected override int BuildHash() =>
		HashCode.Combine(
			TuneHud,
			ActiveTab,
			Player.FindLocalPlayer()?.WantsHideHud ?? false,
			(int)SliderSpring,
			(int)SliderRebound,
			(int)SliderCompression,
			HashCode.Combine(
				(int)(SliderRideHeight * 1000f),
				(int)(SliderGrip * 100f),
				(int)SliderPeakF,
				(int)SliderPeakS
			)
		);
}
