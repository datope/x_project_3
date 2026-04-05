using Sandbox.Driving;

namespace Sandbox;

public abstract class BaseGameTrigger : Component, Component.ITriggerListener
{

	protected virtual void OnVehicleEnter( Car veh ) { }
	protected virtual void OnVehicleExit( Car veh ) { }
	protected virtual void OnPlayerEnter( Player veh ) { }
	protected virtual void OnPlayerExit( Player veh ) { }


	private bool SolveCarEnter( GameObject other )
	{
		if ( !other.Components.TryGet<Car>( out var veh ) )
			return false;

		if ( other.Tags.Has( "in_race" ) )
			return false;

		if ( other.Tags.Has( "no_triggers" ) )
			return false;

		if ( !other.Components.TryGet<Rigidbody>( out var body ) )
			return false;

		if ( veh.Driver is null )
			return false;

		if ( !veh.IsOwner )
			return false;


		if ( veh.HasPassengers )
		{
			Notification.Push( "Eject passangers", "", NotificationType.Error, 3 );
			return false;
		}


		OnVehicleEnter( veh );
		return true;
	}

	private void SolvePlayerEnter( GameObject other )
	{
		if ( !other.Components.TryGet<Player>( out var player ) )
			return;

		OnPlayerEnter( player );
	}
	private bool SolveCarExit( GameObject other )
	{
		if ( other.IsProxy )
			return false;

		if ( !other.Components.TryGet<Car>( out var veh ) )
			return false;

		if ( other.Tags.Has( "in_race" ) )
			return false;

		if ( !other.Components.TryGet<Rigidbody>( out var body ) )
			return false;

		OnVehicleExit( veh );
		return true;
	}

	private void SolvePlayerExit( GameObject other )
	{
		if ( !other.Components.TryGet<Player>( out var player ) )
			return;

		OnPlayerExit( player );
	}

	void ITriggerListener.OnTriggerEnter( GameObject other )
	{
		if ( other.IsProxy )
			return;

		if ( !SolveCarEnter( other ) )
			SolvePlayerEnter( other );
	}


	void ITriggerListener.OnTriggerExit( GameObject other )
	{


		if ( !SolveCarExit( other ) )
			SolvePlayerExit( other );

	}


}
