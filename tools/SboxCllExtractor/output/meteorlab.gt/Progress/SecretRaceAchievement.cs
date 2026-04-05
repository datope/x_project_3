using Sandbox.Driving;

namespace Sandbox.Progress;

public sealed class SecretRaceAchievement : Component, IRaceListener
{
	void IRaceListener.OnFinishRace( RaceTrack track )
	{
		if ( track.TrackName != "Miami Secret Race" )
			return;

		Services.Achievements.Unlock( "mia_secret_race" );

	}
}
