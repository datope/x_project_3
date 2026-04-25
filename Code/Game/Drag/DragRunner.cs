using System.Linq;
using Sandbox;
using Sandbox.UI;
using VeloxNeo.Driving;

/// <summary> Local drag interaction: T in start zone opens distance selection; T during a run cancels it. </summary>
[Title( "Drag runner" )]
[Category( "Map" )]
[Icon( "sports_motorsports" )]
public sealed class DragRunner : Component
{
	protected override void OnUpdate()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return;

		var scene = GameObject?.Scene;
		if ( scene is null || !scene.IsValid() )
			return;

		RaceStartCountdown.Tick();

		if ( DragSession.IsActive )
		{
			if ( TryCancelDragInput() )
			{
				DragSession.Cancel( scene );
				return;
			}

			return;
		}

		if ( !DragSession.IsLocalPlayerInAnyStartZone( scene ) )
			return;

		if ( TuneshopTuneSession.IsActive || VeloxNeoDriveTuneHud.TuneHud != 0 || OtherUiBlocks() )
			return;

		if ( !Input.Pressed( "TuneshopTune" ) )
			return;

		DragStartSelectHud.Open();
	}

	protected override void OnFixedUpdate()
	{
		if ( Scene.IsEditor || !Game.IsPlaying || !RaceStartCountdown.IsActive )
			return;

		RaceStartCountdown.ApplyVehicleLock();
	}

	private static bool TryCancelDragInput()
	{
		if ( TuneshopTuneSession.IsActive || VeloxNeoDriveTuneHud.TuneHud != 0 || OtherUiBlocks() )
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

		return DragStartSelectHud.IsOpen;
	}
}
