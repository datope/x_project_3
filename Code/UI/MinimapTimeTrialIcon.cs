using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Sandbox.UI;

/// <summary>
/// Двигает <see cref="MinimapIcon"/> таймтриала: старт → текущий чекпоинт во время заезда → снова старт после окончания.
/// </summary>
[Title( "Minimap time trial icon" )]
[Category( "UI" )]
[Icon( "timer" )]
public sealed class MinimapTimeTrialIcon : Component
{
	[Property] public string TimeTrialId { get; set; } = "tt_1";

	protected override void OnUpdate()
	{
		if ( !Game.IsPlaying || Scene.IsEditor )
			return;

		if ( !Components.TryGet<MinimapIcon>( out var icon, FindMode.EverythingInSelf ) || !icon.IsValid() )
			return;

		var pl = Player.FindLocalPlayer();
		if ( !pl.IsValid() || pl.GameObject is not { IsValid: true, Scene: { IsValid: true } } go )
		{
			icon.Enabled = false;
			return;
		}

		var scene = go.Scene;
		var start = scene.GetAllComponents<TimeTrialStartMarker>()
			.FirstOrDefault( m => m is { IsValid: true } && m.TimeTrialId == TimeTrialId );

		if ( start is not { IsValid: true } )
		{
			icon.Enabled = false;
			return;
		}

		icon.Enabled = true;

		if ( TimeTrialId == DragData.DragId )
		{
			var gates = DragData.GetGatePositions( DragSession.ActiveDistance );
			if ( DragSession.IsActive && DragSession.ProgressCompleted < gates.Count )
				GameObject.WorldPosition = gates[DragSession.ProgressCompleted];
			else
				GameObject.WorldPosition = start.GameObject.WorldPosition;
		}
		else if ( TimeTrialId == TimeTrial3Data.TrialId )
		{
			if ( TimeTrial3Session.IsActive
			     && TimeTrial3Session.ProgressCompleted < TimeTrial3Data.CheckpointWorldPositions.Count )
			{
				GameObject.WorldPosition = TimeTrial3Data.CheckpointWorldPositions[TimeTrial3Session.ProgressCompleted];
			}
			else
				GameObject.WorldPosition = start.GameObject.WorldPosition;
		}
		else if ( TimeTrialId == TimeTrial2Data.TrialId )
		{
			if ( TimeTrial2Session.IsActive
			     && TimeTrial2Session.ProgressCompleted < TimeTrial2Data.CheckpointWorldPositions.Count )
			{
				GameObject.WorldPosition = TimeTrial2Data.CheckpointWorldPositions[TimeTrial2Session.ProgressCompleted];
			}
			else
				GameObject.WorldPosition = start.GameObject.WorldPosition;
		}
		else
		{
			if ( TimeTrial1Session.IsActive
			     && TimeTrial1Session.ProgressCompleted < TimeTrial1Data.CheckpointWorldPositions.Count )
			{
				GameObject.WorldPosition = TimeTrial1Data.CheckpointWorldPositions[TimeTrial1Session.ProgressCompleted];
			}
			else
				GameObject.WorldPosition = start.GameObject.WorldPosition;
		}
	}
}
