
namespace Sandbox.Work.Bus;

public sealed class BusTrigger : BaseGameTrigger
{
	private bool IsWorking => BusManager.IsWorking;

	protected override void OnPlayerEnter( Player veh )
	{
		//if ( !Game.IsEditor && !NetworkManager.IsDedicated )
		//{
		//	Notification.Sound( "Ooops...", "It only works on the official server", NotificationType.Error );
		//	return;
		//}

		if ( IsWorking )
		{
			ModalRequest.Create( "Bus Service",
				"Would you like to end your bus route and collect your earnings?\n\n" +
				"Note: Completing a route early will forfeit completion bonuses.",
				Request );
		}
		else if( !Player.IsWorking )
		{
			ModalRequest.Create( "Bus Service",
				"Would you like to start working as a bus driver?\n\n" +
				"• Follow marked routes with scheduled stops\n" +
				"• Complete routes for completion bonuses",
				Request );
		}
	}

	protected override void OnPlayerExit( Player veh )
	{
		ModalRequest.Close();
	}

	private void Request( bool yes )
	{
		if ( yes )
		{
			if ( IsWorking )
			{
				BusManager.FinishWork();
			}
			else
			{
				Player.Local.CurrentVehicle?.DestroyGameObject();
				BusManager.StartWork();
			}
		}
	}
}
