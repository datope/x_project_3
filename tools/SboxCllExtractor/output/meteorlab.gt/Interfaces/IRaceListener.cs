

using Sandbox.Driving;

namespace Sandbox;

public interface IRaceListener : ISceneEvent<IRaceListener>
{
	void OnStartRace( RaceTrack track ) { }
	void OnFinishRace( RaceTrack track ) { }
	void OnFailRace() { }
	bool CanRace( RaceTrack track, ref string reason ) { return true; }
}
