using Sandbox.Database.Dto;
using Sandbox.Driving;

namespace Sandbox;

public sealed class CarSellTrigger : BaseGameTrigger
{
	protected override void OnVehicleEnter( Car car )
	{
		if ( !car.IsOwnedVehicle )
		{
			Notification.Push( "This car is not yours", "", NotificationType.Error, 3 );
			return;
		}

		var pData = PlayerData.Local;
		if ( !pData.IsValid() ) return;

		var dto = pData.FindVehicle( car.InventoryId );
		if ( dto is null ) return;

		var res = VehicleManager.FindResource( car.PrefabPath );
		if ( res is null ) return;

		var sellPrice = VehicleManager.GetSellPrice( dto );
		var name = dto.CustomName ?? res.Name;

		ModalRequest.Create( "Sell Car",
			$"Sell {name} for ${sellPrice:N0}? (70% of ${res.Price:N0})",
			yes => OnSellAnswer( yes, dto ) );
	}

	protected override void OnVehicleExit( Car car )
	{
		ModalRequest.Close();
	}

	private static void OnSellAnswer( bool yes, VehicleDto dto )
	{
		if ( !yes )
			return;

		VehicleManager.SellCar( dto );
	}
}
