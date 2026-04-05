
using Sandbox.Driving;

namespace Sandbox;

public interface IVehicleListener : ISceneEvent<IVehicleListener>
{
	void OnVehicleSpawn( Car veh ) { }
	void OnVehicleDestroy( Car veh ) { }
}
