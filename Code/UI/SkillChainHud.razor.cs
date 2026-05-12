using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo;
using VeloxNeo.Driving;

namespace Sandbox.UI;

[Title( "Skill Chain HUD" )]
[Category( "UI" )]
public sealed partial class SkillChainHud : PanelComponent
{
	// ─── Entry ────────────────────────────────────────────────────────────────

	private sealed class SkillEntry
	{
		public string Label;
		public string PointsText;  // "+250"
		public float  ExpiresAt;

		public bool IsFading => Time.Now >= (double)(ExpiresAt - FadeSeconds);
	}

	// ─── Event definitions: (base score, multiplier delta) ────────────────────

	private static readonly int[]   SpeedThresholds    = { 100, 200, 300, 400, 500 };
	private static readonly int[]   ThresholdScore     = { 100, 200, 300, 400, 500 };
	private static readonly float[] ThresholdMultDelta = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };

	// Speed streak
	private const int   StreakScore     = 150;
	private const float StreakMultDelta = 0.1f;

	// Drift grades: fired while the drift is active, based on duration
	private const float DriftMinDuration  = 1f;
	private const int   DriftScoreShort   = 100;   // 1–2 s
	private const int   DriftScoreMid     = 200;   // 2–4 s
	private const int   DriftScoreLong    = 350;   // 4+ s
	private const float DriftMultShort    = 0.1f;
	private const float DriftMultMid      = 0.2f;
	private const float DriftMultLong     = 0.3f;
	private const int   HighSpeedDriftScore = 300;
	private const float HighSpeedDriftMultDelta = 0.25f;

	// Near miss
	private const int   NearMissScore     = 200;
	private const float NearMissMultDelta = 0.15f;

	// Air
	private const int   AirtimeScore      = 150;
	private const float AirtimeMultDelta  = 0.1f;
	private const int   SmoothLandingScore     = 250;
	private const float SmoothLandingMultDelta = 0.2f;

	// ─── Misc constants ───────────────────────────────────────────────────────

	private const float EntryLifeSeconds        = 3.5f;
	private const float FadeSeconds             = 0.5f;
	private const float ChainExpireSeconds      = 5f;
	private const float MoneyAwardEffectSeconds = 2.25f;
	private const int   MaxVisibleEntries       = 5;
	private const float MaxMultiplier           = 15.0f;
	private const long  PtsPerDollar           = 100L;

	private const float StreakMinKmh            = 150f;
	private const float StreakIntervalSeconds   = 5f;
	private const int   MaxStreakEventsPerChain = 3;
	private const float DriftMinAngle           = 20f;
	private const float DriftMinKmh            = 50f;
	private const float HighSpeedDriftMinKmh   = 150f;
	private const float HighSpeedDriftMinDuration = 1f;
	private const float DriftTransitionGraceSeconds = 1f;
	private const float NearMissMaxMeters       = 2.5f;
	private const float NearMissMinKmh          = 70f;
	private const float NearMissCooldownSeconds = 3f;
	private const float NearMissTraceIntervalSeconds = 0.05f;
	private const float AirtimeMinDurationSeconds = 0.35f;
	private const float AirtimeMinUpDot = 0.35f;
	private const float SmoothLandingMaxRollDegrees = 35f;
	private const float SmoothLandingMaxPitchDegrees = 35f;
	private const float CrashResetMinSpeed      = 500f;
	private const float AirCrashResetMinSpeed   = 1500f;
	private const float LandingCrashGraceSeconds = 0.75f;
	private const float CrashFxSeconds          = 1.8f;
	private const long  SoftMoneyCapDollars     = 500L;
	private const long  PostCapMoneyDivisor     = 4L;

	private static readonly string[] ComboSoundPaths =
	{
		"sounds/ui/combo1.sound",
		"sounds/ui/combo2.sound",
		"sounds/ui/combo3.sound",
		"sounds/ui/combo4.sound",
		"sounds/ui/combo5.sound",
		"sounds/ui/combo6.sound"
	};

	// ─── Singleton + runtime bootstrap ───────────────────────────────────────

	private static SkillChainHud _instance;
	private static GameObject    _hudObject;

	public static void UpdateRuntime()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying )
			return;

		var player = Player.FindLocalPlayer();
		if ( player?.Scene is not { IsValid: true } scene || scene.IsEditor )
			return;

		EnsureRuntimeHud( scene );
	}

	public static void NotifyLocalVehicleCrash( VeloxNeoChassis chassis, float normalSpeed )
	{
		if ( _instance is not { IsValid: true } || chassis is not { IsValid: true } )
			return;
		if ( _instance.FindLocalChassis() != chassis )
			return;

		var resetMinSpeed = _instance.IsInAirCrashGrace()
			? AirCrashResetMinSpeed
			: CrashResetMinSpeed;

		if ( normalSpeed < resetMinSpeed )
			return;

		_instance.ResetChainForCrash();
	}

	private static void EnsureRuntimeHud( Scene scene )
	{
		if ( _instance.IsValid() )
			return;

		var screenPanel = scene.GetAllComponents<ScreenPanel>()
			.FirstOrDefault( p => p is { IsValid: true } );

		if ( !screenPanel.IsValid() )
			return;

		_hudObject = new GameObject( true, "Skill Chain HUD Runtime" );
		_hudObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_hudObject.Parent = screenPanel.GameObject;
		_hudObject.AddComponent<SkillChainHud>();
	}

	// ─── Chain state ──────────────────────────────────────────────────────────

	private readonly List<SkillEntry> _entries = new();
	private int   _chainCount;
	private float _chainExpiresAt;
	private float _multiplier  = 1.0f;
	private long  _totalScore;
	private float _crashFxUntil;
	private int   _eventRevision;
	private Guid  _chainId = Guid.Empty;
	private float _chainPeakMultiplier = 1.0f;
	private string _moneyAwardText = "";
	private float _moneyAwardStartedAt;
	private float _moneyAwardUntil;
	private int   _lastHash;

	private bool ChainActive => _chainCount > 0 && Time.Now < (double)_chainExpiresAt;
	private bool ShowMoneyAward => Time.Now < (double)_moneyAwardUntil;
	private bool AnyContent  => ChainActive || _entries.Count > 0 || ShowMoneyAward;
	private bool ShowChain   => ChainActive;

	// ─── Tracking state ───────────────────────────────────────────────────────

	private readonly bool[] _thresholdTriggeredThisChain = new bool[5];
	private float _prevKmh;
	private float _streakAccum;
	private int _streakEventsThisChain;

	// Drift: track start time and emit grades while the drift is still active.
	private float _driftStartTime = -1f;
	private float _driftLostAt = -1f;
	private int _driftGradeFired;
	private bool _highSpeedDriftFired;

	private readonly Dictionary<Guid, float> _nearMissCooldown = new();
	private float _nearMissTraceAccum;
	private float _nearMissWallCooldownUntil;
	private bool _wasNearWall;

	private bool _wasAirborne;
	private float _airStartTime = -1f;
	private bool _airtimeFired;
	private float _landingCrashGraceUntil;

	// ─── Lifecycle ────────────────────────────────────────────────────────────

	protected override void OnStart()
	{
		_instance = this;
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _instance == this )
		{
			_instance  = null;
			_hudObject = null;
		}
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left     = 0f;
		Panel.Style.Top      = 0f;
		Panel.Style.ZIndex   = 112;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		var hideForTuneHud = VeloxNeoDriveTuneHud.TuneHud != 0;
		SetClass( "hide", hideHud || hideForTuneHud );

		if ( !Application.IsDedicatedServer )
			Tick();

		PruneEntries();

		var hash = BuildHash();
		if ( hash == _lastHash )
			return;

		_lastHash = hash;
		StateHasChanged();
	}

	// ─── Tick ─────────────────────────────────────────────────────────────────

	private void Tick()
	{
		var chassis = FindLocalChassis();
		TickChainExpiry();
		if ( chassis is null )
		{
			_streakAccum   = 0;
			_driftStartTime = -1f;
			_wasAirborne = false;
			_airStartTime = -1f;
			_airtimeFired = false;
			return;
		}

		float kmh   = chassis.TotalSpeed.InchToMeter() * 3.6f;
		float drift = chassis.GetDriftAngle();

		TickThresholds( kmh );
		TickStreak( kmh );
		TickDrift( drift, kmh );
		TickNearMiss( chassis, kmh );
		TickAirtime( chassis );

		_prevKmh = kmh;
	}

	private void TickThresholds( float kmh )
	{
		for ( int i = 0; i < SpeedThresholds.Length; i++ )
		{
			int thr = SpeedThresholds[i];

			if ( !_thresholdTriggeredThisChain[i] && _prevKmh < thr && kmh >= thr )
			{
				FireEvent( $"{thr} KM/H", ThresholdScore[i], ThresholdMultDelta[i] );
				_thresholdTriggeredThisChain[i] = true;
			}
		}
	}

	private void TickStreak( float kmh )
	{
		if ( _streakEventsThisChain >= MaxStreakEventsPerChain )
			return;

		if ( kmh >= StreakMinKmh )
		{
			_streakAccum += Time.Delta;
			if ( _streakAccum >= StreakIntervalSeconds )
			{
				_streakAccum -= StreakIntervalSeconds;
				FireEvent( "SPEED STREAK", StreakScore, StreakMultDelta );
				_streakEventsThisChain++;
			}
		}
		else
		{
			_streakAccum = 0;
		}
	}

	private void TickDrift( float driftAngle, float kmh )
	{
		bool drifting = driftAngle >= DriftMinAngle && kmh >= DriftMinKmh;

		if ( drifting )
		{
			if ( _driftStartTime < 0 )
			{
				_driftStartTime = (float)Time.Now;
				_driftGradeFired = 0;
				_highSpeedDriftFired = false;
			}
			_driftLostAt = -1f;

			float duration = (float)Time.Now - _driftStartTime;
			FireDriftMilestone( duration );
			FireHighSpeedDriftMilestone( duration, kmh );
		}
		else if ( _driftStartTime >= 0 )
		{
			if ( _driftLostAt < 0 )
				_driftLostAt = (float)Time.Now;

			if ( (float)Time.Now - _driftLostAt > DriftTransitionGraceSeconds )
			{
				_driftStartTime = -1f;
				_driftLostAt = -1f;
				_driftGradeFired = 0;
				_highSpeedDriftFired = false;
			}
		}
	}

	private void FireDriftMilestone( float duration )
	{
		if ( duration >= 4f && _driftGradeFired < 3 )
		{
			FireEvent( "EPIC DRIFT", DriftScoreLong, DriftMultLong );
			_driftGradeFired = 3;
		}
		else if ( duration >= 2f && _driftGradeFired < 2 )
		{
			FireEvent( "GREAT DRIFT", DriftScoreMid, DriftMultMid );
			_driftGradeFired = 2;
		}
		else if ( duration >= DriftMinDuration && _driftGradeFired < 1 )
		{
			FireEvent( "DRIFT", DriftScoreShort, DriftMultShort );
			_driftGradeFired = 1;
		}
	}

	private void FireHighSpeedDriftMilestone( float duration, float kmh )
	{
		if ( _highSpeedDriftFired )
			return;
		if ( kmh < HighSpeedDriftMinKmh )
			return;
		if ( duration < HighSpeedDriftMinDuration )
			return;

		FireEvent( "HIGH SPEED DRIFT", HighSpeedDriftScore, HighSpeedDriftMultDelta );
		_highSpeedDriftFired = true;
	}

	private void TickNearMiss( VeloxNeoChassis myChassis, float myKmh )
	{
		if ( myKmh < NearMissMinKmh )
		{
			_nearMissTraceAccum = 0f;
			_wasNearWall = false;
			return;
		}

		var myPos = myChassis.WorldPosition;
		var now   = (float)Time.Now;

		foreach ( var other in Scene.GetAllComponents<VeloxNeoChassis>() )
		{
			if ( !other.IsValid() || other == myChassis )
				continue;

			var id = other.GameObject.Id;
			if ( _nearMissCooldown.TryGetValue( id, out float cd ) && now < cd )
				continue;

			float distMeters = MathX.InchToMeter( (other.WorldPosition - myPos).Length );
			if ( distMeters > NearMissMaxMeters )
				continue;

			_nearMissCooldown[id] = now + NearMissCooldownSeconds;
			FireEvent( "NEAR MISS", NearMissScore, NearMissMultDelta );
		}

		_nearMissTraceAccum += Time.Delta;
		if ( _nearMissTraceAccum < NearMissTraceIntervalSeconds )
			return;

		_nearMissTraceAccum = 0f;
		if ( now < _nearMissWallCooldownUntil )
			return;

		bool nearWall = TryTraceSideNearMiss( myChassis );
		if ( nearWall && !_wasNearWall )
		{
			_nearMissWallCooldownUntil = now + NearMissCooldownSeconds;
			FireEvent( "NEAR MISS", NearMissScore, NearMissMultDelta );
		}
		_wasNearWall = nearWall;
	}

	private bool TryTraceSideNearMiss( VeloxNeoChassis chassis )
	{
		var origin = chassis.WorldPosition + Vector3.Up * 40f;
		var reach = NearMissMaxMeters.MeterToInch();
		var right = chassis.WorldRotation.Right;
		var root = chassis.GameObject.Root;

		return TraceSide( origin, origin + right * reach, root )
			|| TraceSide( origin, origin - right * reach, root );
	}

	private bool TraceSide( Vector3 start, Vector3 end, GameObject ignoreRoot )
	{
		var tr = Scene.Trace.Ray( start, end )
			.IgnoreGameObjectHierarchy( ignoreRoot )
			.WithoutTags( "trigger", "player", "npc", "car" )
			.IgnoreDynamic()
			.Run();

		return tr.Hit && !tr.StartedSolid;
	}

	private void TickAirtime( VeloxNeoChassis chassis )
	{
		if ( IsFullyAirborneForSkill( chassis ) )
		{
			if ( !_wasAirborne )
			{
				_wasAirborne = true;
				_airStartTime = (float)Time.Now;
				_airtimeFired = false;
			}

			var duration = (float)Time.Now - _airStartTime;
			if ( !_airtimeFired && duration >= AirtimeMinDurationSeconds )
			{
				FireEvent( "AIRTIME", AirtimeScore, AirtimeMultDelta );
				_airtimeFired = true;
			}

			return;
		}

		if ( !_wasAirborne )
			return;

		var airDuration = (float)Time.Now - _airStartTime;
		if ( airDuration >= AirtimeMinDurationSeconds && _airtimeFired && IsSmoothLanding( chassis ) )
			FireEvent( "SMOOTH LANDING", SmoothLandingScore, SmoothLandingMultDelta );

		if ( airDuration >= AirtimeMinDurationSeconds )
			_landingCrashGraceUntil = (float)Time.Now + LandingCrashGraceSeconds;

		_wasAirborne = false;
		_airStartTime = -1f;
		_airtimeFired = false;
	}

	private static bool IsFullyAirborneForSkill( VeloxNeoChassis chassis )
	{
		if ( chassis.WorldRotation.Up.Dot( Vector3.Up ) < AirtimeMinUpDot )
			return false;

		if ( chassis.Wheels is null || chassis.Wheels.Count == 0 )
			return !chassis.IsOnGround;

		foreach ( var wheel in chassis.Wheels )
		{
			if ( wheel is { IsValid: true, IsOnGround: true } )
				return false;
		}

		return true;
	}

	private bool IsInAirCrashGrace()
	{
		return _wasAirborne || Time.Now < (double)_landingCrashGraceUntil;
	}

	private static bool IsSmoothLanding( VeloxNeoChassis chassis )
	{
		if ( chassis.Wheels is null || chassis.Wheels.Count < 4 )
			return false;

		foreach ( var wheel in chassis.Wheels )
		{
			if ( wheel is not { IsValid: true, IsOnGround: true } )
				return false;
		}

		return MathF.Abs( chassis.WorldRotation.Roll() ) <= SmoothLandingMaxRollDegrees
			&& MathF.Abs( chassis.WorldRotation.Pitch() ) <= SmoothLandingMaxPitchDegrees;
	}

	private void TickChainExpiry()
	{
		if ( _chainCount > 0 && Time.Now >= (double)_chainExpiresAt )
		{
			AwardCompletedChain();
			ResetChainState( clearEntries: true );
		}
	}

	// ─── Event helpers ────────────────────────────────────────────────────────

	private void FireEvent( string label, int baseScore, float multDelta )
	{
		if ( !ChainActive )
		{
			// New chain: reset
			ResetChainState( clearEntries: true );
			_chainId = Guid.NewGuid();
		}

		PlayComboSoundForMultiplier( _multiplier );

		long pts = (long)Math.Round( baseScore * _multiplier );
		_totalScore += pts;

		_multiplier = Math.Min( _multiplier + multDelta, MaxMultiplier );
		_chainPeakMultiplier = Math.Max( _chainPeakMultiplier, _multiplier );

		_chainCount++;
		_chainExpiresAt = (float)Time.Now + ChainExpireSeconds;

		_entries.Add( new SkillEntry
		{
			Label      = label,
			PointsText = $"+{pts}",
			ExpiresAt  = (float)Time.Now + EntryLifeSeconds,
		} );

		while ( _entries.Count > MaxVisibleEntries )
			_entries.RemoveAt( 0 );

		_eventRevision++;
	}

	private static void PlayComboSoundForMultiplier( float multiplier )
	{
		if ( Application.IsDedicatedServer )
			return;
		if ( !GamePreferences.ComboChainSounds )
			return;

		var index = Math.Clamp( (int)MathF.Floor( multiplier ) - 1, 0, ComboSoundPaths.Length - 1 );
		Sound.Play( ComboSoundPaths[index] );
	}

	private void ResetChainState( bool clearEntries = false )
	{
		_chainCount = 0;
		_multiplier = 1.0f;
		_chainPeakMultiplier = 1.0f;
		_totalScore = 0;
		_chainId = Guid.Empty;
		_streakEventsThisChain = 0;
		_streakAccum = 0;
		Array.Clear( _thresholdTriggeredThisChain, 0, _thresholdTriggeredThisChain.Length );

		if ( clearEntries )
			_entries.Clear();
	}

	private void AwardCompletedChain()
	{
		var money = CalculateDisplayMoney( _totalScore );
		if ( money <= 0 || _chainId == Guid.Empty )
			return;

		var playerData = Player.FindLocalPlayer()?.PlayerData;
		if ( playerData is not { IsValid: true } )
			return;

		_moneyAwardText = $"+{money}$";
		_moneyAwardStartedAt = (float)Time.Now;
		_moneyAwardUntil = _moneyAwardStartedAt + MoneyAwardEffectSeconds;

		var chainIdText = _chainId.ToString( "N" );
		var vehicleId = FindLocalChassis() is { IsValid: true } chassis
			? VehicleCloudId.Resolve( chassis.GameObject )
			: "";
		_ = PlayerVehicleCloudSync.PushSkillChainRecordAsync(
			playerData.SteamId,
			new SkillChainRecordCloudDto
			{
				Score = _totalScore,
				Multiplier = _chainPeakMultiplier,
				EventsCount = _chainCount,
				Money = money,
				VehicleId = vehicleId ?? ""
			} );

		if ( !Networking.IsActive || Networking.IsHost )
		{
			EconomyService.AwardMoney(
				playerData,
				$"skillchain:{playerData.SteamId}:{chainIdText}",
				money,
				"skill_chain",
				new Dictionary<string, object>
				{
					["score"] = _totalScore,
					["multiplier"] = Math.Round( _chainPeakMultiplier, 2, MidpointRounding.AwayFromZero ),
					["eventsCount"] = _chainCount
				},
				showHudDelta: false );
		}
		else
		{
			playerData.RpcSubmitSkillChainReward(
				chainIdText,
				money,
				_totalScore,
				_chainPeakMultiplier,
				_chainCount );
		}

		_eventRevision++;
	}

	private void ResetChainForCrash()
	{
		if ( !ChainActive )
			return;

		_entries.Clear();
		_entries.Add( new SkillEntry
		{
			Label = "CRASH",
			PointsText = "COMBO LOST",
			ExpiresAt = (float)Time.Now + EntryLifeSeconds,
		} );

		ResetChainState();
		_driftStartTime = -1f;
		_driftLostAt = -1f;
		_driftGradeFired = 0;
		_highSpeedDriftFired = false;
		_wasAirborne = false;
		_airStartTime = -1f;
		_airtimeFired = false;
		_landingCrashGraceUntil = 0f;
		_crashFxUntil = (float)Time.Now + CrashFxSeconds;
		_eventRevision++;
	}

	private void PruneEntries()
	{
		if ( _crashFxUntil > 0f && Time.Now >= (double)_crashFxUntil )
		{
			_entries.Clear();
			_crashFxUntil = 0f;
			_eventRevision++;
			return;
		}

		for ( int i = _entries.Count - 1; i >= 0; i-- )
		{
			if ( Time.Now >= (double)(_entries[i].ExpiresAt + FadeSeconds) )
				_entries.RemoveAt( i );
		}
	}

	// ─── Scene helpers ────────────────────────────────────────────────────────

	private VeloxNeoChassis FindLocalChassis()
	{
		var controller = Player.FindLocalPlayer()?.Controller;
		if ( !controller.IsValid() ) return null;

		VeloxNeoVehicle.Seat driverSeat = null;
		foreach ( var seat in Scene.GetAll<VeloxNeoVehicle.Seat>() )
		{
			if ( seat.IsOccupied && seat.GetOccupant() == controller
				 && seat.Vehicle.IsValid() && seat.IsDriver )
			{
				driverSeat = seat;
				break;
			}
		}

		if ( !driverSeat.IsValid() ) return null;

		return driverSeat.GameObject.Root
			?.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
	}

	// ─── Razor helpers ────────────────────────────────────────────────────────

	private string MultiplierText
	{
		get
		{
			var inv = System.Globalization.CultureInfo.InvariantCulture;
			return _multiplier.ToString( "0.0", inv );
		}
	}

	private string ComboTierClass => _multiplier switch
	{
		>= 10f => "tier-purple",
		>= 5f  => "tier-red",
		>= 2.5f => "tier-yellow",
		_      => "tier-base",
	};

	private string CrashFxClass => Time.Now < (double)_crashFxUntil ? "crashing" : "";

	private string TotalScoreText => $"{_totalScore:N0} PTS";
	private string TotalMoneyText => $"${CalculateDisplayMoney( _totalScore )}";

	private string ChatAvoidStyle
	{
		get
		{
			return ShouldRaiseAboveChat()
				? "top: 20%;"
				: "";
		}
	}

	private string MoneyAwardStyle
	{
		get
		{
			var inv = System.Globalization.CultureInfo.InvariantCulture;
			var elapsed = (float)Time.Now - _moneyAwardStartedAt;
			var fraction = Math.Clamp( elapsed / MoneyAwardEffectSeconds, 0f, 1f );
			var alpha = 1f - fraction;
			var y = -42f * fraction;
			return $"opacity: {alpha.ToString( "0.00", inv )}; transform: translateY( {y.ToString( "0.0", inv )}px );";
		}
	}

	private static long CalculateDisplayMoney( long score )
	{
		var rawDollars = score / PtsPerDollar;
		if ( rawDollars <= SoftMoneyCapDollars )
			return rawDollars;

		var extra = rawDollars - SoftMoneyCapDollars;
		return SoftMoneyCapDollars + extra / PostCapMoneyDivisor;
	}

	private static bool ShouldRaiseAboveChat()
	{
		return Chat.IsPanelOpen || Chat.VisibleClosedMessageCount >= 3;
	}

	private string TimerWidthStyle
	{
		get
		{
			if ( !ChainActive ) return "width: 0%;";
			var inv = System.Globalization.CultureInfo.InvariantCulture;
			float pct = Math.Clamp( (_chainExpiresAt - (float)Time.Now) / ChainExpireSeconds * 100f, 0f, 100f );
			return $"width: {pct.ToString( "0.0", inv )}%;";
		}
	}

	protected override int BuildHash() => HashCode.Combine(
		HashCode.Combine(
			_entries.Count,
			_entries.Count( e => e.IsFading ),
			_eventRevision,
			ChainActive,
			ChainActive ? (int)((_chainExpiresAt - (float)Time.Now) * 10f) : 0 ),
		HashCode.Combine(
			(int)(_multiplier * 10),
			Time.Now < (double)_crashFxUntil,
			ShowMoneyAward ? (int)(((float)Time.Now - _moneyAwardStartedAt) * 10f) : 0,
			ShouldRaiseAboveChat(),
			_totalScore,
			CalculateDisplayMoney( _totalScore ) )
	);
}
