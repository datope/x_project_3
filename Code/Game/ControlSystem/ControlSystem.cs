public class ControlSystem : GameObjectSystem<ControlSystem>
{
	public ControlSystem( Scene scene ) : base( scene )
	{
		// Run before component OnFixedUpdate for controllables that apply forces in FixedUpdate.
		Listen( Stage.StartFixedUpdate, -100, OnTick, "ControlSystem" );
	}

	void OnTick()
	{
		// Physics (WheelJoint motors, etc.) simulates on the host. Clients writing joints is ignored / overwritten,
		// so wheels look dead on the ground while "working" only from local glitches or air behavior.
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		// TODO this should be more generic, some kind of interface?
		foreach ( var chair in Scene.GetAll<BaseChair>() )
		{
			if ( !chair.IsValid() ) continue;
			RunControl( chair );
		}
	}

	void RunControl( BaseChair chair )
	{
		if ( !chair.IsOccupied ) return;

		var player = chair.GetOccupant();
		if ( !player.IsValid() ) return;

		using var scope = ClientInput.PushScope( player );

		// LinkedGameObjectBuilder only follows Joint links from Rigidbody/Collider; WheelJoint on a child
		// (e.g. wheel axis) often never appears in that graph, so WheelEntity.OnControl never ran.
		var root = chair.GameObject.Root;
		foreach ( var controllable in root.GetComponentsInChildren<IPlayerControllable>( true ) )
		{
			if ( controllable is null ) continue;
			controllable.OnControl();
		}
	}
}
