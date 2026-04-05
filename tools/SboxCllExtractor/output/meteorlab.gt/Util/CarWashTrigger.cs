using Sandbox.Driving;

namespace Sandbox;

/// <summary>
/// Place in the scene with a trigger collider.
/// When a car drives in, a ModalRequest asks the driver to wash the car.
/// </summary>
public sealed class CarWashTrigger : BaseGameTrigger
{
	[Property] public ulong WashPrice { get; set; } = 500;

	protected override void OnVehicleEnter( Car veh )
	{
		if ( veh.DirtAmount <= 0f )
		{
			Notification.Push( "Car Wash", "Your car is already clean!", NotificationType.Info, 3 );
			return;
		}

		ModalRequest.Create(
			"Car Wash",
			$"Wash your car for ${WashPrice}?",
			yes => OnWashAnswer( yes, veh )
		);
	}

	protected override void OnVehicleExit( Car veh )
	{
		ModalRequest.Close();
	}

	private void OnWashAnswer( bool yes, Car veh )
	{
		if ( !yes || !veh.IsValid() )
			return;

		var pData = PlayerData.Local;
		if ( !pData.IsValid() )
			return;

		if ( pData.WalletBalance < WashPrice )
		{
			Notification.Push( "Car Wash", "Not enough money!", NotificationType.Error, 3 );
			return;
		}

		pData.WalletBalance -= WashPrice;
		veh.StartWashing();

		Notification.Push( "Car Wash", "Washing in progress…", NotificationType.Info, 3 );
	}
}
