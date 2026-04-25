using System.Linq;
using Sandbox;
using Sandbox.UI;
using VeloxNeo.Driving;

/// <summary> Таймтриал 3: старт в зоне, тик и отмена. </summary>
[Title( "Time trial 3 runner" )]
[Category( "Map" )]
[Icon( "more_time" )]
public sealed class TimeTrial3Runner : Component
{
	protected override void OnUpdate()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return;

		var sc = GameObject?.Scene;
		if ( sc is null || !sc.IsValid() )
			return;

		RaceStartCountdown.Tick();

		if ( TimeTrial3Session.IsActive )
		{
			if ( TryCancelTimeTrialInput() )
			{
				TimeTrial3Session.Cancel( sc );
				return;
			}

			TimeTrial3Session.Tick( sc );
			return;
		}

		if ( !TimeTrial3Session.IsLocalPlayerInAnyStartZone( sc ) )
			return;

		if ( TuneshopTuneSession.IsActive )
			return;

		if ( VeloxNeoDriveTuneHud.TuneHud != 0 )
			return;

		if ( OtherUiBlocks() )
			return;

		if ( !Input.Pressed( "TuneshopTune" ) )
			return;

		TimeTrial3Session.TryStart( sc );
	}

	protected override void OnFixedUpdate()
	{
		if ( Scene.IsEditor || !Game.IsPlaying || !RaceStartCountdown.IsActive )
			return;

		RaceStartCountdown.ApplyVehicleLock();
	}

	private static bool TryCancelTimeTrialInput()
	{
		if ( TuneshopTuneSession.IsActive )
			return false;

		if ( VeloxNeoDriveTuneHud.TuneHud != 0 )
			return false;

		if ( OtherUiBlocks() )
			return false;

		return Input.Pressed( "TuneshopTune" );
	}

	private static bool OtherUiBlocks()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return true;

		if ( scene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;

		if ( scene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;

		return false;
	}
}
