using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sandbox;
using Lada2108;
using Lada2108.Driving;

namespace Sandbox.UI;

[Title( "Lada 2108 Tune HUD" )]
[Category( "UI" )]
public sealed partial class Lada2108DriveTuneHud : PanelComponent
{
	[ConVar( "lada2108_tune_hud", Help = "1 = HUD Lada 2108 (динамика / статика). Вкладка: lada2108_tune_hud_tab 0|1" )]
	public static int TuneHud { get; set; }

	[ConVar( "lada2108_tune_hud_tab", Help = "Вкладка HUD Лады: 0 = Динамика, 1 = Статика. Q с «Статики» всегда назад, E с «Динамики» вперёд." )]
	public static int TuneHudTab { get; set; }

	[ConCmd( "lada2108_tune_hud_tab_toggle" )]
	public static void CmdTuneHudTabToggle()
	{
		var t = TuneHudTab;
		if ( t != 0 && t != 1 )
			t = 0;
		TuneHudTab = t == 0 ? 1 : 0;
	}

	public int ActiveTab { get; private set; }

	private int _prevActiveTab = -1;
	private bool _tuneHudForcedMouse;

	// Поля вкладки «Статика» (строки для TextEntry)
	public string EditMass { get; set; } = "";
	public string EditMaxSteer { get; set; } = "";
	public string EditIdleRpm { get; set; } = "";
	public string EditMaxKw { get; set; } = "";
	public string EditRevLim { get; set; } = "";
	public string EditFinal { get; set; } = "";
	public string EditUpshift { get; set; } = "";
	public string EditDownshift { get; set; } = "";
	public string EditRestLength { get; set; } = "";
	public string EditTraceHubDrop { get; set; } = "";
	public string EditSpring { get; set; } = "";
	public string EditRebound { get; set; } = "";
	public string EditCompression { get; set; } = "";
	public string EditGrip { get; set; } = "";
	public string EditPeakF { get; set; } = "";
	public string EditPeakS { get; set; } = "";
	/// <summary>1 / да / on / true — включить форс <see cref="Lada2108Chassis.DebugDriveTorqueOverride"/>.</summary>
	public string EditDebugDriveTorqueOn { get; set; } = "0";
	public string EditDebugDriveTorqueNm { get; set; } = "0";

	private static bool ParseDebugDriveTorqueOn( string s )
	{
		if ( string.IsNullOrWhiteSpace( s ) )
			return false;
		s = s.Trim();
		if ( s == "1" )
			return true;
		if ( s.Equals( "true", StringComparison.OrdinalIgnoreCase ) )
			return true;
		if ( s.Equals( "on", StringComparison.OrdinalIgnoreCase ) )
			return true;
		if ( s.Equals( "да", StringComparison.OrdinalIgnoreCase ) )
			return true;
		return false;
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
		return false;
	}

	private void PullEditFieldsFromChassis()
	{
		var c = ResolveChassis();
		if ( c is { IsValid: true } )
		{
			EditMass = c.Mass.ToString( CultureInfo.InvariantCulture );
			EditMaxSteer = c.MaxSteerAngle.ToString( CultureInfo.InvariantCulture );
			if ( c.Engine is { IsValid: true } eng )
			{
				EditIdleRpm = eng.IdleRPM.ToString( CultureInfo.InvariantCulture );
				EditMaxKw = eng.GetMaxPowerKw().ToString( CultureInfo.InvariantCulture );
				EditRevLim = eng.GetRevLimiterRpm().ToString( CultureInfo.InvariantCulture );
			}
			else
			{
				EditIdleRpm = Lada2108Tune.Motor.IdleRpm.ToString( CultureInfo.InvariantCulture );
				EditMaxKw = Lada2108Tune.Motor.MaxPowerKw.ToString( CultureInfo.InvariantCulture );
				EditRevLim = Lada2108Tune.Motor.RevLimiterRpm.ToString( CultureInfo.InvariantCulture );
			}

			if ( c.Transmission is { IsValid: true } tr )
			{
				EditFinal = tr.FinalGearRatio.ToString( CultureInfo.InvariantCulture );
				EditUpshift = tr.UpshiftRPM.ToString( CultureInfo.InvariantCulture );
				EditDownshift = tr.DownshiftRPM.ToString( CultureInfo.InvariantCulture );
			}
			else
			{
				EditFinal = Lada2108Tune.Gearbox.FinalGearRatio.ToString( CultureInfo.InvariantCulture );
				EditUpshift = Lada2108Tune.Gearbox.UpshiftRpm.ToString( CultureInfo.InvariantCulture );
				EditDownshift = Lada2108Tune.Gearbox.DownshiftRpm.ToString( CultureInfo.InvariantCulture );
			}

			var w = c.WheelTuneAll ?? new Lada2108WheelTuneData();
			EditRestLength = w.RestLength.ToString( CultureInfo.InvariantCulture );
			EditTraceHubDrop = w.TraceHubDropMeters.ToString( CultureInfo.InvariantCulture );
			EditSpring = w.SpringStiffness.ToString( CultureInfo.InvariantCulture );
			EditRebound = w.ReboundStiffness.ToString( CultureInfo.InvariantCulture );
			EditCompression = w.CompressionStiffness.ToString( CultureInfo.InvariantCulture );
			EditGrip = w.GripMult.ToString( CultureInfo.InvariantCulture );
			EditPeakF = w.PeakForwardFriction.ToString( CultureInfo.InvariantCulture );
			EditPeakS = w.PeakSideFriction.ToString( CultureInfo.InvariantCulture );
			EditDebugDriveTorqueOn = c.DebugDriveTorqueOverride ? "1" : "0";
			EditDebugDriveTorqueNm = c.DebugDriveTorqueNm.ToString( CultureInfo.InvariantCulture );
		}
		else
		{
			EditMass = Lada2108Tune.Chassis.MassKg.ToString( CultureInfo.InvariantCulture );
			EditMaxSteer = Lada2108Tune.Steering.MaxSteerAngleDeg.ToString( CultureInfo.InvariantCulture );
			EditIdleRpm = Lada2108Tune.Motor.IdleRpm.ToString( CultureInfo.InvariantCulture );
			EditMaxKw = Lada2108Tune.Motor.MaxPowerKw.ToString( CultureInfo.InvariantCulture );
			EditRevLim = Lada2108Tune.Motor.RevLimiterRpm.ToString( CultureInfo.InvariantCulture );
			EditFinal = Lada2108Tune.Gearbox.FinalGearRatio.ToString( CultureInfo.InvariantCulture );
			EditUpshift = Lada2108Tune.Gearbox.UpshiftRpm.ToString( CultureInfo.InvariantCulture );
			EditDownshift = Lada2108Tune.Gearbox.DownshiftRpm.ToString( CultureInfo.InvariantCulture );
			EditRestLength = Lada2108Tune.Wheel.RestLengthMeters.ToString( CultureInfo.InvariantCulture );
			EditTraceHubDrop = Lada2108Tune.Wheel.TraceHubDropMeters.ToString( CultureInfo.InvariantCulture );
			EditSpring = Lada2108Tune.Wheel.SpringStiffness.ToString( CultureInfo.InvariantCulture );
			EditRebound = Lada2108Tune.Wheel.ReboundStiffness.ToString( CultureInfo.InvariantCulture );
			EditCompression = Lada2108Tune.Wheel.CompressionStiffness.ToString( CultureInfo.InvariantCulture );
			EditGrip = Lada2108Tune.Wheel.GripMult.ToString( CultureInfo.InvariantCulture );
			EditPeakF = Lada2108Tune.Wheel.PeakForwardFriction.ToString( CultureInfo.InvariantCulture );
			EditPeakS = Lada2108Tune.Wheel.PeakSideFriction.ToString( CultureInfo.InvariantCulture );
			EditDebugDriveTorqueOn = "0";
			EditDebugDriveTorqueNm = "0";
		}

		StateHasChanged();
	}

	public void ApplyTuneFromFields()
	{
		var c = ResolveChassis();
		if ( c is not { IsValid: true } || c.IsProxy )
			return;

		static bool F( string s, out float v ) =>
			float.TryParse( s.Replace( ',', '.' ), NumberStyles.Float, CultureInfo.InvariantCulture, out v );

		if ( F( EditMass, out var mass ) )
			c.Mass = Math.Max( 1f, mass );
		if ( F( EditMaxSteer, out var steer ) )
			c.MaxSteerAngle = Math.Max( 0.1f, steer );

		if ( c.Engine is { IsValid: true } eng )
		{
			if ( F( EditIdleRpm, out var idle ) )
				eng.IdleRPM = Math.Max( 100f, idle );
			if ( F( EditMaxKw, out var kw ) )
				eng.SetMaxPowerKw( kw );
			if ( F( EditRevLim, out var revLim ) )
				eng.SetRevLimiterRpm( revLim );
		}

		if ( c.Transmission is { IsValid: true } tr )
		{
			if ( F( EditFinal, out var fin ) && fin > 0.01f )
				tr.FinalGearRatio = fin;
			if ( F( EditUpshift, out var up ) )
				tr.UpshiftRPM = Math.Max( 0f, up );
			if ( F( EditDownshift, out var dn ) )
				tr.DownshiftRPM = Math.Max( 0f, dn );
		}

		c.WheelTuneAll ??= new Lada2108WheelTuneData();
		if ( F( EditRestLength, out var restLen ) && restLen > 0.01f )
			c.WheelTuneAll.RestLength = restLen;
		if ( F( EditTraceHubDrop, out var hd ) && hd >= 0f )
			c.WheelTuneAll.TraceHubDropMeters = hd;
		if ( F( EditSpring, out var sp ) && sp > 0f )
			c.WheelTuneAll.SpringStiffness = sp;
		if ( F( EditRebound, out var rb ) && rb > 0f )
			c.WheelTuneAll.ReboundStiffness = rb;
		if ( F( EditCompression, out var cs ) && cs > 0f )
			c.WheelTuneAll.CompressionStiffness = cs;
		if ( F( EditGrip, out var g ) && g > 0f )
			c.WheelTuneAll.GripMult = g;
		if ( F( EditPeakF, out var pf ) && pf > 0f )
			c.WheelTuneAll.PeakForwardFriction = pf;
		if ( F( EditPeakS, out var ps ) && ps > 0f )
			c.WheelTuneAll.PeakSideFriction = ps;

		c.DebugDriveTorqueOverride = ParseDebugDriveTorqueOn( EditDebugDriveTorqueOn );
		if ( F( EditDebugDriveTorqueNm, out var dtnm ) )
			c.DebugDriveTorqueNm = dtnm;

		c.ApplyWheelTuneFromInspector();
		PullEditFieldsFromChassis();
	}

	public static Lada2108Chassis ResolveChassis()
	{
		var pl = Player.FindLocalPlayer();
		if ( pl is { IsValid: true } && pl.Controller.IsValid() )
		{
			for ( var go = pl.Controller.GameObject; go.IsValid(); go = go.Parent )
			{
				if ( go.Components.TryGet<Lada2108Vehicle>( out var v )
				     && v.Controller is Lada2108Chassis ch
				     && ch.IsValid() )
					return ch;
			}
		}

		return Game.ActiveScene?.GetAllComponents<Lada2108Chassis>().FirstOrDefault();
	}

	protected override void OnStart()
	{
		base.OnStart();
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _tuneHudForcedMouse )
		{
			_tuneHudForcedMouse = false;
			if ( !OtherUiWantsMouse() )
				Mouse.Visibility = MouseVisibility.Auto;
		}

		base.OnDestroy();
	}

	protected override void OnUpdate()
	{
		// Смерть, выход с сервера, загрузка без плеера и т.п. — не оставляем тюн-HUD и орбиту тюн-шопа без локального игрока.
		if ( Player.FindLocalPlayer() is not { IsValid: true } && TuneHud != 0 )
			TuneHud = 0;

		if ( TuneHud != 0 )
		{
			// Сначала узнаём вкладку до обработки клавиш (convar).
			var tabForArrows = TuneHudTab;
			if ( tabForArrows < 0 )
				tabForArrows = 0;
			else if ( tabForArrows > 1 )
				tabForArrows = 1;

			// На «Динамике» нет TextEntry — Right всегда в «Статику».
			// На «Статике» фокус часто в поле ввода: если ждать «вне поля», Left никогда не вернёт назад.
			if ( Input.Keyboard.Pressed( "E" ) && tabForArrows == 0 )
				TuneHudTab = 1;
			if ( Input.Keyboard.Pressed( "Q" ) && tabForArrows == 1 )
				TuneHudTab = 0;

			if ( TuneshopTuneSession.TimeSinceOpened > 0.1f && Input.Pressed( "TuneshopTune" ) && !OtherUiWantsMouse() )
			{
				TuneHud = 0;
			}

			var tab = TuneHudTab;
			if ( tab < 0 )
				tab = 0;
			else if ( tab > 1 )
				tab = 1;
			ActiveTab = tab;

			if ( ActiveTab == 1 && _prevActiveTab != 1 )
				PullEditFieldsFromChassis();
			_prevActiveTab = ActiveTab;

			var wantMouse = ActiveTab == 1 || TuneshopTuneSession.IsActive;
			if ( wantMouse && !_tuneHudForcedMouse )
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_tuneHudForcedMouse = true;
			}
			else if ( !wantMouse && _tuneHudForcedMouse )
			{
				_tuneHudForcedMouse = false;
				if ( !OtherUiWantsMouse() )
					Mouse.Visibility = MouseVisibility.Auto;
			}

			Panel.AcceptsFocus = ActiveTab == 1;

			RefreshTelemetryLines();
			RefreshStaticDisplay();
		}
		else
		{
			if ( TuneshopTuneSession.IsActive )
				TuneshopTuneSession.End();

			if ( _tuneHudForcedMouse )
			{
				_tuneHudForcedMouse = false;
				if ( !OtherUiWantsMouse() )
					Mouse.Visibility = MouseVisibility.Auto;
			}

			_prevActiveTab = -1;
			Panel.AcceptsFocus = false;
		}

		SetClass( "hide", Player.FindLocalPlayer()?.WantsHideHud ?? false );
		SetClass( "tune-edit", TuneHud != 0 && ActiveTab == 1 );
	}

	protected override void OnPreRender()
	{
		base.OnPreRender();
		// После OnUpdate колёс (там UpdateVisuals) — перечитать DBG WorldRotation перед отрисовкой HUD.
		if ( TuneHud != 0 && ActiveTab == 0 )
			RefreshTelemetryLines();
	}

	// ——— вкладка «Динамика» ———
	public string TelSpeedFwd { get; private set; } = "—";
	public string TelSpeedAbs { get; private set; } = "—";
	public string TelInputs { get; private set; } = "—";
	public string TelEngineRpm { get; private set; } = "—";
	public string TelEnginePct { get; private set; } = "—";
	public string TelEngineKw { get; private set; } = "—";
	public string TelEngineMaxKw { get; private set; } = "—";
	public string TelTorqueNm { get; private set; } = "—";
	public string TelTorquePeak { get; private set; } = "—";
	public string TelEngineRl { get; private set; } = "—";
	public string TelGear { get; private set; } = "—";
	public string TelShiftTargets { get; private set; } = "—";
	public string TelPowerMult { get; private set; } = "—";
	public string TelRpmMult { get; private set; } = "—";
	/// <summary>Регистрация водителя на шасси: активный <see cref="Lada2108Base.Driver" /> (Connection) + сверка с сиденьем.</summary>
	public string TelDriverReg { get; private set; } = "—";
	public string TelSteer { get; private set; } = "—";
	public string TelWheelDbgTitle { get; private set; } = "—";
	public string TelWheelDbgChassisSteer { get; private set; } = "—";
	public string TelWheelDbgTSteerLocal { get; private set; } = "—";
	public string TelWheelDbgTSteerWorld { get; private set; } = "—";
	public string TelWheelDbgHub { get; private set; } = "—";
	public string TelWheelDbgVis { get; private set; } = "—";
	/// <summary>Центр. сэмпл: цилиндр/луч, скорость шасси, хиты 0–3, reach. ConVar <c>lada2108_wheel_phys_debug</c>.</summary>
	public string TelWheelPhysTrace { get; private set; } = "—";
	/// <summary>Центр. сэмпл: длина луча, сжатие, Fz до/после Max(0).</summary>
	public string TelWheelPhysSusp { get; private set; } = "—";
	public string TelGroundChassis { get; private set; } = "—";
	public string TelGroundWheels { get; private set; } = "—";

	/// <summary>Вкладка «Динамика», блок внизу: цепочка ввод → сила на кузов.</summary>
	public string TelChainKeys { get; private set; } = "—";
	public string TelChainDriver { get; private set; } = "—";
	public string TelChainThrottleLine { get; private set; } = "—";
	public string TelChainInputFlags { get; private set; } = "—";
	public string TelChainClutchLine { get; private set; } = "—";
	public string TelChainTorqueLine { get; private set; } = "—";
	public string TelChainGearLine { get; private set; } = "—";
	public string TelChainWheelsBody { get; private set; } = "—";

	private static string FmtEuler( Rotation r )
	{
		var a = r.Angles();
		return $"∠P{a.pitch:0} Y{a.yaw:0} R{a.roll:0}";
	}

	/// <summary>Канонич. разбор кватерниона (лучше для «руля», чем <see cref="Rotation.Angles"/> в спорных случаях).</summary>
	private static string FmtPyR( Rotation r ) =>
		$"PYR P{r.Pitch():0} Y{r.Yaw():0} R{r.Roll():0}";

	private static Lada2108Wheel PickFrontWheelForDebug( Lada2108Chassis c )
	{
		if ( c.Wheels is null || c.Wheels.Count == 0 )
			return null;
		foreach ( var w in c.Wheels )
		{
			if ( w is not { IsValid: true } || !w.IsFront )
				continue;
			if ( w.GameObject.Name.Contains( "fl", StringComparison.OrdinalIgnoreCase ) )
				return w;
		}

		return c.Wheels.FirstOrDefault( w => w is { IsValid: true } && w.IsFront );
	}

	private static float InchesPerSecToKmh( float inchesPerSec ) => MathX.InchToMeter( inchesPerSec ) * 3.6f;

	private void RefreshTelemetryLines()
	{
		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
		{
			TelSpeedFwd = TelSpeedAbs = TelInputs = "—";
			TelEngineRpm = TelEnginePct = TelEngineKw = TelEngineMaxKw = TelTorqueNm = TelTorquePeak = TelEngineRl = "—";
			TelGear = TelShiftTargets = "—";
			TelPowerMult = TelRpmMult = "—";
			TelDriverReg = "—";
			TelSteer = "—";
			TelWheelDbgTitle = TelWheelDbgChassisSteer = TelWheelDbgTSteerLocal = TelWheelDbgTSteerWorld = TelWheelDbgHub = TelWheelDbgVis = "—";
			TelWheelPhysTrace = TelWheelPhysSusp = "—";
			TelGroundChassis = TelGroundWheels = "—";
			TelChainKeys = TelChainDriver = TelChainThrottleLine = TelChainInputFlags = TelChainClutchLine = TelChainTorqueLine = TelChainGearLine = TelChainWheelsBody = "—";
			return;
		}

		// Скорости шасси в дюйм/с — как Controller.Velocity в Player.DrawSpeed (MathX.InchToMeter * 3.6 = км/ч).
		TelSpeedFwd = $"{InchesPerSecToKmh( c.ForwardSpeed ):0}";
		TelSpeedAbs = $"{InchesPerSecToKmh( c.TotalSpeed ):0}";
		TelInputs = $"{c.Throttle:0.00} / {c.Brakes:0.00} / {c.Handbrake:0.00}";

		var connOk = c.Driver is not null;
		var hasDriverId = c.DriverId != Guid.Empty;
		var seatOk = c.GameObject.Components.TryGet<Lada2108Vehicle>( out var veh ) && veh.Driver.IsValid();
		var reg = connOk ? "да" : "нет";
		TelDriverReg = $"регистр. {reg} · сиденье {(seatOk ? "да" : "нет")} · DriverId {(hasDriverId ? "да" : "нет")}";

		{
			var sIn = c.SteeringAngle;
			var dir = sIn < -0.08f ? "←" : sIn > 0.08f ? "→" : "·";
			TelSteer = $"{dir} ввод {sIn:0.00} · yaw {c.SteerAngle.yaw:0}°";
		}

		{
			var onGr = c.IsOnGround ? "да" : "нет";
			TelGroundChassis = $"IsOnGround {onGr} · ΣFz {c.CombinedLoad:0} Н";
			if ( c.Wheels is { Count: > 0 } )
			{
				var sorted = Lada2108Tune.WheelOrder.SortFlFrRlRr( c.Wheels );
				static string Yn( bool g ) => g ? "да" : "нет";
				if ( sorted.Count == 4 )
					TelGroundWheels = $"FL {Yn( sorted[0].IsOnGround )} · FR {Yn( sorted[1].IsOnGround )} · RL {Yn( sorted[2].IsOnGround )} · RR {Yn( sorted[3].IsOnGround )}";
				else
				{
					var parts = new List<string>( sorted.Count );
					for ( var i = 0; i < sorted.Count; i++ )
						parts.Add( $"{sorted[i].GameObject.Name}:{Yn( sorted[i].IsOnGround )}" );
					TelGroundWheels = string.Join( " · ", parts );
				}
			}
			else
				TelGroundWheels = "—";

			var wDbg = PickFrontWheelForDebug( c );
			if ( wDbg is { IsValid: true } )
			{
				var sa = wDbg.DebugChassisSteerAngle;
				TelWheelDbgTitle = $"{wDbg.GameObject.Name} · UpdateVisuals skip:{(wDbg.DebugUpdateVisualsSkipped ? "да" : "нет")} · земля {(wDbg.IsOnGround ? "да" : "нет")}";
				TelWheelDbgChassisSteer = $"шасси SteerAngle P{sa.pitch:0} Y{sa.yaw:0} R{sa.roll:0}";
				var loc = wDbg.DebugSteerLocalRotation;
				TelWheelDbgTSteerLocal =
					$"{FmtPyR( loc )} · from° P{wDbg.DebugSteerFromPitch:0} Y{wDbg.DebugSteerFromYaw:0} R{wDbg.DebugSteerFromRoll:0} · sm×{wDbg.SteerMultiplier:0.##} · ly{wDbg.LocalPosition.y:0}";
				TelWheelDbgTSteerWorld = $"{FmtPyR( wDbg.DebugSteerBasisRotation )} · {FmtEuler( wDbg.DebugSteerBasisRotation )}";
				TelWheelDbgHub = $"{FmtPyR( wDbg.DebugHubWorldRotation )} · {FmtEuler( wDbg.DebugHubWorldRotation )}";
				TelWheelDbgVis = $"{FmtPyR( wDbg.DebugWheelVisualWorldRotation )} · {FmtEuler( wDbg.DebugWheelVisualWorldRotation )}";
				if ( Lada2108Wheel.WheelPhysDebug != 0 )
				{
					var cyl = wDbg.DebugPhysUsedCylinder ? "цилиндр" : "луч+";
					TelWheelPhysTrace =
						$"{cyl} · spd {wDbg.DebugPhysTraceSpeed:0} · hit {wDbg.DebugPhysHitCount}/3 · ctrHit {(wDbg.DebugPhysTraceHit ? "да" : "нет")} · solid {(wDbg.DebugPhysStartedSolid ? "да" : "нет")} · reach {wDbg.DebugPhysRayReachM:0.###}m";
					TelWheelPhysSusp =
						$"len {wDbg.DebugPhysCurrentLengthM:0.###} · raw→clmp {wDbg.DebugPhysCompressionRawM:0.###}→{wDbg.DebugPhysCompressionUsedM:0.###} · Fz {wDbg.DebugPhysFzPointN:0}→{wDbg.DebugPhysFzAfterMaxN:0} · dV {wDbg.DebugPhysDamperVelMs:0}";
				}
				else
					TelWheelPhysTrace = TelWheelPhysSusp = "—";
			}
			else
			{
				TelWheelDbgTitle = "колесо FL не найдено";
				TelWheelDbgChassisSteer = TelWheelDbgTSteerLocal = TelWheelDbgTSteerWorld = TelWheelDbgHub = TelWheelDbgVis = "—";
				TelWheelPhysTrace = TelWheelPhysSusp = "—";
			}
		}

		if ( c.Engine is { IsValid: true } eng )
		{
			TelEngineRpm = $"{eng.OutputRPM:0}";
			TelEnginePct = $"{eng.RPMPercent * 100f:0}%";
			TelEngineKw = $"{eng.generatedPower:0}";
			TelEngineMaxKw = $"{eng.GetMaxPowerKw():0}";
			TelTorqueNm = $"{eng.GeneratedTorqueNm:0}";
			TelTorquePeak = $"{eng.EstimatedPeakTorque:0} @ {eng.EstimatedPeakTorqueRPM:0}";
			TelEngineRl = eng.RevLimiterActive ? "да" : "нет";
			TelPowerMult = $"{eng.PowerMult:0.###}";
			TelRpmMult = $"{eng.RPMMult:0.###}";
		}
		else
		{
			TelEngineRpm = TelEnginePct = TelEngineKw = TelEngineMaxKw = TelTorqueNm = TelTorquePeak = TelEngineRl = "—";
			TelPowerMult = TelRpmMult = "—";
		}

		if ( c.Transmission is { IsValid: true } tr )
		{
			TelGear = $"{tr.GearName} · {tr.CurrentGearRatio:0.###}";
			TelShiftTargets = $"{tr.TargetUpshiftRPM:0} / {tr.TargetDownshiftRPM:0}";
		}
		else
		{
			TelGear = TelShiftTargets = "—";
		}

		// ——— цепочка ввод → сила (внизу вкладки «Динамика») ———
		{
			var wDown = Input.Down( "Forward" ) ? "да" : "нет";
			var sDown = Input.Down( "Backward" ) ? "да" : "нет";
			TelChainKeys = $"W {wDown} · S {sDown}";

			var conn = c.Driver is not null ? "да" : "нет";
			var loc = c.IsDriver ? "да" : "нет";
			var did = c.DriverId != Guid.Empty ? "да" : "нет";
			TelChainDriver = $"{conn} · {loc} · {did}";

			var thrPct = c.Throttle * 100f;
			var swPct = c.SwappedThrottle * 100f;
			var engPosPct = c.Engine is { IsValid: true } e0 ? e0.ThrottlePosition * 100f : float.NaN;
			TelChainThrottleLine = float.IsFinite( engPosPct )
				? $"{thrPct:0}% · {swPct:0}% · {engPosPct:0}%"
				: $"{thrPct:0}% · {swPct:0}% · —";

			TelChainInputFlags = $"{c.VerticalInput:0.00} · swap {(c.IsInputSwapped ? "да" : "нет")} · Any {(c.AnyInput ? "да" : "нет")} · {(c.EngineIgnition ? "да" : "нет")}";

			if ( c.Engine is { IsValid: true } engC )
			{
				var linked = engC.OutputNameHash != 0 ? "да" : "нет";
				var clEng = c.Clutch is { IsValid: true } cl ? $"{cl.Engagement * 100f:0}%" : "—";
				var clType = c.Clutch is { IsValid: true } cl2 ? cl2.СontrolType.ToString() : "—";
				TelChainClutchLine = $"{linked} · {clEng} · {clType}";

				var tEng = engC.OutputTorque;
				var tCl = c.Clutch is { IsValid: true } cl3 ? cl3.OutputTorque : float.NaN;
				var tTr = c.Transmission is { IsValid: true } tr0 ? tr0.OutputTorque : float.NaN;
				TelChainTorqueLine = float.IsFinite( tCl ) && float.IsFinite( tTr )
					? $"{tEng:0} · {tCl:0} · {tTr:0}"
					: float.IsFinite( tCl )
						? $"{tEng:0} · {tCl:0} · —"
						: $"{tEng:0} · — · —";
			}
			else
			{
				TelChainClutchLine = "— · — · —";
				TelChainTorqueLine = "— · — · —";
			}

			if ( c.Transmission is { IsValid: true } tr1 )
			{
				var sh = tr1.IsShifting ? $"да {tr1.ShiftProgress * 100f:0}%" : "нет";
				TelChainGearLine = $"{tr1.GearName} · {tr1.CurrentGearRatio:0.###} · {sh}";
			}
			else
				TelChainGearLine = "— · — · —";

			float sumDrive = 0f;
			float sumAbsF = 0f;
			Vector3 sumF = default;
			if ( c.Wheels is not null )
			{
				foreach ( var w in c.Wheels )
				{
					if ( w is not { IsValid: true } )
						continue;
					sumDrive += w.DriveTorque;
					var f = w.DebugLastAppliedForce;
					sumAbsF += f.Length;
					sumF += f;
				}
			}

			TelChainWheelsBody = $"{sumDrive:0} · {sumAbsF:0} · {sumF.x:0},{sumF.y:0},{sumF.z:0}";
		}
	}

	// ——— вкладка «Статика» (только показ, из Lada2108Tune + с шасси если есть) ———
	public string StMassTune { get; private set; } = "";
	public string StMassLive { get; private set; } = "—";
	public string StSteerTune { get; private set; } = "";
	public string StSteerLive { get; private set; } = "—";
	public string StIdle { get; private set; } = "";
	public string StMaxKw { get; private set; } = "";
	public string StRevLim { get; private set; } = "";
	public string StFinal { get; private set; } = "";
	public string StShift { get; private set; } = "";
	public string StSpring { get; private set; } = "";
	public string StDamper { get; private set; } = "";
	public string StGrip { get; private set; } = "";
	public string StPeak { get; private set; } = "";
	public string StEngPeakTorque { get; private set; } = "—";
	public string StRestLenTune { get; private set; } = "";
	public string StRestLenLive { get; private set; } = "—";
	public string StHubDrop { get; private set; } = "";
	public string StDebugDrive { get; private set; } = "—";

	private void RefreshStaticDisplay()
	{
		StMassTune = $"{Lada2108Tune.Chassis.MassKg:0}";
		StSteerTune = $"{Lada2108Tune.Steering.MaxSteerAngleDeg:0}";
		StIdle = $"{Lada2108Tune.Motor.IdleRpm:0}";
		StMaxKw = $"{Lada2108Tune.Motor.MaxPowerKw:0}";
		StRevLim = $"{Lada2108Tune.Motor.RevLimiterRpm:0}";
		StFinal = $"{Lada2108Tune.Gearbox.FinalGearRatio:0.###}";
		StShift = $"{Lada2108Tune.Gearbox.UpshiftRpm:0} / {Lada2108Tune.Gearbox.DownshiftRpm:0}";
		StSpring = $"{Lada2108Tune.Wheel.SpringStiffness:0}";
		StDamper = $"{Lada2108Tune.Wheel.ReboundStiffness:0} / {Lada2108Tune.Wheel.CompressionStiffness:0}";
		StGrip = $"{Lada2108Tune.Wheel.GripMult:0.###}";
		StPeak = $"{Lada2108Tune.Wheel.PeakForwardFriction:0} / {Lada2108Tune.Wheel.PeakSideFriction:0}";
		StRestLenTune = $"{Lada2108Tune.Wheel.RestLengthMeters:0.###}";

		if ( ResolveChassis() is { IsValid: true } c )
		{
			StMassLive = $"{c.Mass:0}";
			StSteerLive = $"{c.MaxSteerAngle:0}";
			if ( c.Engine is { IsValid: true } eng )
				StEngPeakTorque = $"{eng.EstimatedPeakTorque:0} Н·м @ {eng.EstimatedPeakTorqueRPM:0} RPM";
			else
				StEngPeakTorque = "—";

			var wt = c.WheelTuneAll;
			StRestLenLive = wt is not null ? $"{wt.RestLength:0.###}" : "—";
			StHubDrop = wt is not null
				? $"{Lada2108Tune.Wheel.TraceHubDropMeters:0.###} / {wt.TraceHubDropMeters:0.###}"
				: $"{Lada2108Tune.Wheel.TraceHubDropMeters:0.###}";
			StDebugDrive = $"{(c.DebugDriveTorqueOverride ? "вкл" : "выкл")} · {c.DebugDriveTorqueNm:0} Н·м на моторное колесо";
		}
		else
		{
			StMassLive = StSteerLive = "—";
			StEngPeakTorque = "—";
			StRestLenLive = "—";
			StHubDrop = $"{Lada2108Tune.Wheel.TraceHubDropMeters:0.###}";
			StDebugDrive = "—";
		}
	}

	protected override int BuildHash()
	{
		var hide = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		if ( TuneHud == 0 )
			return HashCode.Combine( 0, hide );

		var c = ResolveChassis();
		if ( c is not { IsValid: true } )
			return HashCode.Combine( TuneHud, ActiveTab, hide, 0 );

		var engRpm = 0;
		var engPct = 0;
		var engKw = 0;
		var engMaxKw = 0;
		var engTq = 0;
		var engTqPeak = 0;
		var erl = false;
		if ( c.Engine is { IsValid: true } e )
		{
			engRpm = (int)e.OutputRPM;
			engPct = (int)(e.RPMPercent * 1000f );
			engKw = (int)e.generatedPower;
			engMaxKw = (int)e.GetMaxPowerKw();
			engTq = (int)e.GeneratedTorqueNm;
			engTqPeak = (int)e.EstimatedPeakTorque;
			erl = e.RevLimiterActive;
		}

		var g = 0;
		var cr = 0;
		var tu = 0;
		var td = 0;
		if ( c.Transmission is { IsValid: true } tr )
		{
			g = tr.Gear;
			cr = (int)(tr.CurrentGearRatio * 1000f );
			tu = (int)tr.TargetUpshiftRPM;
			td = (int)tr.TargetDownshiftRPM;
		}

		var connOk = c.Driver is not null ? 1 : 0;
		var hasDriverId = c.DriverId != Guid.Empty ? 1 : 0;
		var seatOk = c.GameObject.Components.TryGet<Lada2108Vehicle>( out var veh ) && veh.Driver.IsValid() ? 1 : 0;

		var h0 = HashCode.Combine(
			HashCode.Combine(
				TuneHud,
				ActiveTab,
				hide ? 1 : 0,
				(int)(InchesPerSecToKmh( c.ForwardSpeed ) * 10f ),
				(int)(InchesPerSecToKmh( c.TotalSpeed ) * 10f ),
				(int)(c.Throttle * 100f ),
				engRpm,
				engPct ),
			connOk,
			hasDriverId,
			seatOk,
			c.IsOnGround ? 1 : 0,
			(int)c.CombinedLoad,
			c.DebugDriveTorqueOverride ? 1 : 0,
			(int)c.DebugDriveTorqueNm );
		var hSteer = HashCode.Combine( (int)(c.SteeringAngle * 1000f ), (int)(c.SteerAngle.yaw * 10f ) );
		var wDbg = PickFrontWheelForDebug( c );
		var hubYaw = 0;
		var hubPitch = 0;
		var localSteerY = 0;
		var wSkip = 0;
		var physWheelH = 0;
		if ( wDbg is { IsValid: true } )
		{
			hubYaw = (int)wDbg.DebugHubWorldRotation.Yaw();
			hubPitch = (int)wDbg.DebugHubWorldRotation.Pitch();
			localSteerY = (int)wDbg.DebugSteerLocalRotation.Yaw();
			wSkip = wDbg.DebugUpdateVisualsSkipped ? 1 : 0;
			if ( Lada2108Wheel.WheelPhysDebug != 0 )
			{
				physWheelH = HashCode.Combine( wDbg.DebugPhysHitCount, wDbg.DebugPhysTraceHit ? 1 : 0, wDbg.DebugPhysUsedCylinder ? 1 : 0,
					(int)(wDbg.DebugPhysCompressionRawM * 1000f ), (int)wDbg.DebugPhysFzPointN, (int)wDbg.DebugPhysDamperVelMs );
			}
		}

		var h1 = HashCode.Combine(
			engKw,
			engMaxKw,
			engTq,
			engTqPeak,
			erl ? 1 : 0,
			g,
			cr,
			tu );
		var hWheel = HashCode.Combine( hubYaw, hubPitch, localSteerY, wSkip, physWheelH );
		var wtRl = 0;
		var wtHd = 0;
		var wtRb = 0;
		var wtCs = 0;
		if ( c.WheelTuneAll is { } wta )
		{
			wtRl = (int)(wta.RestLength * 1000f );
			wtHd = (int)(wta.TraceHubDropMeters * 1000f );
			wtRb = (int)wta.ReboundStiffness;
			wtCs = (int)wta.CompressionStiffness;
		}

		var h2 = HashCode.Combine(
			h1,
			td,
			StMassLive.GetHashCode(),
			StSteerLive.GetHashCode(),
			HashCode.Combine( hSteer, hWheel ),
			wtRl,
			HashCode.Combine( wtHd, wtRb, wtCs ) );

		var chainH = 0;
		if ( c.Wheels is not null )
		{
			foreach ( var w in c.Wheels )
			{
				if ( w is not { IsValid: true } )
					continue;
				chainH = HashCode.Combine( chainH, (int)w.DriveTorque, (int)w.DebugLastAppliedForce.Length, w.IsOnGround ? 1 : 0 );
			}
		}

		if ( c.Engine is { IsValid: true } engH )
			chainH = HashCode.Combine( chainH, (int)engH.OutputTorque, engH.OutputNameHash, (int)(engH.ThrottlePosition * 1000f ) );
		if ( c.Clutch is { IsValid: true } clH )
			chainH = HashCode.Combine( chainH, (int)(clH.Engagement * 1000f ), (int)clH.OutputTorque );
		if ( c.Transmission is { IsValid: true } trH )
			chainH = HashCode.Combine( chainH, (int)trH.OutputTorque, trH.IsShifting ? 1 : 0, (int)(trH.ShiftProgress * 1000f ) );

		var keyBits = (Input.Down( "Forward" ) ? 1 : 0) | (Input.Down( "Backward" ) ? 2 : 0);
		chainH = HashCode.Combine( chainH, keyBits, c.IsInputSwapped ? 1 : 0, c.AnyInput ? 1 : 0, (int)(c.VerticalInput * 1000f ), c.EngineIgnition ? 1 : 0 );

		return HashCode.Combine( h0, h2, chainH, Lada2108Wheel.WheelPhysDebug );
	}
}
