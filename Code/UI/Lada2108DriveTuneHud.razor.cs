using System;
using System.Linq;
using Sandbox;
using Lada2108;
using Lada2108.Driving;

namespace Sandbox.UI;

/// <summary>
/// Дефолты подвески Lada 2107 New (из prefab WheelTuneAll).
/// </summary>
public static class Lada2107NewWheelDefaults
{
	public const float SpringStiffness      = 20000f;
	public const float ReboundStiffness     = 2200f;
	public const float CompressionStiffness = 2400f;
	public const float RestLengthMeters     = 0.6f;
	public const float GripMult             = 1f;
	public const float PeakForwardFriction  = 11000f;
	public const float PeakSideFriction     = 18000f;
	public const float TraceHubDropMeters   = 0.2f;
	public const float StiffnessOffset      = 1f;
	public const float RadiusMeters         = 0.35f;
	public const float WidthMeters          = 0.1f;
}

/// <summary>
/// Единое место: крайние значения и шаг слайдеров вкладки Suspension в tune HUD.
/// Дефолты машины — в <see cref="Lada2108Tune.Wheel" />.
/// </summary>
public static class Lada2108TuneHudSuspensionRanges
{
	public const float SpringMin = 5000f;
	public const float SpringMax = 50000f;
	public const float SpringStep = 100f;

	public const float ReboundMin = 400f;
	public const float ReboundMax = 8000f;
	public const float ReboundStep = 50f;

	public const float CompressionMin = 400f;
	public const float CompressionMax = 8000f;
	public const float CompressionStep = 50f;

	/// <summary>Rest length, meters (ray length at rest).</summary>
	public const float RideHeightMin = 0.10f;
	public const float RideHeightMax = 1f;
	public const float RideHeightStep = 0.01f;

	public const float GripMin = 0.30f;
	public const float GripMax = 3.00f;
	public const float GripStep = 0.05f;

	public const float PeakForwardMin = 2000f;
	public const float PeakForwardMax = 28000f;
	public const float PeakForwardStep = 500f;

	public const float PeakSideMin = 4000f;
	public const float PeakSideMax = 40000f;
	public const float PeakSideStep = 500f;

	/// <summary>TraceHubDropMeters — сдвиг старта луча вниз по кузову (м).</summary>
	public const float HubDropMin = 0f;
	public const float HubDropMax = 0.40f;
	public const float HubDropStep = 0.005f;

	/// <summary>Множитель к SpringStiffness (см. <see cref="Lada2108WheelTuneData.StiffnessOffset" /> Range).</summary>
	public const float StiffnessOffsetMin = 0.7f;
	public const float StiffnessOffsetMax = 1.3f;
	public const float StiffnessOffsetStep = 0.001f;

	public const float RadiusMin = 0.20f;
	public const float RadiusMax = 1f;
	public const float RadiusStep = 0.005f;

	public const float WidthMin = 0.04f;
	public const float WidthMax = 0.4f;
	public const float WidthStep = 0.005f;
}

[Title( "Lada 2108 Tune HUD" )]
[Category( "UI" )]
public sealed partial class Lada2108DriveTuneHud : PanelComponent
{
	public static int TuneHud { get; set; }

	public static int TuneHudTab { get; set; }

	public int ActiveTab { get; private set; }

	private int _prevTabForInit = -1;
	private bool _forcedMouse;

	/// <summary> After sliders stop moving (~1.5s), POST tune once to Railway. </summary>
	private bool _tuneDirtyForCloud;
	private TimeSince _sinceTuneSliderEdit;

	private Panel _slidersScrollPanel;
	private Panel _scrollRailPanel;
	private Panel _scrollThumbPanel;

	// ─── Suspension sliders (two-way bound via :bind in razor) ───────────────
	public float SliderSpring      { get; set; } = Lada2108Tune.Wheel.SpringStiffness;
	public float SliderRebound     { get; set; } = Lada2108Tune.Wheel.ReboundStiffness;
	public float SliderCompression { get; set; } = Lada2108Tune.Wheel.CompressionStiffness;
	public float SliderRideHeight  { get; set; } = Lada2108Tune.Wheel.RestLengthMeters;
	public float SliderGrip        { get; set; } = Lada2108Tune.Wheel.GripMult;
	public float SliderPeakF       { get; set; } = Lada2108Tune.Wheel.PeakForwardFriction;
	public float SliderPeakS       { get; set; } = Lada2108Tune.Wheel.PeakSideFriction;
	public float SliderHubDrop     { get; set; } = Lada2108Tune.Wheel.TraceHubDropMeters;
	public float SliderStiffnessOffset { get; set; } = Lada2108Tune.Wheel.StiffnessOffset;
	public float SliderRadius      { get; set; } = Lada2108Tune.Wheel.RadiusMeters;
	public float SliderWidth       { get; set; } = Lada2108Tune.Wheel.WidthMeters;

	private float _prevSpring, _prevRebound, _prevCompression;
	private float _prevRideHeight, _prevGrip, _prevPeakF, _prevPeakS;
	private float _prevHubDrop, _prevStiffnessOffset, _prevRadius, _prevWidth;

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

	private static float ScrollContentHeight( Panel scroll )
	{
		// Возвращаем метод к работе чисто в Screen-пикселях
		var view = scroll.Box.Rect.Height;
		var fromEngine = scroll.ScrollSize.y;
		if ( fromEngine > view + 2f )
			return fromEngine;
			
		var sum = 0f;
		foreach ( var c in scroll.Children )
		{
			if ( c.IsValid() )
				sum += c.Box.Rect.Height;
		}
		return Math.Max( fromEngine, sum );
	}

	private void UpdateScrollbarThumb()
	{
		if ( _slidersScrollPanel is not { IsValid: true } || _scrollRailPanel is not { IsValid: true } || _scrollThumbPanel is not { IsValid: true } )
			return;

		// 1. Считаем математику и проценты в ЕДИНОЙ системе - Screen Pixels
		var viewH = _slidersScrollPanel.Box.Rect.Height;
		var contentH = ScrollContentHeight( _slidersScrollPanel );
		var maxScroll = Math.Max( 0f, contentH - viewH );
		var trackH = _scrollRailPanel.Box.Rect.Height;

		if ( maxScroll <= 0.5f || trackH <= 2f )
		{
			_scrollRailPanel.Style.Opacity = 0f;
			_scrollThumbPanel.Style.Display = DisplayMode.None;
			return;
		}

		_scrollRailPanel.Style.Opacity = 1f;
		_scrollThumbPanel.Style.Display = DisplayMode.Flex;

		var scrollY = _slidersScrollPanel.ScrollOffset.y;
		if ( scrollY < 0f )
			scrollY = -scrollY;

		// Соотношения (проценты) от масштаба не зависят!
		var t = maxScroll > 0.001f ? Math.Clamp( scrollY / maxScroll, 0f, 1f ) : 0f;
		var viewRatio = viewH / Math.Max( contentH, viewH + 0.01f );

		// 2. И только теперь конвертируем размер рельсы в Layout-пиксели для CSS
		var scale = _slidersScrollPanel.ScaleFromScreen;
		var trackH_layout = trackH * scale;

		// 3. Вычисляем размеры и позицию бегунка для CSS (Layout-пиксели)
		var rawThumb_layout = trackH_layout * viewRatio;
		var thumbH_layout = Math.Min( trackH_layout, Math.Max( 8f, rawThumb_layout ) );
		var thumbMax_layout = Math.Max( 0f, trackH_layout - thumbH_layout );

		_scrollThumbPanel.Style.Position = PositionMode.Absolute;
		_scrollThumbPanel.Style.Left = 0;
		_scrollThumbPanel.Style.Right = 0;
		_scrollThumbPanel.Style.Top = t * thumbMax_layout; // Бегунок будет ходить ИДЕАЛЬНО от 0 до конца
		_scrollThumbPanel.Style.Height = thumbH_layout;
	}

	void OnScrollRailMouseDown( PanelEvent e )
	{
		if ( e is not MousePanelEvent me )
			return;

		if ( _slidersScrollPanel is not { IsValid: true } || _scrollRailPanel is not { IsValid: true } )
			return;

		var viewH = _slidersScrollPanel.Box.Rect.Height;
		var contentH = ScrollContentHeight( _slidersScrollPanel );
		var maxScroll = Math.Max( 0f, contentH - viewH );
		var railH = _scrollRailPanel.Box.Rect.Height;

		if ( maxScroll <= 0.01f || railH <= 1f )
			return;

		// me.LocalPosition.y тоже отдается в Screen Pixels, поэтому пропорция будет точной
		var fraction = Math.Clamp( me.LocalPosition.y / railH, 0f, 1f );
		
		var off = _slidersScrollPanel.ScrollOffset;
		_slidersScrollPanel.ScrollOffset = new Vector2( off.x, fraction * maxScroll );
	}

	/// <summary>Только машина, в которой сидит локальный игрок (без произвольного шасси со сцены).</summary>
	public static Lada2108Chassis ResolveChassisFromLocalDriver()
	{
		var pl = Player.FindLocalPlayer();
		if ( pl is not { IsValid: true } || !pl.Controller.IsValid() )
			return null;
		for ( var go = pl.Controller.GameObject; go.IsValid(); go = go.Parent )
		{
			if ( go.Components.TryGet<Lada2108Vehicle>( out var v )
			     && v.Controller is Lada2108Chassis ch && ch.IsValid() )
				return ch;
		}

		return null;
	}

	public static Lada2108Chassis ResolveChassis()
	{
		var fromDriver = ResolveChassisFromLocalDriver();
		if ( fromDriver is not null )
			return fromDriver;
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
		SliderHubDrop     = hasTune ? w.TraceHubDropMeters   : Lada2108Tune.Wheel.TraceHubDropMeters;
		SliderStiffnessOffset = hasTune ? w.StiffnessOffset  : Lada2108Tune.Wheel.StiffnessOffset;
		SliderRadius      = hasTune ? w.Radius               : Lada2108Tune.Wheel.RadiusMeters;
		SliderWidth       = hasTune ? w.Width                : Lada2108Tune.Wheel.WidthMeters;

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
		_prevHubDrop     = SliderHubDrop;
		_prevStiffnessOffset = SliderStiffnessOffset;
		_prevRadius      = SliderRadius;
		_prevWidth       = SliderWidth;
	}

	private bool SlidersChanged() =>
		MathF.Abs( SliderSpring      - _prevSpring )      > 0.1f   ||
		MathF.Abs( SliderRebound     - _prevRebound )     > 0.1f   ||
		MathF.Abs( SliderCompression - _prevCompression ) > 0.1f   ||
		MathF.Abs( SliderRideHeight  - _prevRideHeight )  > 0.0001f ||
		MathF.Abs( SliderGrip        - _prevGrip )        > 0.001f ||
		MathF.Abs( SliderPeakF       - _prevPeakF )       > 0.1f   ||
		MathF.Abs( SliderPeakS       - _prevPeakS )       > 0.1f   ||
		MathF.Abs( SliderHubDrop     - _prevHubDrop )     > 0.0001f ||
		MathF.Abs( SliderStiffnessOffset - _prevStiffnessOffset ) > 0.0001f ||
		MathF.Abs( SliderRadius      - _prevRadius )      > 0.0001f ||
		MathF.Abs( SliderWidth       - _prevWidth )       > 0.0001f;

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
		w.TraceHubDropMeters   = SliderHubDrop;
		w.StiffnessOffset      = SliderStiffnessOffset;
		w.Radius               = SliderRadius;
		w.Width                = SliderWidth;

		c.ApplyWheelTuneFromInspector();
		StorePrev();
	}

	public void ResetToDefaults()
	{
		SliderSpring          = Lada2107NewWheelDefaults.SpringStiffness;
		SliderRebound         = Lada2107NewWheelDefaults.ReboundStiffness;
		SliderCompression     = Lada2107NewWheelDefaults.CompressionStiffness;
		SliderRideHeight      = Lada2107NewWheelDefaults.RestLengthMeters;
		SliderGrip            = Lada2107NewWheelDefaults.GripMult;
		SliderPeakF           = Lada2107NewWheelDefaults.PeakForwardFriction;
		SliderPeakS           = Lada2107NewWheelDefaults.PeakSideFriction;
		SliderHubDrop         = Lada2107NewWheelDefaults.TraceHubDropMeters;
		SliderStiffnessOffset = Lada2107NewWheelDefaults.StiffnessOffset;
		SliderRadius          = Lada2107NewWheelDefaults.RadiusMeters;
		SliderWidth           = Lada2107NewWheelDefaults.WidthMeters;
		ApplyToVehicle();
		var ch = ResolveChassis();
		if ( ch is { IsValid: true } )
			TryPushVehicleTuneToCloud( ch );
		_tuneDirtyForCloud = false;
		StateHasChanged();
	}

	/// <summary> Owner client → Railway: save <see cref="Lada2108WheelTuneData"/> for this car. </summary>
	private static void TryPushVehicleTuneToCloud( Lada2108Chassis chassis )
	{
		if ( chassis is not { IsValid: true } || chassis.IsProxy )
			return;
		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd )
			return;
		if ( !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		if ( !chassis.Components.TryGet<Lada2108Vehicle>( out var v ) || !v.IsValid() )
			return;
		chassis.WheelTuneAll ??= new Lada2108WheelTuneData();
		var dto = VehicleWheelTuneCloudApply.FromWheelData( chassis.WheelTuneAll );
		var vid = VehicleCloudId.Resolve( v.GameObject );
		_ = PlayerVehicleCloudSync.PushVehicleTuneAsync( pd.SteamId, vid, dto );
	}

	public void ApplyAndClose()
	{
		ApplyToVehicle();
		var ch = ResolveChassis();
		if ( ch is { IsValid: true } )
			TryPushVehicleTuneToCloud( ch );
		_tuneDirtyForCloud = false;
		TuneHud = 0;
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
			// Нет плеера / перезаход — гасим (ConVar переживает сессию).
			if ( Player.FindLocalPlayer() is not { IsValid: true } )
				TuneHud = 0;
			// Взрыв или пропажа машины в тюн-зоне.
			else if ( TuneshopTuneSession.IsActive && TuneshopTuneSession.ActiveVehicle is not { IsValid: true } )
				TuneHud = 0;
			// Взрыв / пропажа машины в бою: игрок больше не в иерархии Лады (в тюншопе сессия выше сохраняет HUD).
			else if ( !TuneshopTuneSession.IsActive && ResolveChassisFromLocalDriver() is null )
				TuneHud = 0;

			if ( TuneHud != 0 )
			{
				if ( TuneshopTuneSession.TimeSinceOpened > 0.1f && Input.Pressed( "TuneshopTune" ) && !OtherUiWantsMouse() )
					TuneHud = 0;

				if ( TuneHud != 0 )
				{
					var tab = Math.Clamp( TuneHudTab, 0, 3 );
					ActiveTab = tab;

					// Pull fresh values from chassis when first opening or returning to Suspension tab
					if ( _prevTabForInit != tab && tab == 0 )
						PullFromChassis();
					_prevTabForInit = tab;

					// Real-time apply for Suspension tab
					if ( tab == 0 && SlidersChanged() )
					{
						ApplyToVehicle();
						_tuneDirtyForCloud   = true;
						_sinceTuneSliderEdit = 0;
					}

					// Cloud: debounced save (avoid POST every frame while dragging sliders)
					if ( tab == 0 && _tuneDirtyForCloud && _sinceTuneSliderEdit > 1.5f )
					{
						var ch = ResolveChassis();
						if ( ch is { IsValid: true } )
							TryPushVehicleTuneToCloud( ch );
						_tuneDirtyForCloud = false;
					}

					if ( !_forcedMouse )
					{
						Mouse.Visibility = MouseVisibility.Visible;
						_forcedMouse = true;
						InputFocus.Clear();
					}

					// Только мышь: не забираем клавиатурный фокус — иначе блокируется ввод в игру.
					Panel.AcceptsFocus = false;
					Panel.Style.Position = PositionMode.Absolute;
					Panel.Style.Left = 24f * Hud.Scale;
					Panel.Style.Top  = 112f * Hud.Scale;
					Panel.Style.ZIndex = 116;

					if ( tab == 0 )
						UpdateScrollbarThumb();
				}
			}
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
				(int)SliderPeakS,
				(int)(SliderHubDrop * 10000f),
				(int)(SliderStiffnessOffset * 1000f),
				(int)(SliderRadius * 1000f),
				(int)(SliderWidth * 1000f)
			)
		);
}
