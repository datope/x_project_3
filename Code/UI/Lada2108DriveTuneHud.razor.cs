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

public static class Lada2108TuneHudPowertrainRanges
{
	// Engine
	public const float MaxPowerKwMin = 50f;
	public const float MaxPowerKwMax = 1500f;
	public const float MaxPowerKwStep = 10f;

	public const float RevLimiterRpmMin = 3000f;
	public const float RevLimiterRpmMax = 12000f;
	public const float RevLimiterRpmStep = 100f;

	public const float EngineInertiaMin = 0.05f;
	public const float EngineInertiaMax = 1.0f;
	public const float EngineInertiaStep = 0.01f;

	public const float EngineLossPercentMin = 0.05f;
	public const float EngineLossPercentMax = 1.0f;
	public const float EngineLossPercentStep = 0.05f;

	public const float IdleRpmMin = 500f;
	public const float IdleRpmMax = 3000f;
	public const float IdleRpmStep = 50f;

	// Transmission
	public const float FinalGearRatioMin = 2.0f;
	public const float FinalGearRatioMax = 6.0f;
	public const float FinalGearRatioStep = 0.1f;

	public const float ShiftDurationMin = 0.05f;
	public const float ShiftDurationMax = 1.0f;
	public const float ShiftDurationStep = 0.05f;

	public const float UpshiftRpmMin = 2000f;
	public const float UpshiftRpmMax = 11000f;
	public const float UpshiftRpmStep = 100f;

	public const float DownshiftRpmMin = 1000f;
	public const float DownshiftRpmMax = 10000f;
	public const float DownshiftRpmStep = 100f;

	// Clutch
	public const float EngagementRpmMin = 800f;
	public const float EngagementRpmMax = 8000f;
	public const float EngagementRpmStep = 100f;

	public const float EngagementRangeMin = 50f;
	public const float EngagementRangeMax = 2000f;
	public const float EngagementRangeStep = 50f;

	public const float ThrottleEngagementOffsetRpmMin = 0f;
	public const float ThrottleEngagementOffsetRpmMax = 3000f;
	public const float ThrottleEngagementOffsetRpmStep = 100f;

	public const float CreepTorqueNmMin = 0f;
	public const float CreepTorqueNmMax = 200f;
	public const float CreepTorqueNmStep = 5f;

	// Aerodynamics
	public const float FrontalCdMin = 0.1f;
	public const float FrontalCdMax = 1.0f;
	public const float FrontalCdStep = 0.01f;

	public const float SideCdMin = 0.5f;
	public const float SideCdMax = 2.0f;
	public const float SideCdStep = 0.01f;

	public const float MaxDownforceSpeedMin = 10f;
	public const float MaxDownforceSpeedMax = 150f;
	public const float MaxDownforceSpeedStep = 1f;
}

[Title( "Lada 2108 Tune HUD" )]
[Category( "UI" )]
public sealed partial class Lada2108DriveTuneHud : PanelComponent
{
	public static int TuneHud { get; set; }

	public static int TuneHudTab { get; set; }

	private const int PresetSlotLimit = 10;
	private const int PresetModeNone = 0;
	private const int PresetModeSave = 1;
	private const int PresetModeLoad = 2;

	public int ActiveTab { get; private set; }

	private int _prevTabForInit = -1;
	private bool _forcedMouse;

	/// <summary> After sliders stop moving (~1.5s), POST tune once to Railway. </summary>
	private bool _tuneDirtyForCloud;
	private TimeSince _sinceTuneSliderEdit;

	private Panel _slidersScrollPanel;
	private Panel _scrollRailPanel;
	private Panel _scrollThumbPanel;

	private int _presetMode;
	private bool _presetLoadDropdownOpen;
	private bool _presetSlotsSynced;
	private string _presetNameDraft = "";
	private readonly string[] _presetSlotNames = new string[PresetSlotLimit];
	private readonly VehicleTunePresetCloudDto[] _presetSlotData = new VehicleTunePresetCloudDto[PresetSlotLimit];
	private int _selectedPresetSlot = -1;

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

	// ─── Exterior ───────────────────────────────────────────────────────────
	public Color SliderBodyColor      { get; set; } = Color.Red;
	public float SliderBodyRoughness  { get; set; } = 1.65f;
	public float SliderBodyMetalness  { get; set; } = 0.558f;
	public bool  SwitchIsPearlescent  { get; set; } = false;

	public float SliderTintSteclo     { get; set; } = 0.7f;

	public Color SliderWheelsColor    { get; set; } = Color.White;
	public float SliderWheelsRoughness{ get; set; } = 1.0f;
	public float SliderWheelsMetalness{ get; set; } = 0.0f;

	public float SliderBodyPaintFade  { get; set; } = 0.0f;

	// ─── Sound ──────────────────────────────────────────────────────────────
	public float SliderHornVolume { get; set; } = 1.0f;
	public float SliderEngineSfxVolume { get; set; } = 1.0f;
	public float SliderEngineSfxPitch { get; set; } = 1.0f;
	public float SliderRedlineMult { get; set; } = 1.0f;
	public float SliderWobbleFrequencyMult { get; set; } = 1.0f;
	public float SliderWobbleStrengthMult { get; set; } = 1.0f;
	public float SliderLayerHolostie { get; set; } = 1.0f;
	public float SliderLayerLowRev { get; set; } = 1.0f;
	public float SliderLayerMidRev { get; set; } = 1.0f;
	public float SliderLayerHighRev { get; set; } = 1.0f;
	public float SliderExteriorVolume { get; set; } = 1.0f;

	// ─── Powertrain ─────────────────────────────────────────────────────────
	public bool SwitchIsAutomatic      { get; set; } = true;
	public bool SwitchIsSequential     { get; set; } = false;

	public float SliderMaxPowerKw      { get; set; } = Lada2108Tune.Motor.MaxPowerKw;
	public float SliderRevLimiter      { get; set; } = Lada2108Tune.Motor.RevLimiterRpm;
	public float SliderEngineInertia   { get; set; } = Lada2108Tune.Motor.Inertia;
	public float SliderEngineLoss      { get; set; } = Lada2108Tune.Motor.EngineLossPercent;
	public float SliderIdleRpm         { get; set; } = Lada2108Tune.Motor.IdleRpm;

	public float SliderFinalGear       { get; set; } = Lada2108Tune.Gearbox.FinalGearRatio;
	public float SliderShiftDuration   { get; set; } = Lada2108Tune.Gearbox.ShiftDuration;
	public float SliderUpshiftRpm      { get; set; } = Lada2108Tune.Gearbox.UpshiftRpm;
	public float SliderDownshiftRpm    { get; set; } = Lada2108Tune.Gearbox.DownshiftRpm;

	public float SliderEngagementRpm   { get; set; } = Lada2108Tune.Coupling.EngagementRpm;
	public float SliderEngagementRange { get; set; } = Lada2108Tune.Coupling.EngagementRange;
	public float SliderThrottleOffset  { get; set; } = Lada2108Tune.Coupling.ThrottleEngagementOffsetRpm;
	public float SliderCreepTorque     { get; set; } = Lada2108Tune.Coupling.CreepTorqueNm;

	public float SliderFrontalCd       { get; set; } = Lada2108Tune.Aero.FrontalCd;
	public float SliderSideCd          { get; set; } = Lada2108Tune.Aero.SideCd;
	public float SliderMaxDownforceSpeed { get; set; } = Lada2108Tune.Aero.MaxDownforceSpeed;

	private string PresetNameDraft
	{
		get => _presetNameDraft;
		set => _presetNameDraft = value ?? "";
	}

	private float _prevSpring, _prevRebound, _prevCompression;
	private float _prevRideHeight, _prevGrip, _prevPeakF, _prevPeakS;
	private float _prevHubDrop, _prevStiffnessOffset, _prevRadius, _prevWidth;

	private bool _prevSwitchIsAutomatic, _prevSwitchIsSequential;
	private float _prevMaxPowerKw, _prevRevLimiter, _prevEngineInertia, _prevEngineLoss, _prevIdleRpm;
	private float _prevFinalGear, _prevShiftDuration, _prevUpshiftRpm, _prevDownshiftRpm;
	private float _prevEngagementRpm, _prevEngagementRange, _prevThrottleOffset, _prevCreepTorque;
	private float _prevFrontalCd, _prevSideCd, _prevMaxDownforceSpeed;

	private Color _prevBodyColor;
	private float _prevBodyRoughness, _prevBodyMetalness, _prevBodyPaintFade;
	private bool  _prevSwitchIsPearlescent;
	private float _prevTintSteclo;
	private Color _prevWheelsColor;
	private float _prevWheelsRoughness;
	private float _prevWheelsMetalness;

	private float _prevHornVolume, _prevEngineSfxVolume, _prevEngineSfxPitch, _prevRedlineMult;
	private float _prevWobbleFrequency, _prevWobbleStrength;
	private float _prevLayerHolostie, _prevLayerLowRev, _prevLayerMidRev, _prevLayerHighRev;
	private float _prevExteriorVolume;

	private int PresetSlotsUsed => _presetSlotNames.Count( x => !string.IsNullOrWhiteSpace( x ) );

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
		if ( scene.GetAllComponents<Sandbox.UI.Minimap>().Any( x => x is { IsValid: true } && x.IsExpanded ) )
			return true;
		return false;
	}

	private string GetCurrentVehicleId()
	{
		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
			return "";

		if ( !c.Components.TryGet<Lada2108Vehicle>( out var vehicle ) || !vehicle.IsValid() )
			return "";

		return VehicleCloudId.Resolve( vehicle.GameObject );
	}

	private void SyncPresetSlotsFromCloud()
	{
		Array.Fill( _presetSlotData, null );
		Array.Fill( _presetSlotNames, "" );

		if ( Player.FindLocalPlayer()?.PlayerData is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) || row is null )
			return;
		if ( row.VehicleTunePresets is null || row.VehicleTunePresets.Count == 0 )
			return;

		foreach ( var preset in row.VehicleTunePresets
			.Where( p => p is not null && p.Slot >= 1 && p.Slot <= PresetSlotLimit )
			.OrderBy( p => p.Slot )
			.ThenBy( p => p.VehicleId, StringComparer.Ordinal )
			.Take( PresetSlotLimit ) )
		{
			var slotIndex = preset.Slot - 1;
			_presetSlotData[slotIndex] = preset;
			_presetSlotNames[slotIndex] = preset.Name ?? "";
		}
	}

	private int GetFirstUsedPresetSlot()
	{
		for ( var i = 0; i < PresetSlotLimit; i++ )
		{
			if ( !string.IsNullOrWhiteSpace( _presetSlotNames[i] ) )
				return i;
		}

		return -1;
	}

	private void OpenSavePresetPanel()
	{
		SyncPresetSlotsFromCloud();
		_presetMode = PresetModeSave;
		_presetLoadDropdownOpen = false;
	}

	private void OpenLoadPresetPanel()
	{
		SyncPresetSlotsFromCloud();
		_presetMode = PresetModeLoad;
		_presetLoadDropdownOpen = true;
		_selectedPresetSlot = GetFirstUsedPresetSlot();
	}

	private void ClosePresetPanel()
	{
		_presetMode = PresetModeNone;
		_presetLoadDropdownOpen = false;
	}

	private void TogglePresetDropdown()
	{
		if ( _presetMode != PresetModeLoad )
			return;

		_presetLoadDropdownOpen = !_presetLoadDropdownOpen;
	}

	private void SavePresetName()
	{
		var name = (PresetNameDraft ?? "").Trim();
		if ( string.IsNullOrWhiteSpace( name ) )
			return;

		SyncPresetSlotsFromCloud();

		var existingIndex = Array.FindIndex( _presetSlotNames, x => string.Equals( x, name, StringComparison.OrdinalIgnoreCase ) );
		if ( existingIndex >= 0 )
		{
			SavePresetToSlot( existingIndex, name );
			return;
		}

		var emptyIndex = Array.FindIndex( _presetSlotNames, string.IsNullOrWhiteSpace );
		if ( emptyIndex < 0 )
			return;

		SavePresetToSlot( emptyIndex, name );
	}

	private void SavePresetToSlot( int slotIndex, string name )
	{
		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
			return;

		if ( !c.Components.TryGet<Lada2108Vehicle>( out var vehicle ) || !vehicle.IsValid() )
			return;

		// Preset reads chassis; HUD sliders reach chassis via Apply.
		if ( !c.IsProxy )
			ApplyToVehicle();

		c.WheelTuneAll ??= new Lada2108WheelTuneData();
		c.PowertrainTune ??= new Lada2108PowertrainTuneData();
		c.VehicleSoundTune ??= new Lada2108VehicleSoundTuneData();
		c.Components.TryGet<Lada2108Car>( out var presetCar, FindMode.EverythingInSelfAndAncestors );
		c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var presetRadio, FindMode.EverythingInSelfAndAncestors );

		var preset = new VehicleTunePresetCloudDto
		{
			VehicleId = VehicleCloudId.Resolve( vehicle.GameObject ),
			Slot = slotIndex + 1,
			Name = name,
			Tune = VehicleWheelTuneCloudApply.FromVehicle( c.WheelTuneAll, c.PowertrainTune, c.VehicleSoundTune, presetCar, presetRadio )
		};

		_presetSlotData[slotIndex] = preset;
		_presetSlotNames[slotIndex] = name;
		_selectedPresetSlot = slotIndex;
		_presetMode = PresetModeLoad;
		_presetLoadDropdownOpen = true;

		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;

		_ = PlayerVehicleCloudSync.PushVehicleTunePresetsAsync(
			pd.SteamId,
			_presetSlotData.Where( x => x is not null )
		);
	}

	private void SelectPresetSlot( int slotIndex )
	{
		if ( slotIndex < 0 || slotIndex >= PresetSlotLimit )
			return;
		if ( string.IsNullOrWhiteSpace( _presetSlotNames[slotIndex] ) )
			return;

		_selectedPresetSlot = slotIndex;
	}

	private void LoadSelectedPreset()
	{
		SyncPresetSlotsFromCloud();

		if ( _selectedPresetSlot < 0 || _selectedPresetSlot >= PresetSlotLimit )
			return;
		var preset = _presetSlotData[_selectedPresetSlot];
		if ( preset is not { } p || string.IsNullOrWhiteSpace( p.Name ) || p.Tune is null )
			return;

		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
			return;
		if ( !c.Components.TryGet<Lada2108Vehicle>( out var vehicle ) || !vehicle.IsValid() )
			return;

		c.WheelTuneAll ??= new Lada2108WheelTuneData();
		c.PowertrainTune ??= new Lada2108PowertrainTuneData();
		c.VehicleSoundTune ??= new Lada2108VehicleSoundTuneData();
		c.Components.TryGet<Lada2108Car>( out var loadCar, FindMode.EverythingInSelfAndAncestors );
		c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var loadRadio, FindMode.EverythingInSelfAndAncestors );
		VehicleWheelTuneCloudApply.CopyTo( p.Tune, c.WheelTuneAll, c.PowertrainTune, c.VehicleSoundTune, loadCar, loadRadio );
		c.ApplyWheelTuneFromInspector();
		PullFromChassis();
		TryPushVehicleTuneToCloud( c );
		ClosePresetPanel();
	}

	private string GetSelectedPresetName()
	{
		if ( _selectedPresetSlot < 0 || _selectedPresetSlot >= PresetSlotLimit )
			return "Select preset";

		return GetPresetDisplayName( _selectedPresetSlot );
	}

	private string GetPresetDisplayName( int slotIndex )
	{
		if ( slotIndex < 0 || slotIndex >= PresetSlotLimit )
			return "Select preset";

		var preset = _presetSlotData[slotIndex];
		if ( preset is null )
			return "Select preset";

		return string.IsNullOrWhiteSpace( preset.Name ) ? $"Slot {preset.Slot}" : preset.Name.Trim();
	}

	private void DeleteSelectedPreset()
	{
		if ( _selectedPresetSlot < 0 || _selectedPresetSlot >= PresetSlotLimit )
			return;
		if ( _presetSlotData[_selectedPresetSlot] is null )
			return;

		_presetSlotData[_selectedPresetSlot] = null;
		_presetSlotNames[_selectedPresetSlot] = "";
		_selectedPresetSlot = GetFirstUsedPresetSlot();

		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;

		_ = PlayerVehicleCloudSync.PushVehicleTunePresetsAsync(
			pd.SteamId,
			_presetSlotData.Where( x => x is not null )
		);
	}

	private string GetPresetSlotTag( int slotIndex )
	{
		if ( slotIndex < 0 || slotIndex >= PresetSlotLimit )
			return "";

		var preset = _presetSlotData[slotIndex];
		if ( preset is null )
			return $"Slot {slotIndex + 1}";

		var vehicleId = string.IsNullOrWhiteSpace( preset.VehicleId ) ? "unknown" : preset.VehicleId.Trim();
		return $"Slot {preset.Slot} · {vehicleId}";
	}

	private void UpdateScrollbarThumb()
	{
		if ( _slidersScrollPanel is not { IsValid: true } || _scrollRailPanel is not { IsValid: true } || _scrollThumbPanel is not { IsValid: true } )
			return;

		// Один источник правды: ScrollSize / ScrollOffset движка + внутренняя высота панели (RectInner в screen → * ScaleFromScreen = layout).
		var scroll = _slidersScrollPanel;
		var scale = scroll.ScaleFromScreen;
		var contentH = scroll.ScrollSize.y;
		var viewH = scroll.Box.RectInner.Height * scale;
		var maxScroll = Math.Max( 0f, contentH - viewH );
		var trackScale = _scrollRailPanel.ScaleFromScreen;
		var trackH = _scrollRailPanel.Box.RectInner.Height * trackScale;

		if ( maxScroll <= 0.5f || trackH <= 2f )
		{
			_scrollRailPanel.Style.Opacity = 0f;
			_scrollThumbPanel.Style.Display = DisplayMode.None;
			return;
		}

		_scrollRailPanel.Style.Opacity = 1f;
		_scrollThumbPanel.Style.Display = DisplayMode.Flex;

		var scrollY = scroll.ScrollOffset.y;
		if ( scrollY < 0f )
			scrollY = -scrollY;

		// Пропорция прокрутки (t) теперь будет считаться абсолютно честно
		var t = maxScroll > 0.001f ? Math.Clamp( scrollY / maxScroll, 0f, 1f ) : 0f;
		var viewRatio = viewH / Math.Max( contentH, viewH + 0.01f );

		// 2. Вычисляем размеры и позицию бегунка (в Layout-пикселях для CSS)
		var rawThumb = trackH * viewRatio;
		var thumbH = Math.Min( trackH, Math.Max( 8f, rawThumb ) );
		var thumbMax = Math.Max( 0f, trackH - thumbH );

		_scrollThumbPanel.Style.Position = PositionMode.Absolute;
		_scrollThumbPanel.Style.Left = 0;
		_scrollThumbPanel.Style.Right = 0;
		_scrollThumbPanel.Style.Top = t * thumbMax;
		_scrollThumbPanel.Style.Height = thumbH;
	}

	void OnScrollRailMouseDown( PanelEvent e )
	{
		if ( e is not MousePanelEvent me )
			return;

		if ( _slidersScrollPanel is not { IsValid: true } || _scrollRailPanel is not { IsValid: true } )
			return;

		var scroll = _slidersScrollPanel;
		var scale = scroll.ScaleFromScreen;
		var contentH = scroll.ScrollSize.y;
		var viewH = scroll.Box.RectInner.Height * scale;
		var maxScroll = Math.Max( 0f, contentH - viewH );
		var railScale = _scrollRailPanel.ScaleFromScreen;
		var railH = _scrollRailPanel.Box.RectInner.Height * railScale;

		if ( maxScroll <= 0.01f || railH <= 1f )
			return;

		var fraction = Math.Clamp( me.LocalPosition.y / railH, 0f, 1f );

		var off = scroll.ScrollOffset;
		scroll.ScrollOffset = new Vector2( off.x, fraction * maxScroll );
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

		var hasPowertrain = c is { IsValid: true } && c.PowertrainTune is not null;
		var pt = hasPowertrain ? c.PowertrainTune : null;

		SwitchIsAutomatic = hasPowertrain ? pt.TransmissionType == Transmission.TransmissionShiftType.Automatic : true;
		SwitchIsSequential = hasPowertrain ? pt.IsSequential : false;
		SliderMaxPowerKw = hasPowertrain ? pt.MaxPowerKw : Lada2108Tune.Motor.MaxPowerKw;
		SliderRevLimiter = hasPowertrain ? pt.RevLimiterRpm : Lada2108Tune.Motor.RevLimiterRpm;
		SliderEngineInertia = hasPowertrain ? pt.EngineInertia : Lada2108Tune.Motor.Inertia;
		SliderEngineLoss = hasPowertrain ? pt.EngineLossPercent : Lada2108Tune.Motor.EngineLossPercent;
		SliderIdleRpm = hasPowertrain ? pt.IdleRpm : Lada2108Tune.Motor.IdleRpm;

		SliderFinalGear = hasPowertrain ? pt.FinalGearRatio : Lada2108Tune.Gearbox.FinalGearRatio;
		SliderShiftDuration = hasPowertrain ? pt.ShiftDuration : Lada2108Tune.Gearbox.ShiftDuration;
		SliderUpshiftRpm = hasPowertrain ? pt.UpshiftRpm : Lada2108Tune.Gearbox.UpshiftRpm;
		SliderDownshiftRpm = hasPowertrain ? pt.DownshiftRpm : Lada2108Tune.Gearbox.DownshiftRpm;

		SliderEngagementRpm = hasPowertrain ? pt.EngagementRpm : Lada2108Tune.Coupling.EngagementRpm;
		SliderEngagementRange = hasPowertrain ? pt.EngagementRange : Lada2108Tune.Coupling.EngagementRange;
		SliderThrottleOffset = hasPowertrain ? pt.ThrottleEngagementOffsetRpm : Lada2108Tune.Coupling.ThrottleEngagementOffsetRpm;
		SliderCreepTorque = hasPowertrain ? pt.CreepTorqueNm : Lada2108Tune.Coupling.CreepTorqueNm;

		SliderFrontalCd = hasPowertrain ? pt.FrontalCd : Lada2108Tune.Aero.FrontalCd;
		SliderSideCd = hasPowertrain ? pt.SideCd : Lada2108Tune.Aero.SideCd;
		SliderMaxDownforceSpeed = hasPowertrain ? pt.MaxDownforceSpeed : Lada2108Tune.Aero.MaxDownforceSpeed;

		if ( c is { IsValid: true } && c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var radio, FindMode.EverythingInSelfAndAncestors ) )
			SliderExteriorVolume = Math.Clamp( radio.ExteriorVolumeMultiplier, 0f, 5f );

		if ( c is { IsValid: true } && c.VehicleSoundTune is not null )
		{
			var vs = c.VehicleSoundTune;
			SliderHornVolume = Math.Clamp( vs.HornVolumeMult, 0f, 5f );
			SliderEngineSfxVolume = Math.Clamp( vs.EngineVolumeMult, 0f, 5f );
			SliderEngineSfxPitch = Math.Clamp( vs.EnginePitchMult, 0.1f, 5f );
			SliderRedlineMult = Math.Clamp( vs.RedlineMult, 0f, 5f );
			SliderWobbleFrequencyMult = Math.Clamp( vs.WobbleFrequencyMult, 0f, 5f );
			SliderWobbleStrengthMult = Math.Clamp( vs.WobbleStrengthMult, 0f, 5f );
			SliderLayerHolostie = Math.Clamp( vs.LayerHolostieMult, 0f, 5f );
			SliderLayerLowRev = Math.Clamp( vs.LayerLowRevMult, 0f, 5f );
			SliderLayerMidRev = Math.Clamp( vs.LayerMidRevMult, 0f, 5f );
			SliderLayerHighRev = Math.Clamp( vs.LayerHighRevMult, 0f, 5f );
		}

		if ( c is { IsValid: true } && c.Components.TryGet<Lada2108Car>( out var car, FindMode.EverythingInSelfAndAncestors ) )
		{
			SliderBodyColor = car.BaseBodyColor;
			SliderBodyRoughness = car.BodyRoughness;
			SliderBodyMetalness = car.BodyMetalness;
			SliderBodyPaintFade = car.BodyPaintFade;
			SwitchIsPearlescent = car.Material == Lada2108.MaterialTypes.Pearlescent;

			SliderTintSteclo = car.GlassTint.a;

			SliderWheelsColor = car.WheelsColor;
			SliderWheelsRoughness = car.WheelsRoughness;
			SliderWheelsMetalness = car.WheelsMetalness;
		}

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

		_prevSwitchIsAutomatic = SwitchIsAutomatic;
		_prevSwitchIsSequential = SwitchIsSequential;
		_prevMaxPowerKw = SliderMaxPowerKw;
		_prevRevLimiter = SliderRevLimiter;
		_prevEngineInertia = SliderEngineInertia;
		_prevEngineLoss = SliderEngineLoss;
		_prevIdleRpm = SliderIdleRpm;
		_prevFinalGear = SliderFinalGear;
		_prevShiftDuration = SliderShiftDuration;
		_prevUpshiftRpm = SliderUpshiftRpm;
		_prevDownshiftRpm = SliderDownshiftRpm;
		_prevEngagementRpm = SliderEngagementRpm;
		_prevEngagementRange = SliderEngagementRange;
		_prevThrottleOffset = SliderThrottleOffset;
		_prevCreepTorque = SliderCreepTorque;

		_prevFrontalCd = SliderFrontalCd;
		_prevSideCd = SliderSideCd;
		_prevMaxDownforceSpeed = SliderMaxDownforceSpeed;

		_prevBodyColor = SliderBodyColor;
		_prevBodyRoughness = SliderBodyRoughness;
		_prevBodyMetalness = SliderBodyMetalness;
		_prevBodyPaintFade = SliderBodyPaintFade;
		_prevSwitchIsPearlescent = SwitchIsPearlescent;
		_prevTintSteclo = SliderTintSteclo;
		_prevWheelsColor = SliderWheelsColor;
		_prevWheelsRoughness = SliderWheelsRoughness;
		_prevWheelsMetalness = SliderWheelsMetalness;
		
		_prevHornVolume = SliderHornVolume;
		_prevEngineSfxVolume = SliderEngineSfxVolume;
		_prevEngineSfxPitch = SliderEngineSfxPitch;
		_prevRedlineMult = SliderRedlineMult;
		_prevWobbleFrequency = SliderWobbleFrequencyMult;
		_prevWobbleStrength = SliderWobbleStrengthMult;
		_prevLayerHolostie = SliderLayerHolostie;
		_prevLayerLowRev = SliderLayerLowRev;
		_prevLayerMidRev = SliderLayerMidRev;
		_prevLayerHighRev = SliderLayerHighRev;
		_prevExteriorVolume = SliderExteriorVolume;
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
		MathF.Abs( SliderWidth       - _prevWidth )       > 0.0001f ||
		SwitchIsAutomatic != _prevSwitchIsAutomatic ||
		SwitchIsSequential != _prevSwitchIsSequential ||
		MathF.Abs( SliderMaxPowerKw - _prevMaxPowerKw ) > 0.1f ||
		MathF.Abs( SliderRevLimiter - _prevRevLimiter ) > 1f ||
		MathF.Abs( SliderEngineInertia - _prevEngineInertia ) > 0.001f ||
		MathF.Abs( SliderEngineLoss - _prevEngineLoss ) > 0.001f ||
		MathF.Abs( SliderIdleRpm - _prevIdleRpm ) > 1f ||
		MathF.Abs( SliderFinalGear - _prevFinalGear ) > 0.001f ||
		MathF.Abs( SliderShiftDuration - _prevShiftDuration ) > 0.001f ||
		MathF.Abs( SliderUpshiftRpm - _prevUpshiftRpm ) > 1f ||
		MathF.Abs( SliderDownshiftRpm - _prevDownshiftRpm ) > 1f ||
		MathF.Abs( SliderEngagementRpm - _prevEngagementRpm ) > 1f ||
		MathF.Abs( SliderEngagementRange - _prevEngagementRange ) > 1f ||
		MathF.Abs( SliderThrottleOffset - _prevThrottleOffset ) > 1f ||
		MathF.Abs( SliderCreepTorque - _prevCreepTorque ) > 0.1f ||
		MathF.Abs( SliderFrontalCd - _prevFrontalCd ) > 0.001f ||
		MathF.Abs( SliderSideCd - _prevSideCd ) > 0.001f ||
		MathF.Abs( SliderMaxDownforceSpeed - _prevMaxDownforceSpeed ) > 0.1f ||
		SliderBodyColor != _prevBodyColor ||
		MathF.Abs( SliderBodyRoughness - _prevBodyRoughness ) > 0.001f ||
		MathF.Abs( SliderBodyMetalness - _prevBodyMetalness ) > 0.001f ||
		MathF.Abs( SliderBodyPaintFade - _prevBodyPaintFade ) > 0.001f ||
		SwitchIsPearlescent != _prevSwitchIsPearlescent ||
		MathF.Abs( SliderTintSteclo - _prevTintSteclo ) > 0.001f ||
		SliderWheelsColor != _prevWheelsColor ||
		MathF.Abs( SliderWheelsRoughness - _prevWheelsRoughness ) > 0.001f ||
		MathF.Abs( SliderWheelsMetalness - _prevWheelsMetalness ) > 0.001f ||
		MathF.Abs( SliderHornVolume - _prevHornVolume ) > 0.01f ||
		MathF.Abs( SliderEngineSfxVolume - _prevEngineSfxVolume ) > 0.01f ||
		MathF.Abs( SliderEngineSfxPitch - _prevEngineSfxPitch ) > 0.01f ||
		MathF.Abs( SliderRedlineMult - _prevRedlineMult ) > 0.01f ||
		MathF.Abs( SliderWobbleFrequencyMult - _prevWobbleFrequency ) > 0.01f ||
		MathF.Abs( SliderWobbleStrengthMult - _prevWobbleStrength ) > 0.01f ||
		MathF.Abs( SliderLayerHolostie - _prevLayerHolostie ) > 0.01f ||
		MathF.Abs( SliderLayerLowRev - _prevLayerLowRev ) > 0.01f ||
		MathF.Abs( SliderLayerMidRev - _prevLayerMidRev ) > 0.01f ||
		MathF.Abs( SliderLayerHighRev - _prevLayerHighRev ) > 0.01f ||
		MathF.Abs( SliderExteriorVolume - _prevExteriorVolume ) > 0.01f;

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

		c.PowertrainTune ??= new Lada2108PowertrainTuneData();
		var pt = c.PowertrainTune;

		pt.TransmissionType = SwitchIsAutomatic ? Transmission.TransmissionShiftType.Automatic : Transmission.TransmissionShiftType.Manual;
		pt.IsSequential = SwitchIsSequential;
		pt.MaxPowerKw = SliderMaxPowerKw;
		pt.RevLimiterRpm = SliderRevLimiter;
		pt.EngineInertia = SliderEngineInertia;
		pt.EngineLossPercent = SliderEngineLoss;
		pt.IdleRpm = SliderIdleRpm;
		
		pt.FinalGearRatio = SliderFinalGear;
		pt.ShiftDuration = SliderShiftDuration;
		pt.UpshiftRpm = SliderUpshiftRpm;
		pt.DownshiftRpm = SliderDownshiftRpm;
		
		pt.EngagementRpm = SliderEngagementRpm;
		pt.EngagementRange = SliderEngagementRange;
		pt.ThrottleEngagementOffsetRpm = SliderThrottleOffset;
		pt.CreepTorqueNm = SliderCreepTorque;

		pt.FrontalCd = SliderFrontalCd;
		pt.SideCd = SliderSideCd;
		pt.MaxDownforceSpeed = SliderMaxDownforceSpeed;

		if ( c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var radio, FindMode.EverythingInSelfAndAncestors ) )
			radio.ExteriorVolumeMultiplier = Math.Clamp( SliderExteriorVolume, 0f, 5f );

		c.VehicleSoundTune ??= new Lada2108VehicleSoundTuneData();
		c.VehicleSoundTune.HornVolumeMult = Math.Clamp( SliderHornVolume, 0f, 5f );
		c.VehicleSoundTune.EngineVolumeMult = Math.Clamp( SliderEngineSfxVolume, 0f, 5f );
		c.VehicleSoundTune.EnginePitchMult = Math.Clamp( SliderEngineSfxPitch, 0.1f, 5f );
		c.VehicleSoundTune.RedlineMult = Math.Clamp( SliderRedlineMult, 0f, 5f );
		c.VehicleSoundTune.WobbleFrequencyMult = Math.Clamp( SliderWobbleFrequencyMult, 0f, 5f );
		c.VehicleSoundTune.WobbleStrengthMult = Math.Clamp( SliderWobbleStrengthMult, 0f, 5f );
		c.VehicleSoundTune.LayerHolostieMult = Math.Clamp( SliderLayerHolostie, 0f, 5f );
		c.VehicleSoundTune.LayerLowRevMult = Math.Clamp( SliderLayerLowRev, 0f, 5f );
		c.VehicleSoundTune.LayerMidRevMult = Math.Clamp( SliderLayerMidRev, 0f, 5f );
		c.VehicleSoundTune.LayerHighRevMult = Math.Clamp( SliderLayerHighRev, 0f, 5f );

		if ( c.Components.TryGet<Lada2108Car>( out var car, FindMode.EverythingInSelfAndAncestors ) )
		{
			car.BaseBodyColor = SliderBodyColor;
			car.BodyRoughness = SliderBodyRoughness;
			car.BodyMetalness = SliderBodyMetalness;
			car.BodyPaintFade = SliderBodyPaintFade;
			car.Material = SwitchIsPearlescent ? Lada2108.MaterialTypes.Pearlescent : Lada2108.MaterialTypes.Metallic;
			
			car.GlassTint = new Color( 0.0f, 0.0f, 0.0f, SliderTintSteclo );

			car.WheelsColor = SliderWheelsColor;
			car.WheelsRoughness = SliderWheelsRoughness;
			car.WheelsMetalness = SliderWheelsMetalness;
			
			// Apply immediately if needed, since property setters do the Attributes.Set
		}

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

		SwitchIsAutomatic = true;
		SwitchIsSequential = false;
		SliderMaxPowerKw = Lada2108Tune.Motor.MaxPowerKw;
		SliderRevLimiter = Lada2108Tune.Motor.RevLimiterRpm;
		SliderEngineInertia = Lada2108Tune.Motor.Inertia;
		SliderEngineLoss = Lada2108Tune.Motor.EngineLossPercent;
		SliderIdleRpm = Lada2108Tune.Motor.IdleRpm;

		SliderFinalGear = Lada2108Tune.Gearbox.FinalGearRatio;
		SliderShiftDuration = Lada2108Tune.Gearbox.ShiftDuration;
		SliderUpshiftRpm = Lada2108Tune.Gearbox.UpshiftRpm;
		SliderDownshiftRpm = Lada2108Tune.Gearbox.DownshiftRpm;

		SliderEngagementRpm = Lada2108Tune.Coupling.EngagementRpm;
		SliderEngagementRange = Lada2108Tune.Coupling.EngagementRange;
		SliderThrottleOffset = Lada2108Tune.Coupling.ThrottleEngagementOffsetRpm;
		SliderCreepTorque = Lada2108Tune.Coupling.CreepTorqueNm;

		SliderFrontalCd = Lada2108Tune.Aero.FrontalCd;
		SliderSideCd = Lada2108Tune.Aero.SideCd;
		SliderMaxDownforceSpeed = Lada2108Tune.Aero.MaxDownforceSpeed;

		SliderBodyColor = Color.Red;
		SliderBodyRoughness = 1.65f;
		SliderBodyMetalness = 0.558f;
		SliderBodyPaintFade = 0.0f;
		SwitchIsPearlescent = false;

		SliderTintSteclo = 0.7f;

		SliderWheelsColor = Color.White;
		SliderWheelsRoughness = 1.0f;
		SliderWheelsMetalness = 0.0f;

		SliderHornVolume = 1.0f;
		SliderEngineSfxVolume = 1.0f;
		SliderEngineSfxPitch = 1.0f;
		SliderRedlineMult = 1.0f;
		SliderWobbleFrequencyMult = 1.0f;
		SliderWobbleStrengthMult = 1.0f;
		SliderLayerHolostie = 1.0f;
		SliderLayerLowRev = 1.0f;
		SliderLayerMidRev = 1.0f;
		SliderLayerHighRev = 1.0f;
		SliderExteriorVolume = 1.0f;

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
		chassis.PowertrainTune ??= new Lada2108PowertrainTuneData();
		chassis.VehicleSoundTune ??= new Lada2108VehicleSoundTuneData();
		chassis.Components.TryGet<Lada2108Car>( out var pushCar, FindMode.EverythingInSelfAndAncestors );
		chassis.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var pushRadio, FindMode.EverythingInSelfAndAncestors );
		var dto = VehicleWheelTuneCloudApply.FromVehicle( chassis.WheelTuneAll, chassis.PowertrainTune, chassis.VehicleSoundTune, pushCar, pushRadio );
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
				{
					ApplyToVehicle();
					TuneHud = 0;
				}

			if ( TuneHud != 0 )
			{
				var tab = Math.Clamp( TuneHudTab, 0, 3 );
				ActiveTab = tab;

				if ( !_presetSlotsSynced )
				{
					SyncPresetSlotsFromCloud();
					_presetSlotsSynced = true;
				}

					// Pull fresh values from chassis when first opening or returning to a valid tab
					if ( _prevTabForInit != tab && (tab == 0 || tab == 1 || tab == 2 || tab == 3) )
						PullFromChassis();
					_prevTabForInit = tab;

					// Real-time apply for tuned tabs
					if ( (tab == 0 || tab == 1 || tab == 2 || tab == 3) && SlidersChanged() )
					{
						ApplyToVehicle();
						_tuneDirtyForCloud   = true;
						_sinceTuneSliderEdit = 0;
					}

					// Cloud: debounced save (avoid POST every frame while dragging sliders)
					if ( (tab == 0 || tab == 1 || tab == 2 || tab == 3) && _tuneDirtyForCloud && _sinceTuneSliderEdit > 1.5f )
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

					if ( tab == 0 || tab == 1 || tab == 2 )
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
		_presetSlotsSynced = false;
		Panel.AcceptsFocus = false;
		}
	}

	protected override int BuildHash() =>
		HashCode.Combine(
			HashCode.Combine(
				TuneHud,
				ActiveTab,
				_presetMode,
				_presetLoadDropdownOpen
			),
			HashCode.Combine(
				_selectedPresetSlot,
				PresetNameDraft,
				_presetSlotNames[0],
				_presetSlotNames[1],
				_presetSlotNames[2],
				_presetSlotNames[3],
				HashCode.Combine(
					_presetSlotNames[4],
					_presetSlotNames[5],
					_presetSlotNames[6],
					_presetSlotNames[7],
					_presetSlotNames[8],
					_presetSlotNames[9]
				)
			),
			HashCode.Combine(
				Player.FindLocalPlayer()?.WantsHideHud ?? false,
				(int)SliderSpring,
				(int)SliderRebound,
				(int)SliderCompression,
				HashCode.Combine(
					HashCode.Combine(
						(int)(SliderRideHeight * 1000f),
						(int)(SliderGrip * 100f),
						(int)SliderPeakF,
						(int)SliderPeakS,
						(int)(SliderHubDrop * 10000f),
						(int)(SliderStiffnessOffset * 1000f),
						(int)(SliderRadius * 1000f),
						(int)(SliderWidth * 1000f)
					),
					HashCode.Combine(
						HashCode.Combine(
							(int)(SliderHornVolume * 1000f),
							(int)(SliderEngineSfxVolume * 1000f),
							(int)(SliderEngineSfxPitch * 1000f),
							(int)(SliderRedlineMult * 1000f)
						),
						HashCode.Combine(
							(int)(SliderWobbleFrequencyMult * 1000f),
							(int)(SliderWobbleStrengthMult * 1000f),
							(int)(SliderLayerHolostie * 1000f),
							(int)(SliderLayerLowRev * 1000f),
							(int)(SliderLayerMidRev * 1000f),
							(int)(SliderLayerHighRev * 1000f),
							(int)(SliderExteriorVolume * 1000f)
						)
					)
				)
			)
		);
}
