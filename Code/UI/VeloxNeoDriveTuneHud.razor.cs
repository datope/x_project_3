using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Sandbox;
using VeloxNeo;
using VeloxNeo.Driving;

namespace Sandbox.UI;

/// <summary>
/// Единое место: крайние значения и шаг слайдеров вкладки Suspension в tune HUD.
	/// Дефолты машины — в <see cref="VeloxNeo.Vehicles.Lada2107.Lada2107Tune" />.
	/// Теперь Лада 2107 имеет сильно выраженный собственный характер (низовой мотор, классическая коробка, мягкая подвеска, свое сцепление).
/// </summary>
public static class VeloxNeoTuneHudSuspensionRanges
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

	/// <summary>Множитель к SpringStiffness (см. <see cref="VeloxNeoWheelTuneData.StiffnessOffset" /> Range).</summary>
	public const float StiffnessOffsetMin = 0.7f;
	public const float StiffnessOffsetMax = 1.3f;
	public const float StiffnessOffsetStep = 0.001f;

	public const float RadiusMin = 0.20f;
	public const float RadiusMax = 1f;
	public const float RadiusStep = 0.005f;

	public const float WidthMin = 0.04f;
	public const float WidthMax = 0.4f;
	public const float WidthStep = 0.005f;

	/// <summary>Сопротивление качению как постоянный тормозный момент на колесе (Н·м).</summary>
	public const float RollingResistanceTorqueMin = 0f;
	public const float RollingResistanceTorqueMax = 500f;
	public const float RollingResistanceTorqueStep = 2f;

	/// <summary>Масса кузова (кг) — <see cref="VeloxNeoBase.Mass"/>.</summary>
	public const float ChassisMassMin = 400f;
	public const float ChassisMassMax = 3500f;
	public const float ChassisMassStep = 5f;

	public const float DownforceMin = 0f;
	public const float DownforceMax = 100f;
	public const float DownforceStep = 1f;

	public const float BodyAngleLimitMin = 0f;
	public const float BodyAngleLimitMax = 90f;
	public const float BodyAngleLimitStep = 1f;

	public const float MaxSteerAngleMin = 5f;
	public const float MaxSteerAngleMax = 60f;
	public const float MaxSteerAngleStep = 1f;

	public const float CasterMin = 0f;
	public const float CasterMax = 45f;
	public const float CasterStep = 1f;

	public const float GripBalanceMin = -1f;
	public const float GripBalanceMax = 1f;
	public const float GripBalanceStep = 0.01f;

	public const float BrakeForceMin = 0f;
	public const float BrakeForceMax = 12000f;
	public const float BrakeForceStep = 100f;

	public const float HandbrakeForceMin = 0f;
	public const float HandbrakeForceMax = 70000f;
	public const float HandbrakeForceStep = 500f;

	public const float DiffBiasMin = 0f;
	public const float DiffBiasMax = 1f;
	public const float DiffBiasStep = 0.01f;

	public const float DiffStiffnessMin = 0f;
	public const float DiffStiffnessMax = 1f;
	public const float DiffStiffnessStep = 0.01f;

	public const float DiffRampMin = 0f;
	public const float DiffRampMax = 1f;
	public const float DiffRampStep = 0.01f;

	public const float DiffSlipTorqueMin = 0f;
	public const float DiffSlipTorqueMax = 2000f;
	public const float DiffSlipTorqueStep = 25f;
}

public static class VeloxNeoTuneHudPowertrainRanges
{
	// Engine
	public const float MaxPowerKwMin = 50f;
	public const float MaxPowerKwMax = 1000f;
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

	public const float LossTorqueMultMin = 0f;
	public const float LossTorqueMultMax = 3f;
	public const float LossTorqueMultStep = 0.05f;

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
public sealed partial class VeloxNeoDriveTuneHud : PanelComponent
{
	public static int TuneHud { get; set; }

	public static int TuneHudTab { get; set; }

	private const int PresetSlotLimit = 10;
	private const int PresetModeNone = 0;
	private const int PresetModeSave = 1;
	private const int PresetModeLoad = 2;

	public const int MaxTuneStage = 5;
	/// <summary> Prices per stage (index 1–5). Index 0 unused. </summary>
	public static readonly int[] StagePrices = { 0, 2000, 5000, 10000, 25000, 50000 };
	private const string TuneStagePurchaseFailSoundPath = "sounds/ui/error.sound";

	private enum DefaultTunePreset
	{
		Drag,
		Drift,
		TimeTrialSlow,
		TimeTrialFast,
		TimeTrialBalanced,
		MonsterTruck
	}

	public int ActiveTab { get; private set; }
	public bool UseSimpleTuneSettings { get; set; } = true;

	private int _prevTabForInit = -1;
	private bool _forcedMouse;

	/// <summary> After sliders stop moving (~1.5s), POST tune once to Railway. </summary>
	private bool _tuneDirtyForCloud;
	private TimeSince _sinceTuneSliderEdit;

	private Panel _slidersScrollPanel;
	private Panel _scrollRailPanel;
	private Panel _scrollThumbPanel;
	private TextEntry _licensePlateInput;

	private int _presetMode;
	private bool _presetLoadDropdownOpen;
	private bool _presetsOpen;
	private bool _presetSlotsSynced;
	private bool _presetSlotsFetchInFlight;
	private bool _legacyCloudTunePresetMigrationAttempted;
	private bool _isBuyingStage;
	private bool _stagePurchaseMessageIsError;
	private string _stagePurchaseMessage = "";
	private long _pendingStagePurchasePreviousMoney;
	private int _activeTuneStage = 1;
	private string _activeTuneStageVehicleId = "";
	private bool _savedTuneStageAppliedForVehicle;
	private string _lastSubmittedVehicleId = "";
	private int _lastSubmittedTuneStage = -1;
	private string _presetNameDraft = "";
	private readonly string[] _presetSlotNames = new string[PresetSlotLimit];
	private readonly VehicleTunePresetCloudDto[] _presetSlotData = new VehicleTunePresetCloudDto[PresetSlotLimit];
	private int _selectedPresetSlot = -1;
	private DefaultTunePreset? _selectedDefaultPreset;

	private enum TuneStageProfile
	{
		StageFree,
		StageOneFull,
		ProgressiveMax,
		ProgressiveMin
	}

	private readonly record struct TuneStageRange( float Min, float Max );

	private readonly record struct TuneStageRow( string Label, string CssClass, string Range );

	private static readonly string[] TuneStageLabels = { "Stock", "Stage 1", "Stage 2", "Stage 3", "Stage 4", "Stage 5" };
	private static readonly string[] TuneStageCssClasses = { "th-psd-stock", "th-psd-s1", "th-psd-s2", "th-psd-s3", "th-psd-s4", "th-psd-s5" };

	private TuneStageRange GetTuneStageRange( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax )
	{
		return GetTuneStageRangeForStage( fullMin, fullMax, profile, stockMin, stockMax, GetActiveTuneStage() );
	}

	private TuneStageRange GetTuneStageRangeForStage( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax, int stage )
	{
		stage = Math.Clamp( stage, 0, MaxTuneStage );
		stockMin = Math.Clamp( stockMin, fullMin, fullMax );
		stockMax = Math.Clamp( stockMax, fullMin, fullMax );

		return profile switch
		{
			TuneStageProfile.StageFree => new TuneStageRange( fullMin, fullMax ),
			TuneStageProfile.StageOneFull => stage >= 1
				? new TuneStageRange( fullMin, fullMax )
				: new TuneStageRange( stockMin, stockMax ),
			TuneStageProfile.ProgressiveMax => new TuneStageRange( fullMin, Lerp( stockMax, fullMax, stage / (float)MaxTuneStage ) ),
			TuneStageProfile.ProgressiveMin => new TuneStageRange( Lerp( stockMin, fullMin, stage / (float)MaxTuneStage ), fullMax ),
			_ => new TuneStageRange( fullMin, fullMax )
		};
	}

	private float TuneStageMin( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax )
		=> GetTuneStageRange( fullMin, fullMax, profile, stockMin, stockMax ).Min;

	private float TuneStageMax( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax )
		=> GetTuneStageRange( fullMin, fullMax, profile, stockMin, stockMax ).Max;

	private float ClampTuneStageValue( float value, float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax )
	{
		var range = GetTuneStageRange( fullMin, fullMax, profile, stockMin, stockMax );
		return Math.Clamp( value, range.Min, range.Max );
	}

	private TuneStageRow[] GetTuneStageRows( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax, string format, string suffix = "", float displayMultiplier = 1f )
	{
		var rows = new System.Collections.Generic.List<TuneStageRow>( MaxTuneStage + 1 );
		string previousRange = null;
		for ( var stage = 0; stage <= MaxTuneStage; stage++ )
		{
			var range = GetTuneStageRangeForStage( fullMin, fullMax, profile, stockMin, stockMax, stage );
			var min = FormatTuneStageValue( range.Min * displayMultiplier, format, suffix );
			var max = FormatTuneStageValue( range.Max * displayMultiplier, format, suffix );
			var rangeText = $"{min} - {max}";
			if ( rangeText == previousRange )
				continue;

			rows.Add( new TuneStageRow( TuneStageLabels[stage], TuneStageCssClasses[stage], rangeText ) );
			previousRange = rangeText;
		}

		return rows.ToArray();
	}

	private static float GetMaxPowerStageMaxForStage( int stage ) => Math.Clamp( stage, 0, MaxTuneStage ) switch
	{
		0 => 120f,
		1 => 220f,
		2 => 380f,
		3 => 560f,
		4 => 750f,
		_ => VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMax
	};

	private float GetMaxPowerStageMax() => GetMaxPowerStageMaxForStage( GetActiveTuneStage() );

	private static string GetStageShortLabel( int stage ) => stage <= 0 ? "stock" : $"s{Math.Clamp( stage, 1, MaxTuneStage )}";

	private static string GetVehiclePresetShortLabel( string vehicleId ) => (vehicleId ?? "").Trim() switch
	{
		"lada2107" => "2107",
		"VeloxNeo" => "2108",
		"" => "car",
		var id => id
	};

	private TuneStageRow[] GetMaxPowerStageRows()
	{
		var rows = new TuneStageRow[MaxTuneStage + 1];
		for ( var stage = 0; stage <= MaxTuneStage; stage++ )
		{
			rows[stage] = new TuneStageRow( TuneStageLabels[stage], TuneStageCssClasses[stage], $"{VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin.ToString( "0" )} - {GetMaxPowerStageMaxForStage( stage ).ToString( "0" )} kW" );
		}

		return rows;
	}

	private RenderFragment TuneStageInfo( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax, string format, string suffix = "", float displayMultiplier = 1f )
	{
		return TuneStageInfoFromRows( GetTuneStageRows( fullMin, fullMax, profile, stockMin, stockMax, format, suffix, displayMultiplier ) );
	}

	private RenderFragment MaxPowerStageInfo()
	{
		return TuneStageInfoFromRows( GetMaxPowerStageRows() );
	}

	private RenderFragment TuneStageInfoFromRows( TuneStageRow[] rows )
	{
		if ( ActiveTab == 2 || ActiveTab == 3 )
			return builder => { };

		return builder =>
		{
			var seq = 0;
			builder.OpenElement( seq++, "div" );
			builder.AddAttribute( seq++, "class", "th-psd-wrap" );
			builder.OpenElement( seq++, "span" );
			builder.AddAttribute( seq++, "class", "th-psd-trigger" );
			builder.AddContent( seq++, "Show stages" );
			builder.CloseElement();
			builder.OpenElement( seq++, "div" );
			builder.AddAttribute( seq++, "class", "th-psd-dropdown" );

			foreach ( var row in rows )
			{
				builder.OpenElement( seq++, "div" );
				builder.AddAttribute( seq++, "class", $"th-psd-row {row.CssClass}" );
				builder.OpenElement( seq++, "span" );
				builder.AddAttribute( seq++, "class", "th-psd-name" );
				builder.AddContent( seq++, row.Label );
				builder.CloseElement();
				builder.OpenElement( seq++, "span" );
				builder.AddAttribute( seq++, "class", "th-psd-range" );
				builder.AddContent( seq++, row.Range );
				builder.CloseElement();
				builder.CloseElement();
			}

			builder.CloseElement();
			builder.CloseElement();
		};
	}

	private static string FormatTuneStageValue( float value, string format, string suffix )
		=> $"{value.ToString( format )}{suffix}";

	// ─── Suspension sliders (two-way bound via :bind in razor) ───────────────
	// Теперь по умолчанию используем индивидуальный тюн Лады 2107
	public float SliderSpring      { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.SpringStiffness;
	public float SliderRebound     { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.ReboundStiffness;
	public float SliderCompression { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.CompressionStiffness;
	public float SliderRideHeight  { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RestLengthMeters;
	public float SliderGrip        { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult;
	public float SliderPeakF       { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction;
	public float SliderPeakS       { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction;
	public float SliderHubDrop     { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.TraceHubDropMeters;
	public float SliderStiffnessOffset { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.StiffnessOffset;
	public float SliderRadius      { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RadiusMeters;
	public float SliderWidth       { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.WidthMeters;
	public float SliderRollingResistanceTorque { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RollingResistanceTorque;

	/// <summary> Масса кузова (кг), <see cref="VeloxNeoBase.Mass"/>. </summary>
	public float SliderChassisMass { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg;
	public float SliderDownforce { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength;
	public bool SwitchAntiRollBarEnabled { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.AntiRollBarEnabled;
	public bool SwitchCurbAssistEnabled { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.CurbAssistEnabled;
	public bool SwitchABSEnabled { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.ABSEnabled;
	public bool SwitchTCSEnabled { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.TCSEnabled;
	public float SliderMaxRollDegrees { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxRollDegrees;
	public float SliderMaxPitchDegrees { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxPitchDegrees;
	public float SliderMaxSteerAngle { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.MaxSteerAngleDeg;
	public float SliderCaster { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.CasterDeg;
	public float SliderGripBalance { get; set; }
	public float SliderBrakeForce { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.BrakeForce;
	public float SliderHandbrakeForce { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.HandbrakeForce;
	public Differential.DifferentialType SliderDiffType { get; set; } = Differential.DifferentialType.Open;
	public float SliderDiffBiasAB { get; set; } = 0.5f;
	public float SliderDiffStiffness { get; set; } = 0.5f;
	public float SliderDiffPowerRamp { get; set; } = 1f;
	public float SliderDiffCoastRamp { get; set; } = 0.5f;
	public float SliderDiffSlipTorque { get; set; } = 400f;

	// ─── Exterior ───────────────────────────────────────────────────────────
	public Color SliderBodyColor      { get; set; } = Color.Red;
	public float SliderBodyRoughness  { get; set; } = 1.65f;
	public float SliderBodyMetalness  { get; set; } = 0.558f;
	public bool  SwitchIsPearlescent  { get; set; } = false;

	public float SliderTintSteclo     { get; set; } = 0.7f;

	public Color SliderWheelsColor    { get; set; } = Color.White;
	public float SliderWheelsRoughness{ get; set; } = 1.0f;
	public float SliderWheelsMetalness{ get; set; } = 0.0f;
	public string LicensePlateTextDraft
	{
		get => _licensePlateTextDraft;
		set => _licensePlateTextDraft = VeloxNeoCar.NormalizeLicensePlateText( value );
	}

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
	public bool SwitchIsManualGearbox  { get; set; } = false;
	public bool SwitchIsSequential     { get; set; } = true;

	private float _sliderMaxPowerKw = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.MaxPowerKw;
	public float SliderMaxPowerKw
	{
		get => _sliderMaxPowerKw;
		set
		{
			var maxAllowed = GetMaxPowerStageMax();

			var clamped = Math.Clamp( value, VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin, maxAllowed );
			if ( _sliderMaxPowerKw != clamped )
			{
				_sliderMaxPowerKw = clamped;
				StateHasChanged();
			}
			else if ( value != clamped )
			{
				// Force UI update if native slider tried to go out of bounds
				StateHasChanged();
			}
		}
	}
	public float SliderRevLimiter      { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.RevLimiterRpm;
	public float SliderEngineInertia   { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.Inertia;
	public float SliderEngineLoss      { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.EngineLossPercent;
	public string SliderDrivetrain     { get; set; } = "RWD";
	public float SliderLossTorqueMult  { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.LossTorqueMult;
	public float SliderIdleRpm         { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.IdleRpm;

	public float SliderFinalGear       { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.FinalGearRatio;
	public float SliderShiftDuration   { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.ShiftDuration;
	public float SliderUpshiftRpm      { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.UpshiftRpm;
	public float SliderDownshiftRpm    { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.DownshiftRpm;

	public float SliderEngagementRpm   { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRpm;
	public float SliderEngagementRange { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRange;
	public float SliderThrottleOffset  { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm;
	public float SliderCreepTorque     { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.CreepTorqueNm;

	public float SliderFrontalCd       { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.FrontalCd;
	public float SliderSideCd          { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.SideCd;
	public float SliderMaxDownforceSpeed { get; set; } = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.MaxDownforceSpeed;

	public float SimpleSuspensionStiffness
	{
		get => PercentFromRange( SliderSpring, VeloxNeoTuneHudSuspensionRanges.SpringMin, VeloxNeoTuneHudSuspensionRanges.SpringMax );
		set
		{
			var t = PercentToT( value );
			SliderSpring = Lerp( VeloxNeoTuneHudSuspensionRanges.SpringMin, VeloxNeoTuneHudSuspensionRanges.SpringMax, t );
			SliderRebound = Lerp( VeloxNeoTuneHudSuspensionRanges.ReboundMin, VeloxNeoTuneHudSuspensionRanges.ReboundMax, t );
			SliderCompression = Lerp( VeloxNeoTuneHudSuspensionRanges.CompressionMin, VeloxNeoTuneHudSuspensionRanges.CompressionMax, t );
			SliderStiffnessOffset = Lerp( 0.85f, 1.18f, t );
		}
	}

	public float SimpleRideHeight
	{
		get => PercentFromRange( SliderRideHeight, VeloxNeoTuneHudSuspensionRanges.RideHeightMin, VeloxNeoTuneHudSuspensionRanges.RideHeightMax );
		set => SliderRideHeight = Lerp( VeloxNeoTuneHudSuspensionRanges.RideHeightMin, VeloxNeoTuneHudSuspensionRanges.RideHeightMax, PercentToT( value ) );
	}

	public float SimpleGrip
	{
		get => PercentFromRange( SliderGrip, 0.55f, 2.20f );
		set
		{
			var t = PercentToT( value );
			SliderGrip = Lerp( 0.55f, 2.20f, t );
			SliderPeakF = Lerp( 6000f, 22000f, t );
			SliderPeakS = Lerp( 9000f, 32000f, t );
		}
	}

	public float SimpleStability
	{
		get => PercentFromRange( SliderDownforce, 0f, 70f );
		set
		{
			var t = PercentToT( value );
			SliderDownforce = Lerp( 0f, 70f, t );
			SwitchAntiRollBarEnabled = t >= 0.35f;
			SwitchCurbAssistEnabled = t >= 0.65f;
			SliderMaxRollDegrees = Lerp( 65f, 18f, t );
			SliderMaxPitchDegrees = Lerp( 70f, 22f, t );
		}
	}

	public float SimpleDriftAngle
	{
		get => PercentFromRange( SliderMaxSteerAngle, 25f, 60f );
		set
		{
			var t = PercentToT( value );
			SliderMaxSteerAngle = Lerp( 25f, 60f, t );
			SliderCaster = Lerp( 10f, 35f, t );
			SliderGripBalance = Lerp( 0.25f, -0.35f, t );
		}
	}

	public float SimpleHandbrake
	{
		get => PercentFromRange( SliderHandbrakeForce, 15000f, 65000f );
		set
		{
			var t = PercentToT( value );
			SliderBrakeForce = Lerp( 3000f, 9000f, t );
			SliderHandbrakeForce = Lerp( 15000f, 65000f, t );
		}
	}

	public float SimpleGearing
	{
		get => PercentFromRange( SliderFinalGear, 2.4f, 5.8f );
		set
		{
			var t = PercentToT( value );
			SliderFinalGear = Lerp( 2.4f, 5.8f, t );
			SliderShiftDuration = Lerp( 0.35f, 0.12f, t );
			SliderUpshiftRpm = Lerp( 3500f, 9000f, t );
			SliderDownshiftRpm = Lerp( 1500f, 5500f, t );
		}
	}

	public float SimpleDifferentialLock
	{
		get => PercentFromRange( SliderDiffStiffness, 0.10f, 1f );
		set
		{
			var t = PercentToT( value );
			SliderDiffType = Differential.DifferentialType.LimitedSlip;
			SliderDiffBiasAB = 0.5f;
			SliderDiffStiffness = Lerp( 0.10f, 1f, t );
			SliderDiffPowerRamp = Lerp( 0.20f, 1f, t );
			SliderDiffCoastRamp = Lerp( 0.10f, 0.75f, t );
			SliderDiffSlipTorque = Lerp( 100f, 1600f, t );
		}
	}

	private string PresetNameDraft
	{
		get => _presetNameDraft;
		set => _presetNameDraft = value ?? "";
	}

	private float _prevSpring, _prevRebound, _prevCompression;
	private float _prevRideHeight, _prevGrip, _prevPeakF, _prevPeakS;
	private float _prevHubDrop, _prevStiffnessOffset, _prevRadius, _prevWidth;
	private float _prevRollingResistanceTorque;
	private float _prevChassisMass;
	private float _prevDownforce;
	private bool _prevSwitchAntiRollBarEnabled, _prevSwitchCurbAssistEnabled;
	private bool _prevSwitchABSEnabled, _prevSwitchTCSEnabled;
	private float _prevMaxRollDegrees, _prevMaxPitchDegrees;
	private float _prevMaxSteerAngle, _prevCaster, _prevGripBalance, _prevBrakeForce, _prevHandbrakeForce;
	private Differential.DifferentialType _prevDiffType;
	private float _prevDiffBiasAB, _prevDiffStiffness, _prevDiffPowerRamp, _prevDiffCoastRamp, _prevDiffSlipTorque;

	private string _prevDrivetrain;

	private bool _prevSwitchIsManualGearbox, _prevSwitchIsSequential;
	private float _prevMaxPowerKw, _prevRevLimiter, _prevEngineInertia, _prevEngineLoss, _prevLossTorqueMult, _prevIdleRpm;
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
	private string _licensePlateTextDraft = "";
	private string _prevLicensePlateText;

	private float _prevHornVolume, _prevEngineSfxVolume, _prevEngineSfxPitch, _prevRedlineMult;
	private float _prevWobbleFrequency, _prevWobbleStrength;
	private float _prevLayerHolostie, _prevLayerLowRev, _prevLayerMidRev, _prevLayerHighRev;
	private float _prevExteriorVolume;

	private int PresetSlotsUsed => _presetSlotData.Count( x => x is not null );

	// ─── Helpers ─────────────────────────────────────────────────────────────

	private static float PercentToT( float percent ) => Math.Clamp( percent / 100f, 0f, 1f );

	private static float PercentFromRange( float value, float min, float max )
	{
		if ( max <= min )
			return 0f;

		return Math.Clamp( (value - min) / (max - min), 0f, 1f ) * 100f;
	}

	private static float Lerp( float min, float max, float t ) => min + (max - min) * Math.Clamp( t, 0f, 1f );

	private static bool IsLada2107Chassis( VeloxNeoChassis c ) =>
		c is { IsValid: true } && VehicleCloudId.Resolve( c.GameObject ) == "lada2107";

	private void EnforceLicensePlateInputLimit()
	{
		if ( _licensePlateInput is null )
			return;

		var normalized = VeloxNeoCar.NormalizeLicensePlateText( _licensePlateInput.Text );
		if ( _licensePlateInput.Text == normalized )
			return;

		_licensePlateInput.Text = normalized;
		LicensePlateTextDraft = normalized;
	}

	private string LicensePlatePlaceholder
	{
		get
		{
			var c = ResolveChassis();
			if ( c is { IsValid: true } && c.Components.TryGet<VeloxNeoCar>( out var car, FindMode.EverythingInSelfAndAncestors ) )
				return car.PrefabLicensePlateText;

			return "";
		}
	}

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

		if ( !c.Components.TryGet<VeloxNeoVehicle>( out var vehicle ) || !vehicle.IsValid() )
			return "";

		return VehicleCloudId.Resolve( vehicle.GameObject );
	}

	private static bool ValueFitsTuneStage( float value, float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax, int stage )
	{
		var range = GetTuneStageRangeForStageStatic( fullMin, fullMax, profile, stockMin, stockMax, stage );
		return value >= range.Min - 0.001f && value <= range.Max + 0.001f;
	}

	private static TuneStageRange GetTuneStageRangeForStageStatic( float fullMin, float fullMax, TuneStageProfile profile, float stockMin, float stockMax, int stage )
	{
		stage = Math.Clamp( stage, 0, MaxTuneStage );
		stockMin = Math.Clamp( stockMin, fullMin, fullMax );
		stockMax = Math.Clamp( stockMax, fullMin, fullMax );

		return profile switch
		{
			TuneStageProfile.StageFree => new TuneStageRange( fullMin, fullMax ),
			TuneStageProfile.StageOneFull => stage >= 1
				? new TuneStageRange( fullMin, fullMax )
				: new TuneStageRange( stockMin, stockMax ),
			TuneStageProfile.ProgressiveMax => new TuneStageRange( fullMin, Lerp( stockMax, fullMax, stage / (float)MaxTuneStage ) ),
			TuneStageProfile.ProgressiveMin => new TuneStageRange( Lerp( stockMin, fullMin, stage / (float)MaxTuneStage ), fullMax ),
			_ => new TuneStageRange( fullMin, fullMax )
		};
	}

	private static int ComputeRequiredTuneStage( VehicleWheelTuneCloudDto tune )
	{
		if ( tune is null )
			return 0;

		for ( var stage = 0; stage <= MaxTuneStage; stage++ )
		{
			if ( !ValueFitsTuneStage( tune.ChassisMassKg ?? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg, VeloxNeoTuneHudSuspensionRanges.ChassisMassMin, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax, stage ) )
				continue;
			if ( !ValueFitsTuneStage( tune.GripMult, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeoTuneHudSuspensionRanges.GripMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult, stage ) )
				continue;
			if ( !ValueFitsTuneStage( tune.PeakForwardFriction, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeoTuneHudSuspensionRanges.PeakForwardMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction, stage ) )
				continue;
			if ( !ValueFitsTuneStage( tune.PeakSideFriction, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeoTuneHudSuspensionRanges.PeakSideMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction, stage ) )
				continue;
			if ( !ValueFitsTuneStage( tune.Downforce ?? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeoTuneHudSuspensionRanges.DownforceMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength, stage ) )
				continue;
			if ( !ValueFitsTuneStage( tune.MaxPowerKw ?? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.MaxPowerKw, VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin, GetMaxPowerStageMaxForStage( stage ), TuneStageProfile.StageFree, VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin, GetMaxPowerStageMaxForStage( stage ), stage ) )
				continue;

			if ( tune.DifferentialType == Differential.DifferentialType.LimitedSlip && stage < 3 )
				continue;
			if ( tune.DifferentialType == Differential.DifferentialType.Locked && stage < 1 )
				continue;

			return stage;
		}

		return MaxTuneStage;
	}

	private void SubmitTuneStatus()
	{
		if ( FindLocalPlayerData() is not { IsValid: true } pd )
			return;

		var vehicleId = GetCurrentVehicleId();
		if ( string.IsNullOrWhiteSpace( vehicleId ) )
			return;

		var stage = GetActiveTuneStage();
		if ( _lastSubmittedVehicleId == vehicleId && _lastSubmittedTuneStage == stage )
			return;

		_lastSubmittedVehicleId = vehicleId;
		_lastSubmittedTuneStage = stage;

		if ( !Networking.IsActive || Networking.IsHost )
		{
			pd.ActiveVehicleId = vehicleId;
			pd.ActiveTuneStage = stage;
			return;
		}

		pd.RpcSubmitTuneStatus( vehicleId, stage );
	}

	// ─── Tune stage methods ──────────────────────────────────────────────────

	public int GetOwnedStage()
	{
		if ( FindLocalPlayerData() is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return 0;
		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) || row?.VehicleTuneStages is null )
			return 0;
		var vid = GetCurrentVehicleId();
		if ( string.IsNullOrEmpty( vid ) )
			return 0;
		return row.VehicleTuneStages.TryGetValue( vid, out var stage ) ? Math.Clamp( stage, 0, MaxTuneStage ) : 0;
	}

	private int? GetSavedTuneStage( string vehicleId )
	{
		if ( string.IsNullOrEmpty( vehicleId ) )
			return null;
		if ( FindLocalPlayerData() is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return null;
		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) || row?.VehicleTunes is null )
			return null;
		if ( !row.VehicleTunes.TryGetValue( vehicleId, out var tune ) || tune?.TuneStage is null )
			return null;

		return Math.Clamp( tune.TuneStage.Value, 0, MaxTuneStage );
	}

	public int GetActiveTuneStage()
	{
		var vehicleId = GetCurrentVehicleId();
		var ownedStage = GetOwnedStage();
		var savedTuneStage = GetSavedTuneStage( vehicleId );
		if ( _activeTuneStageVehicleId != vehicleId )
		{
			_activeTuneStageVehicleId = vehicleId;
			_savedTuneStageAppliedForVehicle = false;
			_activeTuneStage = ownedStage;
		}

		if ( !_savedTuneStageAppliedForVehicle && savedTuneStage.HasValue )
		{
			_activeTuneStage = savedTuneStage.Value;
			_savedTuneStageAppliedForVehicle = true;
		}

		if ( _activeTuneStage < 0 || _activeTuneStage > ownedStage )
			_activeTuneStage = ownedStage;

		return Math.Clamp( _activeTuneStage, 0, ownedStage );
	}

	public async void SelectActiveTuneStage( int stage )
	{
		stage = Math.Clamp( stage, 0, GetOwnedStage() );
		if ( _activeTuneStage == stage )
			return;

		_activeTuneStage = stage;
		_savedTuneStageAppliedForVehicle = true;
		ClampSlidersToActiveTuneStage();
		ApplyToVehicle();
		SubmitTuneStatus();
		StateHasChanged();
		var ch = ResolveChassis();
		if ( ch is { IsValid: true } )
			await PushVehicleTuneToCloudAsync( ch );
		_tuneDirtyForCloud = false;
	}

	public static int GetStagePrice( int stage ) => stage >= 1 && stage <= MaxTuneStage ? StagePrices[stage] : 0;

	public string GetOwnedStageLabel()
	{
		var ownedStage = GetOwnedStage();
		var activeStage = GetActiveTuneStage();
		var ownedLabel = ownedStage == 0 ? "Stock" : $"Stage {ownedStage}";
		var activeLabel = activeStage == 0 ? "Stock" : $"Stage {activeStage}";
		return $"Owned: {ownedLabel} · Active: {activeLabel}";
	}

	private string GetStagePillState( int stage )
	{
		var ownedStage = GetOwnedStage();
		if ( GetActiveTuneStage() == stage )
			return "active";
		if ( stage <= ownedStage )
			return "owned";
		if ( stage == ownedStage + 1 )
			return "next";
		return "locked";
	}

	private string GetStagePillPriceLabel( int stage )
	{
		if ( stage == 0 )
			return GetActiveTuneStage() == 0 ? "Active" : "Free";
		if ( GetActiveTuneStage() == stage )
			return "Active";
		if ( GetOwnedStage() >= stage )
			return "Owned";
		return $"${GetStagePrice( stage ):N0}";
	}

	private void OnStagePillClicked( int stage )
	{
		if ( stage <= GetOwnedStage() )
		{
			SelectActiveTuneStage( stage );
			return;
		}

		if ( stage == GetOwnedStage() + 1 && !_isBuyingStage )
			BuyStage( stage );
	}

	private bool IsTuneStageUnlocked( int requiredStage ) => GetActiveTuneStage() >= requiredStage;

	private string GetStageUnlockLabel( int requiredStage ) => requiredStage <= 0 ? "Stock" : $"Stage {requiredStage}";

	private string StageLockedClass( int requiredStage ) => IsTuneStageUnlocked( requiredStage ) ? "" : "stage-locked";

	private string StageLockedSwitchClass( int requiredStage, bool enabled = true )
	{
		if ( !enabled )
			return "th-switch-row--disabled";
		return IsTuneStageUnlocked( requiredStage ) ? "" : "stage-locked";
	}

	private string StageLockedButtonClass( int requiredStage, bool isActive )
	{
		var activeClass = isActive ? "active" : "";
		var lockedClass = IsTuneStageUnlocked( requiredStage ) ? "" : "stage-locked";
		return $"{activeClass} {lockedClass}";
	}

	private Differential.DifferentialType GetEffectiveDiffType()
	{
		if ( SliderDiffType == Differential.DifferentialType.LimitedSlip && !IsTuneStageUnlocked( 3 ) )
			return Differential.DifferentialType.Open;
		if ( SliderDiffType == Differential.DifferentialType.Locked && !IsTuneStageUnlocked( 1 ) )
			return Differential.DifferentialType.Open;

		return SliderDiffType;
	}

	private string GetEffectiveDrivetrain()
	{
		if ( SliderDrivetrain == "AWD" && !IsTuneStageUnlocked( 3 ) )
			return "RWD";
		if ( SliderDrivetrain == "FWD" && !IsTuneStageUnlocked( 1 ) )
			return "RWD";

		return SliderDrivetrain;
	}

	private void ClampSlidersToActiveTuneStage()
	{
		SliderDrivetrain = GetEffectiveDrivetrain();
		SliderDiffType = GetEffectiveDiffType();
		if ( !SwitchIsManualGearbox )
			SwitchIsSequential = false;

		SliderChassisMass = ClampTuneStageValue( SliderChassisMass, VeloxNeoTuneHudSuspensionRanges.ChassisMassMin, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax );
		SliderRebound = ClampTuneStageValue( SliderRebound, VeloxNeoTuneHudSuspensionRanges.ReboundMin, VeloxNeoTuneHudSuspensionRanges.ReboundMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.ReboundMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.ReboundStiffness );
		SliderCompression = ClampTuneStageValue( SliderCompression, VeloxNeoTuneHudSuspensionRanges.CompressionMin, VeloxNeoTuneHudSuspensionRanges.CompressionMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.CompressionMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.CompressionStiffness );
		SliderHubDrop = ClampTuneStageValue( SliderHubDrop, VeloxNeoTuneHudSuspensionRanges.HubDropMin, VeloxNeoTuneHudSuspensionRanges.HubDropMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.HubDropMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.TraceHubDropMeters );
		SliderStiffnessOffset = ClampTuneStageValue( SliderStiffnessOffset, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMin, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.StiffnessOffset );
		SliderGrip = ClampTuneStageValue( SliderGrip, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeoTuneHudSuspensionRanges.GripMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult );
		SliderPeakF = ClampTuneStageValue( SliderPeakF, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeoTuneHudSuspensionRanges.PeakForwardMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction );
		SliderPeakS = ClampTuneStageValue( SliderPeakS, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeoTuneHudSuspensionRanges.PeakSideMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction );
		SliderRollingResistanceTorque = ClampTuneStageValue( SliderRollingResistanceTorque, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMin, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RollingResistanceTorque );
		SliderBrakeForce = ClampTuneStageValue( SliderBrakeForce, VeloxNeoTuneHudSuspensionRanges.BrakeForceMin, VeloxNeoTuneHudSuspensionRanges.BrakeForceMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.BrakeForceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.BrakeForce );
		SliderHandbrakeForce = ClampTuneStageValue( SliderHandbrakeForce, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMin, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.HandbrakeForce );
		SliderDiffStiffness = ClampTuneStageValue( SliderDiffStiffness, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMin, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMin, 0.5f );
		SliderDiffPowerRamp = ClampTuneStageValue( SliderDiffPowerRamp, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, VeloxNeoTuneHudSuspensionRanges.DiffRampMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, 1f );
		SliderDiffCoastRamp = ClampTuneStageValue( SliderDiffCoastRamp, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, VeloxNeoTuneHudSuspensionRanges.DiffRampMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, 0.5f );
		SliderDiffSlipTorque = ClampTuneStageValue( SliderDiffSlipTorque, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMin, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMin, 400f );
		SliderDownforce = ClampTuneStageValue( SliderDownforce, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeoTuneHudSuspensionRanges.DownforceMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength );
		SliderMaxRollDegrees = ClampTuneStageValue( SliderMaxRollDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMin, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax, TuneStageProfile.StageOneFull, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxRollDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax );
		SliderMaxPitchDegrees = ClampTuneStageValue( SliderMaxPitchDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMin, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax, TuneStageProfile.StageOneFull, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxPitchDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax );

		SliderMaxPowerKw = Math.Clamp( SliderMaxPowerKw, VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin, GetMaxPowerStageMax() );
		SliderRevLimiter = ClampTuneStageValue( SliderRevLimiter, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMin, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.RevLimiterRpm );
		SliderEngineInertia = ClampTuneStageValue( SliderEngineInertia, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMin, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.Inertia, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMax );
		SliderEngineLoss = ClampTuneStageValue( SliderEngineLoss, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMin, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.EngineLossPercent, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMax );
		SliderLossTorqueMult = ClampTuneStageValue( SliderLossTorqueMult, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMin, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.LossTorqueMult, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMax );
		SliderIdleRpm = ClampTuneStageValue( SliderIdleRpm, VeloxNeoTuneHudPowertrainRanges.IdleRpmMin, VeloxNeoTuneHudPowertrainRanges.IdleRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.IdleRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.IdleRpm );
		SliderFinalGear = ClampTuneStageValue( SliderFinalGear, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMin, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.FinalGearRatio );
		SliderShiftDuration = ClampTuneStageValue( SliderShiftDuration, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMin, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.ShiftDuration, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMax );
		SliderEngagementRpm = ClampTuneStageValue( SliderEngagementRpm, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMin, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRpm );
		SliderEngagementRange = ClampTuneStageValue( SliderEngagementRange, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMin, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRange );
		SliderThrottleOffset = ClampTuneStageValue( SliderThrottleOffset, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMin, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm );
		SliderCreepTorque = ClampTuneStageValue( SliderCreepTorque, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMin, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.CreepTorqueNm );
		SliderFrontalCd = ClampTuneStageValue( SliderFrontalCd, VeloxNeoTuneHudPowertrainRanges.FrontalCdMin, VeloxNeoTuneHudPowertrainRanges.FrontalCdMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.FrontalCd, VeloxNeoTuneHudPowertrainRanges.FrontalCdMax );
		SliderSideCd = ClampTuneStageValue( SliderSideCd, VeloxNeoTuneHudPowertrainRanges.SideCdMin, VeloxNeoTuneHudPowertrainRanges.SideCdMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.SideCd, VeloxNeoTuneHudPowertrainRanges.SideCdMax );
		SliderMaxDownforceSpeed = ClampTuneStageValue( SliderMaxDownforceSpeed, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMin, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.MaxDownforceSpeed, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMax );
	}

	public async void BuyStage( int stage )
	{
		if ( _isBuyingStage || stage < 1 || stage > MaxTuneStage )
			return;
		if ( stage != GetOwnedStage() + 1 )
			return;

		if ( FindLocalPlayerData() is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		var vid = GetCurrentVehicleId();
		if ( string.IsNullOrEmpty( vid ) )
			return;

		var price = GetStagePrice( stage );
		if ( pd.Money < price )
		{
			ShowStagePurchaseError( $"Not enough money for Stage {stage}" );
			return;
		}

		_isBuyingStage = true;
		_stagePurchaseMessage = "";
		_stagePurchaseMessageIsError = false;
		_pendingStagePurchasePreviousMoney = pd.Money;
		var previousActiveStage = _activeTuneStage;
		var hadSnapshotRow = PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var snapshotRow ) && snapshotRow is not null;
		var previousOwnedStage = 0;
		var hadPreviousStage = hadSnapshotRow
			&& snapshotRow.VehicleTuneStages is not null
			&& snapshotRow.VehicleTuneStages.TryGetValue( vid, out previousOwnedStage );

		ApplyLocalMoney( pd, pd.Money - price );
		SetLocalOwnedStage( pd.SteamId, vid, stage );
		HudPainterExtensions.NotifyMoneySpent( price );
		ClearStagePurchaseMessage();
		_activeTuneStage = stage;
		ClampSlidersToActiveTuneStage();
		ApplyToVehicle();
		SubmitTuneStatus();
		StateHasChanged();

		var purchased = await PlayerVehicleCloudSync.PurchaseTuneStageAsync( pd.SteamId, vid, stage );
		await GameTask.MainThread();

		_isBuyingStage = false;
		if ( !purchased )
		{
			ApplyLocalMoney( pd, _pendingStagePurchasePreviousMoney );
			RestoreLocalOwnedStage( pd.SteamId, vid, hadSnapshotRow, hadPreviousStage, previousOwnedStage );
			_activeTuneStage = previousActiveStage;
			ClampSlidersToActiveTuneStage();
			ApplyToVehicle();
			SubmitTuneStatus();
			ShowStagePurchaseError( $"Stage {stage} purchase failed" );
			StateHasChanged();
			return;
		}

		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var purchasedRow ) && purchasedRow is not null )
			ApplyLocalMoney( pd, purchasedRow.Money );
		if ( Networking.IsActive && !Networking.IsHost )
			pd.RpcRefreshMoneyFromCloud();

		StateHasChanged();
	}

	private static void ApplyLocalMoney( PlayerData pd, long money )
	{
		if ( pd is not { IsValid: true } )
			return;

		pd.Money = Math.Max( 0, money );
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) && row is not null )
			row.Money = pd.Money;
	}

	private static void SetLocalOwnedStage( long steamId, string vehicleId, int stage )
	{
		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row ) || row is null )
		{
			row = new PlayerStatsHttp.PlayerLocalStatsData { SteamId = steamId };
			PlayerStatsHttp.LastSnapshot[steamId] = row;
		}

		row.VehicleTuneStages ??= new System.Collections.Generic.Dictionary<string, int>( StringComparer.Ordinal );
		row.VehicleTuneStages[vehicleId] = Math.Max( row.VehicleTuneStages.TryGetValue( vehicleId, out var owned ) ? owned : 0, stage );
	}

	private static void RestoreLocalOwnedStage( long steamId, string vehicleId, bool hadSnapshotRow, bool hadPreviousStage, int previousOwnedStage )
	{
		if ( !hadSnapshotRow )
		{
			PlayerStatsHttp.LastSnapshot.Remove( steamId );
			return;
		}

		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row ) || row is null )
			return;

		if ( hadPreviousStage )
		{
			row.VehicleTuneStages ??= new System.Collections.Generic.Dictionary<string, int>( StringComparer.Ordinal );
			row.VehicleTuneStages[vehicleId] = previousOwnedStage;
			return;
		}

		row.VehicleTuneStages?.Remove( vehicleId );
	}

	private void ShowStagePurchaseError( string message )
	{
		_stagePurchaseMessage = message;
		_stagePurchaseMessageIsError = true;
		Sound.Play( TuneStagePurchaseFailSoundPath );
		StateHasChanged();
	}

	private void ClearStagePurchaseMessage()
	{
		_stagePurchaseMessage = "";
		_stagePurchaseMessageIsError = false;
	}

	private void SyncPresetSlotsFromCloud()
	{
		Array.Fill( _presetSlotData, null );
		Array.Fill( _presetSlotNames, "" );

		if ( FindLocalPlayerData() is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) || row is null )
		{
			FetchPresetSlotsFromCloud( pd.SteamId );
			return;
		}
		foreach ( var preset in (row.VehicleTunePresets ?? Enumerable.Empty<VehicleTunePresetCloudDto>())
			.Where( p => p is not null && p.Slot >= 1 && p.Slot <= PresetSlotLimit )
			.OrderBy( p => p.Slot )
			.ThenBy( p => p.VehicleId, StringComparer.Ordinal )
			.Take( PresetSlotLimit ) )
		{
			var slotIndex = preset.Slot - 1;
			_presetSlotData[slotIndex] = preset;
			_presetSlotNames[slotIndex] = preset.Name ?? "";
		}

		TryMigrateLegacyActiveTuneToPreset( pd.SteamId, row );
	}

	private void TryMigrateLegacyActiveTuneToPreset( long steamId, PlayerStatsHttp.PlayerLocalStatsData row )
	{
		if ( _legacyCloudTunePresetMigrationAttempted || row is null )
			return;

		_legacyCloudTunePresetMigrationAttempted = true;

		var vehicleId = GetCurrentVehicleId();
		if ( string.IsNullOrWhiteSpace( vehicleId ) )
			return;
		if ( row.VehicleTunes is null || !row.VehicleTunes.TryGetValue( vehicleId, out var activeTune ) || activeTune is null )
			return;
		if ( activeTune.TuneStage.HasValue )
			return;
		if ( _presetSlotData.Any( p => p is not null
			&& string.Equals( p.VehicleId, vehicleId, StringComparison.Ordinal )
			&& string.Equals( p.Name, "saved_tune", StringComparison.OrdinalIgnoreCase ) ) )
			return;

		var emptyIndex = Array.FindIndex( _presetSlotData, x => x is null );
		if ( emptyIndex < 0 )
			return;

		var preset = new VehicleTunePresetCloudDto
		{
			VehicleId = vehicleId,
			Slot = emptyIndex + 1,
			Name = "saved_tune",
			TuneStage = null,
			Tune = activeTune
		};

		_presetSlotData[emptyIndex] = preset;
		_presetSlotNames[emptyIndex] = preset.Name;

		_ = PlayerVehicleCloudSync.PushVehicleTunePresetsAsync(
			steamId,
			_presetSlotData.Where( x => x is not null )
		);
	}

	private void FetchPresetSlotsFromCloud( long steamId )
	{
		if ( _presetSlotsFetchInFlight || !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		_ = FetchPresetSlotsFromCloudAsync( steamId );
	}

	private async Task FetchPresetSlotsFromCloudAsync( long steamId )
	{
		_presetSlotsFetchInFlight = true;
		var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( steamId );
		await GameTask.MainThread();

		_presetSlotsFetchInFlight = false;
		if ( !result.Success || TuneHud == 0 )
			return;
		if ( result.Row is null )
			return;

		SyncPresetSlotsFromCloud();
		StateHasChanged();
	}

	private static PlayerData FindLocalPlayerData()
	{
		var fromPlayer = Player.FindLocalPlayer()?.PlayerData;
		if ( fromPlayer is { IsValid: true } )
			return fromPlayer;

		return PlayerData.All.FirstOrDefault( pd => pd is { IsValid: true } && pd.IsMe );
	}

	private int GetFirstUsedPresetSlot()
	{
		for ( var i = 0; i < PresetSlotLimit; i++ )
		{
			if ( _presetSlotData[i] is not null )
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

		if ( !c.Components.TryGet<VeloxNeoVehicle>( out var vehicle ) || !vehicle.IsValid() )
			return;

		// Preset reads chassis; HUD sliders reach chassis via Apply.
		if ( !c.IsProxy )
			ApplyToVehicle();

		c.WheelTuneAll ??= new VeloxNeoWheelTuneData();
		c.PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		c.VehicleSoundTune ??= new VeloxNeoVehicleSoundTuneData();
		c.Components.TryGet<VeloxNeoCar>( out var presetCar, FindMode.EverythingInSelfAndAncestors );
		c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var presetRadio, FindMode.EverythingInSelfAndAncestors );

		var tune = VehicleWheelTuneCloudApply.FromVehicle( c.WheelTuneAll, c.PowertrainTune, c.VehicleSoundTune, presetCar, presetRadio, c );
		tune.TuneStage = GetActiveTuneStage();
		var computedStage = ComputeRequiredTuneStage( tune );

		var preset = new VehicleTunePresetCloudDto
		{
			VehicleId = VehicleCloudId.Resolve( vehicle.GameObject ),
			Slot = slotIndex + 1,
			Name = name,
			TuneStage = computedStage,
			Tune = tune
		};

		_presetSlotData[slotIndex] = preset;
		_presetSlotNames[slotIndex] = name;
		_selectedPresetSlot = slotIndex;
		_presetMode = PresetModeLoad;
		_presetLoadDropdownOpen = true;

		if ( FindLocalPlayerData() is not { IsValid: true } pd || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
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
		if ( _presetSlotData[slotIndex] is null )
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
		if ( p.TuneStage.HasValue )
		{
			var presetStage = Math.Clamp( p.TuneStage.Value, 0, MaxTuneStage );
			if ( presetStage > GetOwnedStage() )
				return;
			_activeTuneStage = presetStage;
		}

		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
			return;
		if ( !c.Components.TryGet<VeloxNeoVehicle>( out var vehicle ) || !vehicle.IsValid() )
			return;

		c.WheelTuneAll ??= new VeloxNeoWheelTuneData();
		c.PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		c.VehicleSoundTune ??= new VeloxNeoVehicleSoundTuneData();
		c.Components.TryGet<VeloxNeoCar>( out var loadCar, FindMode.EverythingInSelfAndAncestors );
		c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var loadRadio, FindMode.EverythingInSelfAndAncestors );
		VehicleWheelTuneCloudApply.CopyTo( p.Tune, c.WheelTuneAll, c.PowertrainTune, c.VehicleSoundTune, loadCar, loadRadio, c );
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

		return string.IsNullOrWhiteSpace( preset.Name ) ? "Unnamed preset" : preset.Name.Trim();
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

		var vehicleId = GetVehiclePresetShortLabel( preset.VehicleId );
		var stage = preset.TuneStage ?? preset.Tune?.TuneStage;
		return stage.HasValue ? $"{vehicleId} · {GetStageShortLabel( stage.Value )}" : $"{vehicleId} · legacy";
	}

	private void UpdateScrollbarThumb()
	{
		if ( _slidersScrollPanel is not { IsValid: true } || _scrollRailPanel is not { IsValid: true } || _scrollThumbPanel is not { IsValid: true } )
			return;

		// ScrollSize.y = overflow (total_content - visible), не полная высота контента.
		var scroll = _slidersScrollPanel;
		var overflowH = scroll.ScrollSize.y;
		var trackH = _scrollRailPanel.Box.RectInner.Height * _scrollRailPanel.ScaleFromScreen;

		if ( overflowH <= 0.5f || trackH <= 2f )
		{
			_scrollRailPanel.Style.Opacity = 0f;
			_scrollThumbPanel.Style.Display = DisplayMode.None;
			return;
		}

		_scrollRailPanel.Style.Opacity = 1f;
		_scrollThumbPanel.Style.Display = DisplayMode.Flex;

		var viewH = scroll.Box.RectInner.Height * scroll.ScaleFromScreen;
		var scrollY = Math.Abs( scroll.ScrollOffset.y );
		var t = Math.Clamp( scrollY / overflowH, 0f, 1f );

		// viewH / (overflow + viewH) = viewH / total_content_height
		var viewRatio = viewH / (overflowH + viewH);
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
		var maxScroll = scroll.ScrollSize.y;
		var railH = _scrollRailPanel.Box.RectInner.Height * _scrollRailPanel.ScaleFromScreen;

		if ( maxScroll <= 0.01f || railH <= 1f )
			return;

		var fraction = Math.Clamp( me.LocalPosition.y / railH, 0f, 1f );

		var off = scroll.ScrollOffset;
		scroll.ScrollOffset = new Vector2( off.x, fraction * maxScroll );
	}

	/// <summary>Только машина, в которой сидит локальный игрок (без произвольного шасси со сцены).</summary>
	public static VeloxNeoChassis ResolveChassisFromLocalDriver()
	{
		var pl = Player.FindLocalPlayer();
		if ( pl is not { IsValid: true } || !pl.Controller.IsValid() )
			return null;
		for ( var go = pl.Controller.GameObject; go.IsValid(); go = go.Parent )
		{
			if ( go.Components.TryGet<VeloxNeoVehicle>( out var v )
			     && v.Controller is VeloxNeoChassis ch && ch.IsValid() )
				return ch;
		}

		return null;
	}

	/// <summary> То же иерархией, что и <see cref="ResolveChassisFromLocalDriver"/> — подходит и водителю, и пассажиру. </summary>
	public static VeloxNeoChassis ResolveChassisFromLocalOccupant()
	{
		if ( !VeloxNeoRaceRecords.TryGetLocalOccupiedVeloxVehicle( out var v ) || !v.IsValid() )
			return null;
		return v.Controller as VeloxNeoChassis;
	}

	public static VeloxNeoChassis ResolveChassis()
	{
		var fromDriver = ResolveChassisFromLocalDriver();
		if ( fromDriver is not null )
			return fromDriver;
		return Game.ActiveScene?.GetAllComponents<VeloxNeoChassis>().FirstOrDefault();
	}

	// ─── Slider state ─────────────────────────────────────────────────────────

	private void PullFromChassis()
	{
		var c      = ResolveChassis();
		var hasTune = c is { IsValid: true } && c.WheelTuneAll is not null;
		var w      = hasTune ? c.WheelTuneAll : null;

		var isLada = IsLada2107Chassis( c );
		SliderSpring      = hasTune ? w.SpringStiffness      : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.SpringStiffness : VeloxNeoTune.Wheel.SpringStiffness);
		SliderRebound     = hasTune ? w.ReboundStiffness     : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.ReboundStiffness : VeloxNeoTune.Wheel.ReboundStiffness);
		SliderCompression = hasTune ? w.CompressionStiffness : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.CompressionStiffness : VeloxNeoTune.Wheel.CompressionStiffness);
		SliderRideHeight  = hasTune ? w.RestLength           : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RestLengthMeters : VeloxNeoTune.Wheel.RestLengthMeters);
		SliderGrip        = hasTune ? w.GripMult             : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult : VeloxNeoTune.Wheel.GripMult);
		SliderPeakF       = hasTune ? w.PeakForwardFriction  : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction : VeloxNeoTune.Wheel.PeakForwardFriction);
		SliderPeakS       = hasTune ? w.PeakSideFriction     : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction : VeloxNeoTune.Wheel.PeakSideFriction);
		SliderHubDrop     = hasTune ? w.TraceHubDropMeters   : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.TraceHubDropMeters : VeloxNeoTune.Wheel.TraceHubDropMeters);
		SliderStiffnessOffset = hasTune ? w.StiffnessOffset  : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.StiffnessOffset : VeloxNeoTune.Wheel.StiffnessOffset);
		SliderRadius      = hasTune ? w.Radius               : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RadiusMeters : VeloxNeoTune.Wheel.RadiusMeters);
		SliderWidth       = hasTune ? w.Width                : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.WidthMeters : VeloxNeoTune.Wheel.WidthMeters);
		SliderRollingResistanceTorque = hasTune ? w.RollingResistanceTorque : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RollingResistanceTorque : VeloxNeoTune.Wheel.RollingResistanceTorque);

		SliderChassisMass = c is { IsValid: true }
			? c.Mass
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg : VeloxNeoTune.Chassis.MassKg);
		SliderDownforce = c is { IsValid: true }
			? c.Downforce
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength : VeloxNeoTune.Downforce.Strength);
		SwitchAntiRollBarEnabled = c is { IsValid: true }
			? c.AntiRollBarEnabled
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.AntiRollBarEnabled : VeloxNeoTune.Downforce.AntiRollBarEnabled);
		SwitchCurbAssistEnabled = c is { IsValid: true }
			? c.CurbAssistEnabled
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.CurbAssistEnabled : VeloxNeoTune.Downforce.CurbAssistEnabled);
		SwitchABSEnabled = VeloxNeoChassis.UseABS;
		SwitchTCSEnabled = VeloxNeoChassis.UseTCS;
		SliderMaxRollDegrees = c is { IsValid: true }
			? c.MaxRollDegrees
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxRollDegrees : VeloxNeoTune.Downforce.MaxRollDegrees);
		SliderMaxPitchDegrees = c is { IsValid: true }
			? c.MaxPitchDegrees
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxPitchDegrees : VeloxNeoTune.Downforce.MaxPitchDegrees);
		SliderMaxSteerAngle = c is { IsValid: true }
			? c.MaxSteerAngle
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.MaxSteerAngleDeg : VeloxNeoTune.Steering.MaxSteerAngleDeg);
		SliderCaster = c is { IsValid: true }
			? c.Caster
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.CasterDeg : VeloxNeoTune.Steering.CasterDeg);
		SliderGripBalance = c is { IsValid: true }
			? -c.GripOffset
			: 0f;
		SliderBrakeForce = c is { IsValid: true }
			? c.BrakeForce
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.BrakeForce : VeloxNeoTune.Brakes.BrakeForce);
		SliderHandbrakeForce = c is { IsValid: true }
			? c.HandbrakeForce
			: (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.HandbrakeForce : VeloxNeoTune.Brakes.HandbrakeForce);

		var hasPowertrain = c is { IsValid: true } && c.PowertrainTune is not null;
		var pt = hasPowertrain ? c.PowertrainTune : null;

		if ( c is { IsValid: true } && c.MotorWheels != null )
		{
			int frontCount = c.MotorWheels.Count( w => w.IsFront );
			int rearCount = c.MotorWheels.Count( w => !w.IsFront );
			
			if ( frontCount > 0 && rearCount > 0 ) SliderDrivetrain = "AWD";
			else if ( frontCount > 0 ) SliderDrivetrain = "FWD";
			else SliderDrivetrain = "RWD";
		}

		SwitchIsManualGearbox = hasPowertrain ? pt.TransmissionType == Transmission.TransmissionShiftType.Manual : false;
		SwitchIsSequential = hasPowertrain ? pt.IsSequential : true;
		SliderMaxPowerKw = hasPowertrain ? pt.MaxPowerKw : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.MaxPowerKw : VeloxNeoTune.Motor.MaxPowerKw);
		SliderRevLimiter = hasPowertrain ? pt.RevLimiterRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.RevLimiterRpm : VeloxNeoTune.Motor.RevLimiterRpm);
		SliderEngineInertia = hasPowertrain ? pt.EngineInertia : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.Inertia : VeloxNeoTune.Motor.Inertia);
		SliderEngineLoss = hasPowertrain ? pt.EngineLossPercent : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.EngineLossPercent : VeloxNeoTune.Motor.EngineLossPercent);
		SliderLossTorqueMult = hasPowertrain ? pt.LossTorqueMult : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.LossTorqueMult : 1f);
		SliderIdleRpm = hasPowertrain ? pt.IdleRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.IdleRpm : VeloxNeoTune.Motor.IdleRpm);

		SliderFinalGear = hasPowertrain ? pt.FinalGearRatio : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.FinalGearRatio : VeloxNeoTune.Gearbox.FinalGearRatio);
		SliderShiftDuration = hasPowertrain ? pt.ShiftDuration : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.ShiftDuration : VeloxNeoTune.Gearbox.ShiftDuration);
		SliderUpshiftRpm = hasPowertrain ? pt.UpshiftRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.UpshiftRpm : VeloxNeoTune.Gearbox.UpshiftRpm);
		SliderDownshiftRpm = hasPowertrain ? pt.DownshiftRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.DownshiftRpm : VeloxNeoTune.Gearbox.DownshiftRpm);

		SliderEngagementRpm = hasPowertrain ? pt.EngagementRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRpm : VeloxNeoTune.Coupling.EngagementRpm);
		SliderEngagementRange = hasPowertrain ? pt.EngagementRange : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRange : VeloxNeoTune.Coupling.EngagementRange);
		SliderThrottleOffset = hasPowertrain ? pt.ThrottleEngagementOffsetRpm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm : VeloxNeoTune.Coupling.ThrottleEngagementOffsetRpm);
		SliderCreepTorque = hasPowertrain ? pt.CreepTorqueNm : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.CreepTorqueNm : VeloxNeoTune.Coupling.CreepTorqueNm);

		SliderFrontalCd = hasPowertrain ? pt.FrontalCd : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.FrontalCd : VeloxNeoTune.Aero.FrontalCd);
		SliderSideCd = hasPowertrain ? pt.SideCd : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.SideCd : VeloxNeoTune.Aero.SideCd);
		SliderMaxDownforceSpeed = hasPowertrain ? pt.MaxDownforceSpeed : (isLada ? VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.MaxDownforceSpeed : VeloxNeoTune.Aero.MaxDownforceSpeed);

		if ( c is { IsValid: true } && c.Differential is { IsValid: true } )
		{
			SliderDiffType = c.Differential.Type;
			SliderDiffBiasAB = c.Differential.BiasAB;
			SliderDiffStiffness = c.Differential.Stiffness;
			SliderDiffPowerRamp = c.Differential.PowerRamp;
			SliderDiffCoastRamp = c.Differential.CoastRamp;
			SliderDiffSlipTorque = c.Differential.SlipTorque;
		}
		else
		{
			SliderDiffType = Differential.DifferentialType.Open;
			SliderDiffBiasAB = 0.5f;
			SliderDiffStiffness = 0.5f;
			SliderDiffPowerRamp = 1f;
			SliderDiffCoastRamp = 0.5f;
			SliderDiffSlipTorque = 400f;
		}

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

		if ( c is { IsValid: true } && c.Components.TryGet<VeloxNeoCar>( out var car, FindMode.EverythingInSelfAndAncestors ) )
		{
			SliderBodyColor = car.BaseBodyColor;
			SliderBodyRoughness = car.BodyRoughness;
			SliderBodyMetalness = car.BodyMetalness;
			SliderBodyPaintFade = car.BodyPaintFade;
			SwitchIsPearlescent = car.Material == VeloxNeo.MaterialTypes.Pearlescent;

			SliderTintSteclo = car.GlassTint.a;

			SliderWheelsColor = car.WheelsColor;
			SliderWheelsRoughness = car.WheelsRoughness;
			SliderWheelsMetalness = car.WheelsMetalness;
			LicensePlateTextDraft = car.EffectiveLicensePlateText;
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
		_prevRollingResistanceTorque = SliderRollingResistanceTorque;
		_prevChassisMass = SliderChassisMass;
		_prevDownforce = SliderDownforce;
		_prevSwitchAntiRollBarEnabled = SwitchAntiRollBarEnabled;
		_prevSwitchCurbAssistEnabled = SwitchCurbAssistEnabled;
		_prevSwitchABSEnabled = SwitchABSEnabled;
		_prevSwitchTCSEnabled = SwitchTCSEnabled;
		_prevMaxRollDegrees = SliderMaxRollDegrees;
		_prevMaxPitchDegrees = SliderMaxPitchDegrees;
		_prevMaxSteerAngle = SliderMaxSteerAngle;
		_prevCaster = SliderCaster;
		_prevGripBalance = SliderGripBalance;
		_prevBrakeForce = SliderBrakeForce;
		_prevHandbrakeForce = SliderHandbrakeForce;
		_prevDiffType = SliderDiffType;
		_prevDiffBiasAB = SliderDiffBiasAB;
		_prevDiffStiffness = SliderDiffStiffness;
		_prevDiffPowerRamp = SliderDiffPowerRamp;
		_prevDiffCoastRamp = SliderDiffCoastRamp;
		_prevDiffSlipTorque = SliderDiffSlipTorque;

		_prevDrivetrain = SliderDrivetrain;
		_prevSwitchIsManualGearbox = SwitchIsManualGearbox;
		_prevSwitchIsSequential = SwitchIsSequential;
		_prevMaxPowerKw = SliderMaxPowerKw;
		_prevRevLimiter = SliderRevLimiter;
		_prevEngineInertia = SliderEngineInertia;
		_prevEngineLoss = SliderEngineLoss;
		_prevLossTorqueMult = SliderLossTorqueMult;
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
		_prevLicensePlateText = LicensePlateTextDraft;
		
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
		MathF.Abs( SliderRollingResistanceTorque - _prevRollingResistanceTorque ) > 0.1f ||
		MathF.Abs( SliderChassisMass - _prevChassisMass ) > 0.1f ||
		MathF.Abs( SliderDownforce - _prevDownforce ) > 0.1f ||
		SwitchAntiRollBarEnabled != _prevSwitchAntiRollBarEnabled ||
		SwitchCurbAssistEnabled != _prevSwitchCurbAssistEnabled ||
		SwitchABSEnabled != _prevSwitchABSEnabled ||
		SwitchTCSEnabled != _prevSwitchTCSEnabled ||
		MathF.Abs( SliderMaxRollDegrees - _prevMaxRollDegrees ) > 0.1f ||
		MathF.Abs( SliderMaxPitchDegrees - _prevMaxPitchDegrees ) > 0.1f ||
		MathF.Abs( SliderMaxSteerAngle - _prevMaxSteerAngle ) > 0.1f ||
		MathF.Abs( SliderCaster - _prevCaster ) > 0.1f ||
		MathF.Abs( SliderGripBalance - _prevGripBalance ) > 0.001f ||
		MathF.Abs( SliderBrakeForce - _prevBrakeForce ) > 0.1f ||
		MathF.Abs( SliderHandbrakeForce - _prevHandbrakeForce ) > 0.1f ||
		SliderDiffType != _prevDiffType ||
		MathF.Abs( SliderDiffBiasAB - _prevDiffBiasAB ) > 0.001f ||
		MathF.Abs( SliderDiffStiffness - _prevDiffStiffness ) > 0.001f ||
		MathF.Abs( SliderDiffPowerRamp - _prevDiffPowerRamp ) > 0.001f ||
		MathF.Abs( SliderDiffCoastRamp - _prevDiffCoastRamp ) > 0.001f ||
		MathF.Abs( SliderDiffSlipTorque - _prevDiffSlipTorque ) > 0.1f ||
		SliderDrivetrain != _prevDrivetrain ||
		SwitchIsManualGearbox != _prevSwitchIsManualGearbox ||
		SwitchIsSequential != _prevSwitchIsSequential ||
		MathF.Abs( SliderMaxPowerKw - _prevMaxPowerKw ) > 0.1f ||
		MathF.Abs( SliderRevLimiter - _prevRevLimiter ) > 1f ||
		MathF.Abs( SliderEngineInertia - _prevEngineInertia ) > 0.001f ||
		MathF.Abs( SliderEngineLoss - _prevEngineLoss ) > 0.001f ||
		MathF.Abs( SliderLossTorqueMult - _prevLossTorqueMult ) > 0.001f ||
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
		LicensePlateTextDraft != _prevLicensePlateText ||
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
		_selectedDefaultPreset = null;

		var c = ResolveChassis();
		if ( c is not { IsValid: true } || c.IsProxy )
			return;

		c.Mass = ClampTuneStageValue( SliderChassisMass, VeloxNeoTuneHudSuspensionRanges.ChassisMassMin, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg, VeloxNeoTuneHudSuspensionRanges.ChassisMassMax );
		c.Downforce = ClampTuneStageValue( SliderDownforce, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeoTuneHudSuspensionRanges.DownforceMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.DownforceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength );
		c.AntiRollBarEnabled = SwitchAntiRollBarEnabled;
		c.CurbAssistEnabled = SwitchAntiRollBarEnabled && SwitchCurbAssistEnabled;
		VeloxNeoChassis.UseABS = IsTuneStageUnlocked( 1 ) && SwitchABSEnabled;
		VeloxNeoChassis.UseTCS = IsTuneStageUnlocked( 1 ) && SwitchTCSEnabled;
		c.MaxRollDegrees = ClampTuneStageValue( SliderMaxRollDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMin, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax, TuneStageProfile.StageOneFull, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxRollDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax );
		c.MaxPitchDegrees = ClampTuneStageValue( SliderMaxPitchDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMin, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax, TuneStageProfile.StageOneFull, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxPitchDegrees, VeloxNeoTuneHudSuspensionRanges.BodyAngleLimitMax );
		c.MaxSteerAngle = Math.Clamp( SliderMaxSteerAngle, VeloxNeoTuneHudSuspensionRanges.MaxSteerAngleMin, VeloxNeoTuneHudSuspensionRanges.MaxSteerAngleMax );
		c.Caster = Math.Clamp( SliderCaster, VeloxNeoTuneHudSuspensionRanges.CasterMin, VeloxNeoTuneHudSuspensionRanges.CasterMax );
		c.GripOffset = Math.Clamp( -SliderGripBalance, VeloxNeoTuneHudSuspensionRanges.GripBalanceMin, VeloxNeoTuneHudSuspensionRanges.GripBalanceMax );
		c.BrakeForce = ClampTuneStageValue( SliderBrakeForce, VeloxNeoTuneHudSuspensionRanges.BrakeForceMin, VeloxNeoTuneHudSuspensionRanges.BrakeForceMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.BrakeForceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.BrakeForce );
		c.HandbrakeForce = ClampTuneStageValue( SliderHandbrakeForce, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMin, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.HandbrakeForceMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.HandbrakeForce );

		c.WheelTuneAll ??= new VeloxNeoWheelTuneData();
		var w = c.WheelTuneAll;

		w.SpringStiffness      = SliderSpring;
		w.ReboundStiffness     = ClampTuneStageValue( SliderRebound, VeloxNeoTuneHudSuspensionRanges.ReboundMin, VeloxNeoTuneHudSuspensionRanges.ReboundMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.ReboundMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.ReboundStiffness );
		w.CompressionStiffness = ClampTuneStageValue( SliderCompression, VeloxNeoTuneHudSuspensionRanges.CompressionMin, VeloxNeoTuneHudSuspensionRanges.CompressionMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.CompressionMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.CompressionStiffness );
		w.RestLength           = SliderRideHeight;
		w.GripMult             = ClampTuneStageValue( SliderGrip, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeoTuneHudSuspensionRanges.GripMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.GripMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult );
		w.PeakForwardFriction  = ClampTuneStageValue( SliderPeakF, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeoTuneHudSuspensionRanges.PeakForwardMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakForwardMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction );
		w.PeakSideFriction     = ClampTuneStageValue( SliderPeakS, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeoTuneHudSuspensionRanges.PeakSideMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudSuspensionRanges.PeakSideMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction );
		w.TraceHubDropMeters   = ClampTuneStageValue( SliderHubDrop, VeloxNeoTuneHudSuspensionRanges.HubDropMin, VeloxNeoTuneHudSuspensionRanges.HubDropMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.HubDropMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.TraceHubDropMeters );
		w.StiffnessOffset      = ClampTuneStageValue( SliderStiffnessOffset, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMin, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.StiffnessOffsetMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.StiffnessOffset );
		w.Radius               = SliderRadius;
		w.Width                = SliderWidth;
		w.RollingResistanceTorque = ClampTuneStageValue( SliderRollingResistanceTorque, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMin, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.RollingResistanceTorqueMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RollingResistanceTorque );

		c.PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		var pt = c.PowertrainTune;

		pt.TransmissionType = SwitchIsManualGearbox ? Transmission.TransmissionShiftType.Manual : Transmission.TransmissionShiftType.Automatic;
		pt.IsSequential = SwitchIsManualGearbox && SwitchIsSequential;
		pt.MaxPowerKw = Math.Clamp( SliderMaxPowerKw, VeloxNeoTuneHudPowertrainRanges.MaxPowerKwMin, GetMaxPowerStageMax() );
		pt.RevLimiterRpm = ClampTuneStageValue( SliderRevLimiter, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMin, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMax, TuneStageProfile.ProgressiveMax, VeloxNeoTuneHudPowertrainRanges.RevLimiterRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.RevLimiterRpm );
		pt.EngineInertia = ClampTuneStageValue( SliderEngineInertia, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMin, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.Inertia, VeloxNeoTuneHudPowertrainRanges.EngineInertiaMax );
		pt.EngineLossPercent = ClampTuneStageValue( SliderEngineLoss, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMin, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.EngineLossPercent, VeloxNeoTuneHudPowertrainRanges.EngineLossPercentMax );
		pt.IdleRpm = ClampTuneStageValue( SliderIdleRpm, VeloxNeoTuneHudPowertrainRanges.IdleRpmMin, VeloxNeoTuneHudPowertrainRanges.IdleRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.IdleRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.IdleRpm );
		pt.LossTorqueMult = ClampTuneStageValue( SliderLossTorqueMult, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMin, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.LossTorqueMult, VeloxNeoTuneHudPowertrainRanges.LossTorqueMultMax );
		
		pt.FinalGearRatio = ClampTuneStageValue( SliderFinalGear, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMin, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.FinalGearRatioMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.FinalGearRatio );
		pt.ShiftDuration = ClampTuneStageValue( SliderShiftDuration, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMin, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.ShiftDuration, VeloxNeoTuneHudPowertrainRanges.ShiftDurationMax );
		pt.UpshiftRpm = SliderUpshiftRpm;
		pt.DownshiftRpm = SliderDownshiftRpm;
		
		pt.EngagementRpm = ClampTuneStageValue( SliderEngagementRpm, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMin, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.EngagementRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRpm );
		pt.EngagementRange = ClampTuneStageValue( SliderEngagementRange, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMin, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.EngagementRangeMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRange );
		pt.ThrottleEngagementOffsetRpm = ClampTuneStageValue( SliderThrottleOffset, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMin, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.ThrottleEngagementOffsetRpmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm );
		pt.CreepTorqueNm = ClampTuneStageValue( SliderCreepTorque, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMin, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudPowertrainRanges.CreepTorqueNmMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.CreepTorqueNm );

		pt.FrontalCd = ClampTuneStageValue( SliderFrontalCd, VeloxNeoTuneHudPowertrainRanges.FrontalCdMin, VeloxNeoTuneHudPowertrainRanges.FrontalCdMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.FrontalCd, VeloxNeoTuneHudPowertrainRanges.FrontalCdMax );
		pt.SideCd = ClampTuneStageValue( SliderSideCd, VeloxNeoTuneHudPowertrainRanges.SideCdMin, VeloxNeoTuneHudPowertrainRanges.SideCdMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.SideCd, VeloxNeoTuneHudPowertrainRanges.SideCdMax );
		pt.MaxDownforceSpeed = ClampTuneStageValue( SliderMaxDownforceSpeed, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMin, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMax, TuneStageProfile.ProgressiveMin, VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.MaxDownforceSpeed, VeloxNeoTuneHudPowertrainRanges.MaxDownforceSpeedMax );

		var effectiveDrivetrain = GetEffectiveDrivetrain();
		if ( effectiveDrivetrain == "RWD" )
			c.MotorWheels = c.Wheels.Where( w => !w.IsFront ).ToList();
		else if ( effectiveDrivetrain == "FWD" )
			c.MotorWheels = c.Wheels.Where( w => w.IsFront ).ToList();
		else // AWD
			c.MotorWheels = new List<VeloxNeoWheel>( c.Wheels );

		c.CreatePowertrain();

		if ( c.Differential is { IsValid: true } )
		{
			c.Differential.Type = GetEffectiveDiffType();
			c.Differential.BiasAB = Math.Clamp( SliderDiffBiasAB, VeloxNeoTuneHudSuspensionRanges.DiffBiasMin, VeloxNeoTuneHudSuspensionRanges.DiffBiasMax );
			c.Differential.Stiffness = ClampTuneStageValue( SliderDiffStiffness, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMin, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffStiffnessMin, 0.5f );
			c.Differential.PowerRamp = ClampTuneStageValue( SliderDiffPowerRamp, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, VeloxNeoTuneHudSuspensionRanges.DiffRampMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, 1f );
			c.Differential.CoastRamp = ClampTuneStageValue( SliderDiffCoastRamp, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, VeloxNeoTuneHudSuspensionRanges.DiffRampMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffRampMin, 0.5f );
			c.Differential.SlipTorque = ClampTuneStageValue( SliderDiffSlipTorque, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMin, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMax, TuneStageProfile.StageOneFull, VeloxNeoTuneHudSuspensionRanges.DiffSlipTorqueMin, 400f );
		}

		if ( c.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var radio, FindMode.EverythingInSelfAndAncestors ) )
			radio.ExteriorVolumeMultiplier = Math.Clamp( SliderExteriorVolume, 0f, 5f );

		c.VehicleSoundTune ??= new VeloxNeoVehicleSoundTuneData();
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

		if ( c.Components.TryGet<VeloxNeoCar>( out var car, FindMode.EverythingInSelfAndAncestors ) )
		{
			car.BaseBodyColor = SliderBodyColor;
			car.BodyRoughness = SliderBodyRoughness;
			car.BodyMetalness = SliderBodyMetalness;
			car.BodyPaintFade = SliderBodyPaintFade;
			car.Material = SwitchIsPearlescent ? VeloxNeo.MaterialTypes.Pearlescent : VeloxNeo.MaterialTypes.Metallic;
			
			car.GlassTint = new Color( 0.0f, 0.0f, 0.0f, SliderTintSteclo );

			car.WheelsColor = SliderWheelsColor;
			car.WheelsRoughness = SliderWheelsRoughness;
			car.WheelsMetalness = SliderWheelsMetalness;
			car.SetLicensePlateText( LicensePlateTextDraft );
			
			// Apply immediately if needed, since property setters do the Attributes.Set
		}

		c.ApplyWheelTuneFromInspector();
		StorePrev();
		SubmitTuneStatus();
	}

	private void ApplyDefaultPreset( DefaultTunePreset preset )
	{
		switch ( preset )
		{
			case DefaultTunePreset.Drag:
				ApplyDragPreset();
				break;
			case DefaultTunePreset.Drift:
				ApplyDriftPreset();
				break;
			case DefaultTunePreset.TimeTrialSlow:
				ApplyTimeTrialSlowPreset();
				break;
			case DefaultTunePreset.TimeTrialFast:
				ApplyTimeTrialFastPreset();
				break;
			case DefaultTunePreset.TimeTrialBalanced:
				ApplyTimeTrialBalancedPreset();
				break;
			case DefaultTunePreset.MonsterTruck:
				ApplyMonsterTruckPreset();
				break;
		}

		ClampSlidersToActiveTuneStage();
		ApplyToVehicle();
		_selectedDefaultPreset = preset;
		var ch = ResolveChassis();
		if ( ch is { IsValid: true } )
			TryPushVehicleTuneToCloud( ch );

		_tuneDirtyForCloud = false;
		_presetMode = PresetModeNone;
		StateHasChanged();
	}

	private void ApplyDragPreset()
	{
		SetPerformancePreset(
			chassisMass: 900f,
			spring: 26500f,
			rebound: 3800f,
			compression: 3150f,
			rideHeight: 0.58f,
			hubDrop: 0.15f,
			stiffnessOffset: 1.05f,
			radius: 0.375f,
			width: 0.21f,
			grip: 1.20f,
			peakForward: 26500f,
			peakSide: 15500f,
			rollingResistance: 12f,
			downforce: 20f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 7f,
			maxPitch: 6f,
			maxSteer: 26f,
			caster: 14f,
			gripBalance: 0.06f,
			brakeForce: 8500f,
			handbrakeForce: 26000f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.90f,
			diffPowerRamp: 0.98f,
			diffCoastRamp: 0.32f,
			diffSlipTorque: 1200f,
			drivetrain: "AWD",
			maxPowerKw: 1200f,
			revLimiter: 9800f,
			engineInertia: 0.07f,
			engineLoss: 0.05f,
			lossTorqueMult: 0f,
			idleRpm: 1100f,
			finalGear: 3.05f,
			shiftDuration: 0.08f,
			upshiftRpm: 9000f,
			downshiftRpm: 6000f,
			engagementRpm: 4500f,
			engagementRange: 180f,
			throttleOffset: 1500f,
			creepTorque: 0f,
			frontalCd: 0.20f,
			sideCd: 0.86f,
			maxDownforceSpeed: 140f,
			absEnabled: true,
			tcsEnabled: false
		);
	}

	private void ApplyDriftPreset()
	{
		// Каркас как timetrial balanced + явный уход в оверстир на входе: зад слабее переду (GripBalance в HUD), ниже бокового пика, на сбросе газа зад меньше «цементируется» диффом.
		SetPerformancePreset(
			chassisMass: 1005f,
			spring: 19800f,
			rebound: 2750f,
			compression: 2950f,
			rideHeight: 0.650f,
			hubDrop: 0.208f,
			stiffnessOffset: 1.02f,
			radius: 0.362f,
			width: 0.198f,
			grip: 1.18f,
			peakForward: 24500f,
			peakSide: 17000f,
			rollingResistance: 28f,
			downforce: 42f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 28f,
			maxPitch: 35f,
			maxSteer: 60f,
			caster: 34f,
			gripBalance: -0.24f,
			brakeForce: 7400f,
			handbrakeForce: 64000f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.40f,
			diffPowerRamp: 0.84f,
			diffCoastRamp: 0.72f,
			diffSlipTorque: 880f,
			drivetrain: "RWD",
			maxPowerKw: 622f,
			revLimiter: 9300f,
			engineInertia: 0.10f,
			engineLoss: 0.16f,
			lossTorqueMult: 0.17f,
			idleRpm: 990f,
			finalGear: 4.14f,
			shiftDuration: 0.085f,
			upshiftRpm: 8300f,
			downshiftRpm: 5480f,
			engagementRpm: 3500f,
			engagementRange: 220f,
			throttleOffset: 1150f,
			creepTorque: 15f,
			frontalCd: 0.30f,
			sideCd: 0.84f,
			maxDownforceSpeed: 128f,
			absEnabled: true,
			tcsEnabled: false
		);
	}

	private void ApplyTimeTrialSlowPreset()
	{
		SetPerformancePreset(
			chassisMass: 1020f,
			spring: 18500f,
			rebound: 2450f,
			compression: 2650f,
			rideHeight: 0.650f,
			hubDrop: 0.21f,
			stiffnessOffset: 1.01f,
			radius: 0.365f,
			width: 0.195f,
			grip: 1.45f,
			peakForward: 21500f,
			peakSide: 26800f,
			rollingResistance: 32f,
			downforce: 44f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 18f,
			maxPitch: 20f,
			maxSteer: 40f,
			caster: 24f,
			gripBalance: 0.02f,
			brakeForce: 7400f,
			handbrakeForce: 34000f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.72f,
			diffPowerRamp: 0.82f,
			diffCoastRamp: 0.44f,
			diffSlipTorque: 1100f,
			drivetrain: "AWD",
			maxPowerKw: 548f,
			revLimiter: 9000f,
			engineInertia: 0.11f,
			engineLoss: 0.18f,
			lossTorqueMult: 0.20f,
			idleRpm: 980f,
			finalGear: 4.42f,
			shiftDuration: 0.10f,
			upshiftRpm: 8000f,
			downshiftRpm: 5200f,
			engagementRpm: 3400f,
			engagementRange: 240f,
			throttleOffset: 1100f,
			creepTorque: 18f,
			frontalCd: 0.32f,
			sideCd: 1.00f,
			maxDownforceSpeed: 118f
		);
	}

	private void ApplyTimeTrialFastPreset()
	{
		SetPerformancePreset(
			chassisMass: 988f,
			spring: 21200f,
			rebound: 3100f,
			compression: 3300f,
			rideHeight: 0.630f,
			hubDrop: 0.20f,
			stiffnessOffset: 1.03f,
			radius: 0.355f,
			width: 0.205f,
			grip: 1.40f,
			peakForward: 23500f,
			peakSide: 25500f,
			rollingResistance: 22f,
			downforce: 52f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 14f,
			maxPitch: 15f,
			maxSteer: 32f,
			caster: 20f,
			gripBalance: 0.03f,
			brakeForce: 7900f,
			handbrakeForce: 30000f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.78f,
			diffPowerRamp: 0.88f,
			diffCoastRamp: 0.38f,
			diffSlipTorque: 1300f,
			drivetrain: "AWD",
			maxPowerKw: 698f,
			revLimiter: 9600f,
			engineInertia: 0.09f,
			engineLoss: 0.15f,
			lossTorqueMult: 0.15f,
			idleRpm: 1000f,
			finalGear: 3.88f,
			shiftDuration: 0.07f,
			upshiftRpm: 8600f,
			downshiftRpm: 5800f,
			engagementRpm: 3600f,
			engagementRange: 200f,
			throttleOffset: 1200f,
			creepTorque: 12f,
			frontalCd: 0.28f,
			sideCd: 0.95f,
			maxDownforceSpeed: 138f
		);
	}

	private void ApplyTimeTrialBalancedPreset()
	{
		SetPerformancePreset(
			chassisMass: 1005f,
			spring: 19800f,
			rebound: 2750f,
			compression: 2950f,
			rideHeight: 0.650f,
			hubDrop: 0.208f,
			stiffnessOffset: 1.02f,
			radius: 0.362f,
			width: 0.198f,
			grip: 1.425f,
			peakForward: 22500f,
			peakSide: 26200f,
			rollingResistance: 28f,
			downforce: 48f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 16f,
			maxPitch: 18f,
			maxSteer: 36f,
			caster: 22f,
			gripBalance: 0.025f,
			brakeForce: 7650f,
			handbrakeForce: 32800f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.75f,
			diffPowerRamp: 0.85f,
			diffCoastRamp: 0.41f,
			diffSlipTorque: 1200f,
			drivetrain: "AWD",
			maxPowerKw: 622f,
			revLimiter: 9300f,
			engineInertia: 0.10f,
			engineLoss: 0.16f,
			lossTorqueMult: 0.17f,
			idleRpm: 990f,
			finalGear: 4.14f,
			shiftDuration: 0.085f,
			upshiftRpm: 8300f,
			downshiftRpm: 5480f,
			engagementRpm: 3500f,
			engagementRange: 220f,
			throttleOffset: 1150f,
			creepTorque: 15f,
			frontalCd: 0.30f,
			sideCd: 0.98f,
			maxDownforceSpeed: 128f
		);
	}

	private void ApplyMonsterTruckPreset()
	{
		SetPerformancePreset(
			chassisMass: 2650f,
			spring: 38500f,
			rebound: 5200f,
			compression: 5750f,
			rideHeight: 0.87f,
			hubDrop: 0.34f,
			stiffnessOffset: 1.10f,
			radius: 1f,
			width: 0.40f,
			grip: 1.35f,
			peakForward: 28000f,
			peakSide: 40000f,
			rollingResistance: 118f,
			downforce: 82f,
			antiRoll: true,
			curbAssist: false,
			maxRoll: 0f,
			maxPitch: 0f,
			maxSteer: 34f,
			caster: 18f,
			gripBalance: 0f,
			brakeForce: 11000f,
			handbrakeForce: 50000f,
			diffType: Differential.DifferentialType.LimitedSlip,
			diffBias: 0.5f,
			diffStiffness: 0.85f,
			diffPowerRamp: 0.90f,
			diffCoastRamp: 0.55f,
			diffSlipTorque: 1600f,
			drivetrain: "AWD",
			maxPowerKw: 920f,
			revLimiter: 8200f,
			engineInertia: 0.17f,
			engineLoss: 0.35f,
			lossTorqueMult: 0.75f,
			idleRpm: 980f,
			finalGear: 4.95f,
			shiftDuration: 0.12f,
			upshiftRpm: 6900f,
			downshiftRpm: 4600f,
			engagementRpm: 3200f,
			engagementRange: 400f,
			throttleOffset: 900f,
			creepTorque: 50f,
			frontalCd: 0.72f,
			sideCd: 1.55f,
			maxDownforceSpeed: 150f
		);
	}

	private void SetPerformancePreset(
		float chassisMass,
		float spring,
		float rebound,
		float compression,
		float rideHeight,
		float hubDrop,
		float stiffnessOffset,
		float radius,
		float width,
		float grip,
		float peakForward,
		float peakSide,
		float rollingResistance,
		float downforce,
		bool antiRoll,
		bool curbAssist,
		float maxRoll,
		float maxPitch,
		float maxSteer,
		float caster,
		float gripBalance,
		float brakeForce,
		float handbrakeForce,
		Differential.DifferentialType diffType,
		float diffBias,
		float diffStiffness,
		float diffPowerRamp,
		float diffCoastRamp,
		float diffSlipTorque,
		string drivetrain,
		float maxPowerKw,
		float revLimiter,
		float engineInertia,
		float engineLoss,
		float lossTorqueMult,
		float idleRpm,
		float finalGear,
		float shiftDuration,
		float upshiftRpm,
		float downshiftRpm,
		float engagementRpm,
		float engagementRange,
		float throttleOffset,
		float creepTorque,
		float frontalCd,
		float sideCd,
		float maxDownforceSpeed,
		bool absEnabled = true,
		bool tcsEnabled = true )
	{
		SliderChassisMass = chassisMass;
		SliderSpring = spring;
		SliderRebound = rebound;
		SliderCompression = compression;
		SliderRideHeight = rideHeight;
		SliderHubDrop = hubDrop;
		SliderStiffnessOffset = stiffnessOffset;
		SliderRadius = radius;
		SliderWidth = width;
		SliderGrip = grip;
		SliderPeakF = peakForward;
		SliderPeakS = peakSide;
		SliderRollingResistanceTorque = rollingResistance;

		SliderDownforce = downforce;
		SwitchAntiRollBarEnabled = antiRoll;
		SwitchCurbAssistEnabled = antiRoll && curbAssist;
		SwitchABSEnabled = absEnabled;
		SwitchTCSEnabled = tcsEnabled;
		SliderMaxRollDegrees = maxRoll;
		SliderMaxPitchDegrees = maxPitch;
		SliderMaxSteerAngle = maxSteer;
		SliderCaster = caster;
		SliderGripBalance = gripBalance;
		SliderBrakeForce = brakeForce;
		SliderHandbrakeForce = handbrakeForce;

		SliderDiffType = diffType;
		SliderDiffBiasAB = diffBias;
		SliderDiffStiffness = diffStiffness;
		SliderDiffPowerRamp = diffPowerRamp;
		SliderDiffCoastRamp = diffCoastRamp;
		SliderDiffSlipTorque = diffSlipTorque;

		SliderDrivetrain = drivetrain;
		SwitchIsManualGearbox = false;
		SwitchIsSequential = true;
		SliderMaxPowerKw = maxPowerKw;
		SliderRevLimiter = revLimiter;
		SliderEngineInertia = engineInertia;
		SliderEngineLoss = engineLoss;
		SliderLossTorqueMult = lossTorqueMult;
		SliderIdleRpm = idleRpm;
		SliderFinalGear = finalGear;
		SliderShiftDuration = shiftDuration;
		SliderUpshiftRpm = upshiftRpm;
		SliderDownshiftRpm = downshiftRpm;
		SliderEngagementRpm = engagementRpm;
		SliderEngagementRange = engagementRange;
		SliderThrottleOffset = throttleOffset;
		SliderCreepTorque = creepTorque;
		SliderFrontalCd = frontalCd;
		SliderSideCd = sideCd;
		SliderMaxDownforceSpeed = maxDownforceSpeed;
	}

	public void ResetToDefaults()
	{
		// Теперь в первую очередь используем индивидуальный тюн Лады 2107
		SliderSpring          = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.SpringStiffness;
		SliderRebound         = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.ReboundStiffness;
		SliderCompression     = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.CompressionStiffness;
		SliderRideHeight      = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RestLengthMeters;
		SliderGrip            = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.GripMult;
		SliderPeakF           = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakForwardFriction;
		SliderPeakS           = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.PeakSideFriction;
		SliderHubDrop         = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.TraceHubDropMeters;
		SliderStiffnessOffset = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.StiffnessOffset;
		SliderRadius          = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RadiusMeters;
		SliderWidth           = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.WidthMeters;
		SliderRollingResistanceTorque = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel.RollingResistanceTorque;

		SliderChassisMass = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Chassis.MassKg;
		SliderDownforce = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.Strength;
		SwitchAntiRollBarEnabled = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.AntiRollBarEnabled;
		SwitchCurbAssistEnabled = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.CurbAssistEnabled;
		SwitchABSEnabled = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.ABSEnabled;
		SwitchTCSEnabled = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.TCSEnabled;
		SliderMaxRollDegrees = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxRollDegrees;
		SliderMaxPitchDegrees = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Downforce.MaxPitchDegrees;
		SliderMaxSteerAngle = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.MaxSteerAngleDeg;
		SliderCaster = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Steering.CasterDeg;
		SliderGripBalance = 0f;
		SliderBrakeForce = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.BrakeForce;
		SliderHandbrakeForce = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Brakes.HandbrakeForce;
		SliderDiffType = Differential.DifferentialType.Open;
		SliderDiffBiasAB = 0.5f;
		SliderDiffStiffness = 0.5f;
		SliderDiffPowerRamp = 1f;
		SliderDiffCoastRamp = 0.5f;
		SliderDiffSlipTorque = 400f;

		SliderDrivetrain = "RWD";
		SwitchIsManualGearbox = false;
		SwitchIsSequential = true;
		SliderMaxPowerKw = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.MaxPowerKw;
		SliderRevLimiter = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.RevLimiterRpm;
		SliderEngineInertia = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.Inertia;
		SliderEngineLoss = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.EngineLossPercent;
		SliderLossTorqueMult = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.LossTorqueMult;
		SliderIdleRpm = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Motor.IdleRpm;

		SliderFinalGear = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.FinalGearRatio;
		SliderShiftDuration = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.ShiftDuration;
		SliderUpshiftRpm = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.UpshiftRpm;
		SliderDownshiftRpm = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Gearbox.DownshiftRpm;

		SliderEngagementRpm = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRpm;
		SliderEngagementRange = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.EngagementRange;
		SliderThrottleOffset = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.ThrottleEngagementOffsetRpm;
		SliderCreepTorque = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Coupling.CreepTorqueNm;

		SliderFrontalCd = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.FrontalCd;
		SliderSideCd = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.SideCd;
		SliderMaxDownforceSpeed = VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Aero.MaxDownforceSpeed;

		SliderBodyColor = Color.Red;
		SliderBodyRoughness = 1.65f;
		SliderBodyMetalness = 0.558f;
		SliderBodyPaintFade = 0.0f;
		SwitchIsPearlescent = false;

		SliderTintSteclo = 0.7f;

		SliderWheelsColor = Color.White;
		SliderWheelsRoughness = 1.0f;
		SliderWheelsMetalness = 0.0f;
		LicensePlateTextDraft = LicensePlatePlaceholder;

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

	/// <summary> Owner client → Railway: save <see cref="VeloxNeoWheelTuneData"/> for this car. </summary>
	private void TryPushVehicleTuneToCloud( VeloxNeoChassis chassis )
	{
		_ = PushVehicleTuneToCloudAsync( chassis );
	}

	private async Task PushVehicleTuneToCloudAsync( VeloxNeoChassis chassis )
	{
		if ( chassis is not { IsValid: true } || chassis.IsProxy )
			return;
		if ( FindLocalPlayerData() is not { IsValid: true } pd )
			return;
		if ( !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;
		if ( !chassis.Components.TryGet<VeloxNeoVehicle>( out var v ) || !v.IsValid() )
			return;
		chassis.WheelTuneAll ??= new VeloxNeoWheelTuneData();
		chassis.PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		chassis.VehicleSoundTune ??= new VeloxNeoVehicleSoundTuneData();
		chassis.Components.TryGet<VeloxNeoCar>( out var pushCar, FindMode.EverythingInSelfAndAncestors );
		chassis.Components.TryGet<Sandbox.Driving.VehicleRadio>( out var pushRadio, FindMode.EverythingInSelfAndAncestors );
		var dto = VehicleWheelTuneCloudApply.FromVehicle( chassis.WheelTuneAll, chassis.PowertrainTune, chassis.VehicleSoundTune, pushCar, pushRadio, chassis );
		dto.TuneStage = GetActiveTuneStage();
		var vid = VehicleCloudId.Resolve( v.GameObject );
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) && row is not null )
		{
			row.VehicleTunes ??= new System.Collections.Generic.Dictionary<string, VehicleWheelTuneCloudDto>( StringComparer.Ordinal );
			row.VehicleTunes[vid] = dto;
		}

		await PlayerVehicleCloudSync.PushVehicleTuneAsync( pd.SteamId, vid, dto );
		SubmitTuneStatus();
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

		// Scoreboard ActiveTuneStage must match HUD active pill — not cloud snapshot / computed stage.
		SubmitTuneStatus();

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
					ClearStagePurchaseMessage();
					TuneHud = 0;
				}

			if ( TuneHud != 0 )
			{
				var tab = Math.Clamp( TuneHudTab, 0, 3 );
				ActiveTab = tab;
				EnforceLicensePlateInputLimit();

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

				if ( tab == 0 || tab == 1 || tab == 2 || tab == 3 )
					UpdateScrollbarThumb();
				}
			}
		}
		else
		{
			ClearStagePurchaseMessage();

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
				_presetLoadDropdownOpen,
				_presetsOpen,
				_isBuyingStage,
				HashCode.Combine(
					GetOwnedStage(),
					_stagePurchaseMessage,
					_stagePurchaseMessageIsError
				)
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
				HashCode.Combine(
					Player.FindLocalPlayer()?.WantsHideHud ?? false,
					HashCode.Combine(
						SliderDrivetrain,
						(int)SliderSpring,
						(int)SliderRebound,
						(int)SliderCompression,
						(int)SliderMaxPowerKw,
						(int)SliderRevLimiter,
						(int)(SliderLossTorqueMult * 1000f),
						SwitchIsManualGearbox ? 1 : 0
					)
				),
				HashCode.Combine(
					SwitchIsSequential ? 1 : 0,
					HashCode.Combine(
						HashCode.Combine(
							HashCode.Combine(
								HashCode.Combine(
									(int)SliderChassisMass,
									(int)(SliderRideHeight * 1000f),
									(int)(SliderGrip * 100f),
									(int)SliderPeakF,
									(int)SliderPeakS,
									(int)(SliderHubDrop * 10000f),
									(int)(SliderStiffnessOffset * 1000f),
									(int)(SliderRadius * 1000f)
								),
								HashCode.Combine(
									HashCode.Combine(
										(int)(SliderWidth * 1000f),
										(int)SliderDownforce,
										SwitchAntiRollBarEnabled ? 1 : 0,
										SwitchCurbAssistEnabled ? 1 : 0,
										(int)SliderMaxRollDegrees,
										(int)SliderMaxPitchDegrees,
										(int)SliderMaxSteerAngle,
										(int)SliderCaster
									),
									HashCode.Combine(
										(int)(SliderGripBalance * 1000f),
										(int)SliderBrakeForce,
										(int)SliderHandbrakeForce,
										(int)SliderDiffType,
										(int)(SliderDiffBiasAB * 1000f),
										(int)(SliderDiffStiffness * 1000f),
										(int)(SliderDiffPowerRamp * 1000f),
										(int)(SliderDiffCoastRamp * 1000f)
									),
									(int)SliderDiffSlipTorque
								)
							),
							HashCode.Combine(
								(int)SliderRollingResistanceTorque
							)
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
								(int)(SliderExteriorVolume * 1000f),
								LicensePlateTextDraft
							)
						)
					)
				)
			)
		);
}
