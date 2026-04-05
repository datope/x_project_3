using Sandbox.Driving;

namespace Sandbox.Garage;

public sealed class GarageTrigger : BaseGameTrigger
{
	[Property] GameObject GaragePrefab { get; set; }
	private static GameObject GarageObject;
	private static Car Vehicle;
	private static Transform EnterTransform;

	private static bool InGarage;
	protected override void OnVehicleEnter( Car veh )
	{
		if ( InGarage )
		{
			InGarage = false;
			return;
		}
		ModalRequest.Create( "Garage", "Would you like to enter the Garage?", yes => Request( yes, veh ) );
	}
	protected override void OnVehicleExit( Car veh )
	{
		ModalRequest.Close();
	}

	private void Request( bool yes, Car veh )
	{
		if ( !yes )
			return;

		if ( !veh.IsValid() )
			return;

		if ( !Player.Local.IsValid() || Player.Local.IsDriver )
			return;

		GarageObject?.Destroy();
		GarageObject = GaragePrefab.Clone();
		GarageObject.WorldTransform = WorldTransform.WithScale( 1 ).Add( Vector3.Down * 10000, true );
		EnterTransform = veh.WorldTransform;
		EnterGarage( veh );
	}

	public static void EnterGarage( Car veh )
	{
		if ( !GarageObject.IsValid() )
			return;
		UI.Hud.Singleton.GameObject.Enabled = false;
		UI.Hud.Visible = false;
		Player.Local.GameObject.Enabled = false;
		Player.Local.CurrentVehicle.Controller.EngineIgnition = false;

		Vehicle = veh;
		veh.Controller.Body.Locking = new()
		{
			X = true,
			Y = true,
			Roll = true,
		};
		veh.Transform.ClearInterpolation();
		veh.GameObject.SetParent( GarageObject );
		veh.Transform.ClearInterpolation();
		Log.Info( "awd" );

		InGarage = true;
	}

	public static void LeaveGarage()
	{
		if ( !Vehicle.IsValid() )
			return;

		UI.Hud.Singleton.GameObject.Enabled = true;
		UI.Hud.Visible = true;
		Player.Local.GameObject.Enabled = true;
		Player.Local.CurrentVehicle.Controller.EngineIgnition = true;

		Vehicle.Controller.Body.Locking = new();
		Vehicle.Transform.ClearInterpolation();
		Vehicle.GameObject.SetParent( null );
		Vehicle.WorldTransform = EnterTransform;
		Vehicle.Transform.ClearInterpolation();
		Vehicle = null;
		GarageObject?.Destroy();
	}
}
