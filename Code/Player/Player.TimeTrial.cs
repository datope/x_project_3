using Sandbox;

public sealed partial class Player
{
	void IPlayerEvent.OnDied( IPlayerEvent.DiedParams args )
	{
		if ( !IsLocalPlayer || !Game.IsPlaying || !TimeTrial1Session.IsActive )
			return;
		CancelTimeTrialInScene();
	}

	private void CancelTimeTrialInScene()
	{
		if ( !TimeTrial1Session.IsActive )
			return;
		var s = Scene;
		if ( s is { IsValid: true } )
			TimeTrial1Session.Cancel( s );
		else
		{
			s = Game.ActiveScene;
			if ( s is { IsValid: true } )
				TimeTrial1Session.Cancel( s );
		}
	}
}
