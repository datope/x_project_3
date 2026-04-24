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
			.FirstOrDefault( m => m is { IsValid: true } && m.TimeTrialId == TimeTrial1Data.TrialId );

		if ( start is not { IsValid: true } )
		{
			icon.Enabled = false;
			return;
		}

		icon.Enabled = true;

		if ( TimeTrial1Session.IsActive
		     && TimeTrial1Session.ProgressCompleted < TimeTrial1Data.CheckpointWorldPositions.Count )
		{
			GameObject.WorldPosition = TimeTrial1Data.CheckpointWorldPositions[TimeTrial1Session.ProgressCompleted];
		}
		else
		{
			GameObject.WorldPosition = start.GameObject.WorldPosition;
		}
	}
}
