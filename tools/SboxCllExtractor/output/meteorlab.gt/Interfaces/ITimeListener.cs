

namespace Sandbox;

public interface ITimeListener : ISceneEvent<ITimeListener>
{
	void PostSunAltitude( ref float altitude ) { }
}
