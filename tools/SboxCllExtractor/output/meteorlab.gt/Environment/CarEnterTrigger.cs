using Sandbox.Driving;

namespace Sandbox;

public sealed class CarEnterTrigger : BaseGameTrigger
{
	[Property] private string RequestName { get; set; } = "Enter the shop?";
	[Property] private string RequestDescription { get; set; } = "Would you like to enter the Garage?";
	[Property] private GameObject EnterPrefab { get; set; }

	protected override void OnVehicleEnter( Car veh )
	{
		ModalRequest.Create( RequestName, RequestDescription, yes => Request( yes, veh ) );
	}
	protected override void OnVehicleExit( Car veh )
	{
		ModalRequest.Close();
	}

	protected override void OnPlayerEnter( Player veh )
	{
		Notification.Push( "Need Car!", null, NotificationType.Error );
	}

	private void Request( bool yes, Car veh )
	{
		if ( !yes )
			return;

		if ( !veh.IsValid() )
			return;

		if ( !Player.Local.IsValid() || !Player.Local.IsDriver )
			return;


		EnterPrefab.Clone( new CloneConfig()
		{
			Transform = WorldTransform.Add( Vector3.Down * 50000, true ),
			StartEnabled = true
		} );
	}
}
