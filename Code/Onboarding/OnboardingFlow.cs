using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public enum OnboardingTaskState
{
	Inactive,
	Active,
	Completed
}

public readonly record struct OnboardingTaskView( string Title, OnboardingTaskState State );
public readonly record struct OnboardingTargetView( string Title, Vector3 WorldPosition );

public static class OnboardingFlow
{
	private const string CompletedCookieKey = "xproj_onboarding_v1_completed";
	private const float HintDurationSeconds = 8f;
	private const float FinalHintDurationSeconds = 6f;
	public const int DragstripCompletedStep = 3;
	public const int CompletedStep = 5;

	private static readonly string[] TaskTitles =
	{
		"Spawn your first LADA",
		"Tune your LADA",
		"Test your LADA speed",
		"Become a Taxi Driver",
		"Complete your first fare"
	};

	private static readonly string[] HintTitles =
	{
		"Welcome, rookie",
		"Make it yours",
		"Time to send it",
		"Earn some money",
		"First fare"
	};

	private static readonly string[][] HintMessages =
	{
		new[]
		{
			"Welcome to our LADA racing game.",
			"Find the big LADA button and press it to spawn your first car."
		},
		new[]
		{
			"Nice, you got wheels.",
			"Drive into a tuning shop, open the tune menu, then close it when your LADA feels personal."
		},
		new[]
		{
			"Build is ready.",
			"Hit the dragstrip and post any clean time to prove your LADA is alive."
		},
		new[]
		{
			"Let's earn some money with your first job.",
			"Press P  ->  Jobs  ->  Taxi Driver"
		},
		new[]
		{
			"Great, you are on duty.",
			"Pick up your first passenger and drive them to their destination."
		}
	};

	private static GameObject _hudObject;
	private static OnboardingHud _hud;
	private static bool _active;
	private static bool _debugActive;
	private static int _currentTask;
	private static string _hintTitle = "";
	private static IReadOnlyList<string> _hintLines = Array.Empty<string>();
	private static float _hintUntil;
	private static bool _tuneshopOpenedForTask;
	private static bool _cloudPushRunning;
	private static int? _pendingCloudStep;
	private static int _cloudProgressStep;

	public static int Revision { get; private set; }
	public static bool IsActive => _active;
	public static int CurrentTask => _currentTask;
	public static int CloudProgressStep => _cloudProgressStep;
	public static bool IsTaxiNavigationStep => _active && _currentTask == 4;
	public static bool IsHintVisible => IsPersistentHintStep || (float)Time.Now < _hintUntil;
	public static bool IsFinishedWaitingForHint => !_active && IsHintVisible;
	public static string HintTitle => _hintTitle;
	public static IReadOnlyList<string> HintLines => _hintLines;
	public static bool ShouldDestroyHud => !_active && !IsHintVisible && _hudObject.IsValid();
	private static bool IsPersistentHintStep => _active && _currentTask == 3;

	public static IReadOnlyList<OnboardingTaskView> Tasks
	{
		get
		{
			var tasks = new OnboardingTaskView[TaskTitles.Length];
			for ( var i = 0; i < TaskTitles.Length; i++ )
			{
				var state = i < _currentTask
					? OnboardingTaskState.Completed
					: i == _currentTask && _active
						? OnboardingTaskState.Active
						: OnboardingTaskState.Inactive;
				tasks[i] = new OnboardingTaskView( TaskTitles[i], state );
			}

			return tasks;
		}
	}

	public static void TryStartForCloudRow( PlayerStatsHttp.PlayerLocalStatsData row )
	{
		if ( row is not null && row.OnboardingStep >= CompletedStep )
		{
			_cloudProgressStep = CompletedStep;
			Game.Cookies.Set( CompletedCookieKey, "1" );
			Sandbox.Services.Achievements.Unlock( "racer" );
			return;
		}

		if ( row is null && Game.Cookies.Get( CompletedCookieKey, "0" ) == "1" )
		{
			_cloudProgressStep = CompletedStep;
			Sandbox.Services.Achievements.Unlock( "racer" );
			return;
		}

		Start( debug: false, startTask: row is null ? 0 : Math.Clamp( row.OnboardingStep, 0, CompletedStep - 1 ), pushCloud: false );
	}

	public static void NotifyLadaSpawnerPressed()
	{
		CompleteCurrentTask( 0 );
	}

	public static void NotifyTuneshopClosedAfterOpen()
	{
		if ( !_tuneshopOpenedForTask )
			return;

		_tuneshopOpenedForTask = false;
		CompleteCurrentTask( 1 );
	}

	public static void NotifyTuneshopOpened()
	{
		if ( _active && _currentTask == 1 )
			_tuneshopOpenedForTask = true;
	}

	public static void NotifyDragstripFinished( bool cloudProgressAlreadyPushed = false )
	{
		CompleteCurrentTask( 2, cloudProgressAlreadyPushed );
	}

	public static void NotifyTaxiJobSelected( Connection target )
	{
		if ( target is null )
			return;

		using ( Rpc.FilterInclude( target ) )
		{
			NotifyTaxiJobSelectedClient();
		}
	}

	public static void NotifyTaxiRideCompleted( Connection target )
	{
		if ( target is null )
			return;

		using ( Rpc.FilterInclude( target ) )
		{
			NotifyTaxiRideCompletedClient();
		}
	}

	[Rpc.Broadcast]
	private static void NotifyTaxiJobSelectedClient()
	{
		CompleteCurrentTask( 3 );
	}

	[Rpc.Broadcast]
	private static void NotifyTaxiRideCompletedClient()
	{
		CompleteCurrentTask( 4 );
	}

	public static bool TryGetCurrentTarget( Scene scene, Vector3 fromWorldPosition, out OnboardingTargetView target )
	{
		target = default;
		if ( !_active || scene is not { IsValid: true } )
			return false;

		var title = GetCurrentTargetTitle();
		if ( string.IsNullOrEmpty( title ) )
			return false;

		if ( !TryGetOnboardingTargetWorldPosition( scene, fromWorldPosition, out var worldPosition ) )
			return false;

		target = new OnboardingTargetView( title, worldPosition );
		return true;
	}

	/// <summary> Waypoints on экране для шагов 1–3 (задачи 0–2): точка цели + путь к иконке миникарты. </summary>
	public static bool TryGetOnboardingWaypoint( Scene scene, Vector3 fromWorldPosition, out OnboardingTargetView target, out string iconPathForUi )
	{
		target = default;
		iconPathForUi = "";

		if ( !_active || scene is not { IsValid: true } )
			return false;

		if ( _currentTask < 0 || _currentTask > 2 )
			return false;

		if ( !TryGetCurrentTarget( scene, fromWorldPosition, out target ) )
			return false;

		var icon = GetCurrentTargetIcon( scene, fromWorldPosition );
		var raw = icon.IsValid() ? icon.IconPath : null;
		if ( !string.IsNullOrWhiteSpace( raw ) )
		{
			var p = raw.Trim().Replace( '\\', '/' );
			iconPathForUi = p.StartsWith( '/' ) ? p : '/' + p;
		}
		else
		{
			iconPathForUi = _currentTask switch
			{
				0 => "/ui/minimap/lada.png",
				1 => "/ui/minimap/wrench.png",
				2 => "/ui/minimap/drag.png",
				_ => "/ui/minimap/navigation.png"
			};
		}

		return true;
	}

	public static bool IsCurrentTargetIcon( MinimapIcon icon, Vector3 fromWorldPosition )
	{
		if ( !_active || icon is not { IsValid: true } || icon.GameObject?.Scene is not { IsValid: true } scene )
			return false;

		var targetIcon = GetCurrentTargetIcon( scene, fromWorldPosition );
		if ( !targetIcon.IsValid() )
			return true;

		return targetIcon == icon;
	}

	public static void DestroyHud()
	{
		OnboardingWaypointHud.DestroyRuntimeHud();

		if ( _hudObject.IsValid() )
			_hudObject.Destroy();

		_hudObject = null;
		_hud = null;
	}

	[ConCmd( "onbdebug", Help = "Toggle onboarding debug. Usage: onbdebug 1 or onbdebug 0" )]
	private static void OnboardingDebugCommand( int enabled )
	{
		if ( enabled != 0 )
		{
			Game.Cookies.Set( CompletedCookieKey, "0" );
			var steamId = FindLocalSteamId();
			if ( SteamIdRules.IsUsableSteam64Id( steamId ) )
				_ = PlayerVehicleCloudSync.ResetOnboardingAsync( steamId );
			else
				Log.Warning( "onbdebug: local SteamId is not ready, cloud reset skipped" );
			Start( debug: true, pushCloud: false );
			Log.Info( "onbdebug: onboarding started" );
			return;
		}

		_debugActive = false;
		_active = false;
		_hintUntil = 0f;
		Revision++;
		DestroyHud();
		Log.Info( "onbdebug: onboarding stopped" );
	}

	private static void Start( bool debug, int startTask = 0, bool pushCloud = true )
	{
		_debugActive = debug;
		_active = true;
		_currentTask = Math.Clamp( startTask, 0, CompletedStep - 1 );
		_cloudProgressStep = _currentTask;
		_tuneshopOpenedForTask = false;
		ShowStepHint( _currentTask );
		EnsureHud();
		if ( pushCloud )
			PushCloudProgress();
		Revision++;
		CompleteAlreadySatisfiedCurrentTask();
	}

	private static void CompleteCurrentTask( int taskIndex, bool cloudProgressAlreadyPushed = false )
	{
		if ( !_active || _currentTask != taskIndex )
			return;

		_currentTask++;
		_cloudProgressStep = Math.Clamp( _currentTask, 0, CompletedStep );
		if ( _currentTask >= TaskTitles.Length )
		{
			_active = false;
			if ( !_debugActive )
			{
				Game.Cookies.Set( CompletedCookieKey, "1" );
				Sandbox.Services.Achievements.Unlock( "racer" );
			}

			ShowHint( "You're all set", new[]
			{
				"Onboarding complete.",
				"You know the basics now: build your car, prove it on the road, and take your first job.",
				"Here's $5,000 for your first real start. Welcome to the city."
			}, FinalHintDurationSeconds );
			if ( !cloudProgressAlreadyPushed )
				PushCloudProgress();
			Revision++;
			return;
		}

		ShowStepHint( _currentTask );
		if ( !cloudProgressAlreadyPushed )
			PushCloudProgress();
		Revision++;
		CompleteAlreadySatisfiedCurrentTask();
	}

	private static void CompleteAlreadySatisfiedCurrentTask()
	{
		if ( _active && _currentTask == 3 && IsLocalTaxiJobActive() )
			CompleteCurrentTask( 3 );
	}

	private static bool IsLocalTaxiJobActive()
	{
		var pd = FindLocalPlayerData();
		if ( pd is { IsValid: true } && pd.JobTitle == "Taxi Driver" )
			return true;

		var local = Connection.Local;
		if ( local is null )
			return false;

		foreach ( var scene in Sandbox.Scene.All.Where( x => x is { IsValid: true } ) )
		{
			foreach ( var car in scene.GetAllComponents<VeloxNeo.Driving.VeloxNeoCar>() )
			{
				if ( !car.IsValid() || !car.TaxiMode )
					continue;

				if ( car.Driver?.Network.Owner == local )
					return true;

				var root = car.GameObject.Root;
				var ownable = root?.Components.Get<Ownable>();
				if ( ownable?.Owner == local || root?.Network.Owner == local )
					return true;
			}
		}

		return false;
	}

	private static void ShowStepHint( int taskIndex )
	{
		ShowHint( HintTitles[taskIndex], HintMessages[taskIndex], HintDurationSeconds );
	}

	private static void ShowHint( string title, IReadOnlyList<string> lines, float durationSeconds )
	{
		_hintTitle = title;
		_hintLines = lines ?? Array.Empty<string>();
		_hintUntil = (float)Time.Now + durationSeconds;
	}

	private static string GetCurrentTargetTitle()
	{
		return _currentTask switch
		{
			0 => "LADA BUTTON",
			1 => "TUNING SHOP",
			2 => "DRAGSTRIP",
			4 => "FIRST FARE",
			_ => ""
		};
	}

	private static bool TryGetOnboardingTargetWorldPosition( Scene scene, Vector3 fromWorldPosition, out Vector3 worldPosition )
	{
		worldPosition = default;

		switch ( _currentTask )
		{
			case 0:
				var ladaBtn = scene.GetAllComponents<LadaSpawnerButton>().FirstOrDefault( x => x is { IsValid: true } );
				if ( !ladaBtn.IsValid() )
					return false;
				worldPosition = ladaBtn.WorldPosition;
				return true;

			case 1:
				var tuneVol = scene.GetAllComponents<TuneshopEnterVolume>()
					.Where( x => x.IsValid() )
					.OrderBy( x => (x.WorldPosition - fromWorldPosition).LengthSquared )
					.FirstOrDefault();
				if ( !tuneVol.IsValid() )
					return false;
				worldPosition = tuneVol.WorldPosition;
				return true;

			case 2:
				var dragIcon = GetDragstripMinimapIcon( scene );
				if ( !dragIcon.IsValid() )
					return false;
				worldPosition = dragIcon.GameObject.WorldPosition;
				return true;

			case 4:
				if ( !TaxiRidePoint.TryGetLocalTargetPoint( scene, out var taxiTarget ) )
					return false;
				var taxiMi = taxiTarget.Components.Get<MinimapIcon>();
				if ( !taxiMi.IsValid() )
					return false;
				worldPosition = taxiMi.GameObject.WorldPosition;
				return true;

			default:
				return false;
		}
	}

	private static MinimapIcon GetDragstripMinimapIcon( Scene scene )
	{
		var icons = scene.GetAllComponents<MinimapIcon>().Where( x => x is { IsValid: true } ).ToArray();
		return icons.FirstOrDefault( x => x.Components.Get<MinimapTimeTrialIcon>()?.TimeTrialId == DragData.DragId )
			?? icons.FirstOrDefault( x => IconPathContains( x, "drag" ) );
	}

	private static MinimapIcon GetNearestWrenchIconToTuneshop( Scene scene, MinimapIcon[] icons, Vector3 fromWorldPosition )
	{
		var tuneVol = scene.GetAllComponents<TuneshopEnterVolume>()
			.Where( x => x.IsValid() )
			.OrderBy( x => (x.WorldPosition - fromWorldPosition).LengthSquared )
			.FirstOrDefault();

		if ( tuneVol.IsValid() )
		{
			var near = icons
				.Where( x => IconPathContains( x, "wrench" ) )
				.OrderBy( x => (x.GameObject.WorldPosition - tuneVol.WorldPosition).LengthSquared )
				.FirstOrDefault();
			if ( near.IsValid() )
				return near;
		}

		return icons
			.Where( x => IconPathContains( x, "wrench" ) )
			.OrderBy( x => (x.GameObject.WorldPosition - fromWorldPosition).LengthSquared )
			.FirstOrDefault();
	}

	private static MinimapIcon GetCurrentTargetIcon( Scene scene, Vector3 fromWorldPosition )
	{
		var icons = scene.GetAllComponents<MinimapIcon>()
			.Where( x => x is { IsValid: true } )
			.ToArray();

		return _currentTask switch
		{
			0 => icons.FirstOrDefault( x => IconPathContains( x, "lada" ) ),
			1 => GetNearestWrenchIconToTuneshop( scene, icons, fromWorldPosition ),
			2 => GetDragstripMinimapIcon( scene ),
			4 => TaxiRidePoint.TryGetLocalTargetPoint( scene, out var taxiTarget ) ? taxiTarget.Components.Get<MinimapIcon>() : null,
			_ => null
		};
	}

	private static bool IconPathContains( MinimapIcon icon, string value )
	{
		return (icon.IconPath ?? "").Contains( value, StringComparison.OrdinalIgnoreCase );
	}

	private static void PushCloudProgress()
	{
		_pendingCloudStep = CloudProgressStep;
		if ( !_cloudPushRunning )
			_ = PushCloudProgressAsync();
	}

	private static async Task PushCloudProgressAsync()
	{
		_cloudPushRunning = true;
		try
		{
			while ( _pendingCloudStep.HasValue )
			{
				var step = _pendingCloudStep.Value;
				_pendingCloudStep = null;

				var steamId = FindLocalSteamId();
				if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
					break;

				await PlayerVehicleCloudSync.PushOnboardingStepAsync( steamId, step );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"OnboardingFlow: cloud progress push failed: {e.Message}" );
		}

		_cloudPushRunning = false;
		if ( _pendingCloudStep.HasValue )
			_ = PushCloudProgressAsync();
	}

	private static void EnsureHud()
	{
		if ( _hud.IsValid() )
			return;

		var screenPanel = Sandbox.Scene.All
			.Where( scene => scene is { IsValid: true } )
			.SelectMany( scene => scene.GetAllComponents<ScreenPanel>() )
			.FirstOrDefault( panel => panel is { IsValid: true } );

		GameObject parent;
		if ( screenPanel.IsValid() )
		{
			parent = screenPanel.GameObject;
		}
		else
		{
			parent = new GameObject( true, "Onboarding ScreenPanel Runtime" );
			parent.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			parent.AddComponent<ScreenPanel>();
		}

		_hudObject = new GameObject( true, "Onboarding HUD Runtime" );
		_hudObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_hudObject.Parent = parent;
		_hud = _hudObject.AddComponent<OnboardingHud>();
	}

	private static PlayerData FindLocalPlayerData()
	{
		var fromPlayer = Player.FindLocalPlayer()?.PlayerData;
		if ( fromPlayer is { IsValid: true } )
			return fromPlayer;

		return PlayerData.All.FirstOrDefault( pd => pd is { IsValid: true } && pd.IsMe );
	}

	private static long FindLocalSteamId()
	{
		var pd = FindLocalPlayerData();
		if ( pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return pd.SteamId;

		return Connection.Local?.SteamId.Value ?? 0L;
	}
}
