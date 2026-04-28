using Sandbox;

/// <summary> Общие флаги и отмена для нескольких таймтриалов. </summary>
public static class TimeTrials
{
	public static bool IsAnyActive =>
		TimeTrial1Session.IsActive
		|| TimeTrial2Session.IsActive
		|| TimeTrial3Session.IsActive
		|| DragSession.IsActive
		|| RaceUiMirror.IsMirroring;

	public static void CancelAllIn( Scene scene )
	{
		if ( scene is not { IsValid: true } )
			return;
		RaceStartCountdown.Cancel();
		if ( TimeTrial1Session.IsActive )
			TimeTrial1Session.Cancel( scene );
		if ( TimeTrial2Session.IsActive )
			TimeTrial2Session.Cancel( scene );
		if ( TimeTrial3Session.IsActive )
			TimeTrial3Session.Cancel( scene );
		if ( DragSession.IsActive )
			DragSession.Cancel( scene );
		RaceUiMirror.Clear();
		Sandbox.UI.TimeTrialHud.NotifyMirroredRaceCancelled();
		Sandbox.UI.DragHud.NotifyMirroredRaceCancelled();
	}
}
