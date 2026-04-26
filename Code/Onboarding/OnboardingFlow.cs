using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;

public enum OnboardingTaskState
{
	Inactive,
	Active,
	Completed
}

public readonly record struct OnboardingTaskView( string Title, OnboardingTaskState State );

public static class OnboardingFlow
{
	private const string CompletedCookieKey = "xproj_onboarding_v1_completed";
	private const float HintDurationSeconds = 8f;
	private const float FinalHintDurationSeconds = 6f;

	private static readonly string[] TaskTitles =
	{
		"Spawn your first LADA",
		"Tune your LADA",
		"Test your LADA speed"
	};

	private static readonly string[] HintTitles =
	{
		"Welcome, rookie",
		"Make it yours",
		"Time to send it"
	};

	private static readonly string[] HintMessages =
	{
		"Welcome to our LADA racing game. To race in a LADA, you need one. Find the big button and press it to spawn your VEЯY OWN LADA.",
		"Nice, you got wheels. Roll into the tuning shop, open the tune menu, then close it when your LADA feels personal.",
		"Build is ready. Hit the dragstrip and post any clean time to prove your LADA is alive."
	};

	private static GameObject _hudObject;
	private static OnboardingHud _hud;
	private static bool _active;
	private static bool _debugActive;
	private static int _currentTask;
	private static string _hintTitle = "";
	private static string _hintMessage = "";
	private static float _hintUntil;
	private static bool _tuneshopOpenedForTask;

	public static int Revision { get; private set; }
	public static bool IsActive => _active;
	public static bool IsHintVisible => (float)Time.Now < _hintUntil;
	public static bool IsFinishedWaitingForHint => !_active && IsHintVisible;
	public static string HintTitle => _hintTitle;
	public static string HintMessage => _hintMessage;
	public static bool ShouldDestroyHud => !_active && !IsHintVisible && _hudObject.IsValid();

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

	public static void TryStartForCloudRowState( bool hasPlayerStatsRow )
	{
		if ( hasPlayerStatsRow )
			return;

		if ( Game.Cookies.Get( CompletedCookieKey, "0" ) == "1" )
			return;

		Start( debug: false );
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

	public static void NotifyDragstripFinished()
	{
		CompleteCurrentTask( 2 );
	}

	public static void DestroyHud()
	{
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
			Start( debug: true );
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

	private static void Start( bool debug )
	{
		_debugActive = debug;
		_active = true;
		_currentTask = 0;
		_tuneshopOpenedForTask = false;
		ShowStepHint( 0 );
		EnsureHud();
		Revision++;
	}

	private static void CompleteCurrentTask( int taskIndex )
	{
		if ( !_active || _currentTask != taskIndex )
			return;

		_currentTask++;
		if ( _currentTask >= TaskTitles.Length )
		{
			_active = false;
			if ( !_debugActive )
				Game.Cookies.Set( CompletedCookieKey, "1" );

			ShowHint( "You are ready", "Onboarding complete. Your LADA has spawned, been tuned, and survived the dragstrip. Welcome to the grid.", FinalHintDurationSeconds );
			Revision++;
			return;
		}

		ShowStepHint( _currentTask );
		Revision++;
	}

	private static void ShowStepHint( int taskIndex )
	{
		ShowHint( HintTitles[taskIndex], HintMessages[taskIndex], HintDurationSeconds );
	}

	private static void ShowHint( string title, string message, float durationSeconds )
	{
		_hintTitle = title;
		_hintMessage = message;
		_hintUntil = (float)Time.Now + durationSeconds;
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
}
