using Sandbox.Driving;

namespace Sandbox.Work.Taxi;

public sealed class TaxiTrigger : BaseGameTrigger
{
	private bool IsWorking = false;
	protected override void OnVehicleEnter( Car veh )
	{
		//if ( !Game.IsEditor && !NetworkManager.IsDedicated )
		//{
		//	Notification.Sound( "Ooops...", "It only works on the official server", NotificationType.Error );
		//	return;
		//}
		if ( IsWorking )
		{
			ModalRequest.Create( "Taxi Service", "Would you like to end your taxi shift and collect your earnings?", Request );
		}
		else if ( !Player.IsWorking )
		{
			ModalRequest.Create( "Taxi Service", "Would you like to start working as a taxi driver?\n\nYou'll need pick up passengers and earn money.", Request );
		}
	}
	protected override void OnVehicleExit( Car veh )
	{
		ModalRequest.Close();
	}

	private void Request( bool yes )
	{
		if ( yes )
		{
			if ( IsWorking )
			{
				TaxiManager.FinishWork();
				IsWorking = false;
			}
			else
			{
				TaxiManager.StartWork();
				IsWorking = true;
			}
		}
	}
}
