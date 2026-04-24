using Sandbox;

public sealed partial class Player
{
	void IPlayerEvent.OnDied( IPlayerEvent.DiedParams args )
	{
		if ( !IsLocalPlayer || !Game.IsPlaying || !TimeTrials.IsAnyActive )
			return;
		CancelTimeTrialInScene();
	}

	private void CancelTimeTrialInScene()
	{
		if ( !TimeTrials.IsAnyActive )
			return;
		var s = Scene;
		if ( s is { IsValid: true } )
			TimeTrials.CancelAllIn( s );
		else
		{
			s = Game.ActiveScene;
			if ( s is { IsValid: true } )
				TimeTrials.CancelAllIn( s );
		}
	}
}
