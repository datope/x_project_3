using System;
using Sandbox;

namespace SimDrive;

/// <summary> Sets <see cref="DriveChassisBase.DriverId"/> from a <see cref="BaseChair"/> occupant so chassis input matches the seated player. </summary>
[Group( "VehicleSim" )]
public sealed class DriveSeatDriverBinding : Component
{
	[Property] public DriveCarController Chassis { get; set; }
	[Property] public BaseChair Chair { get; set; }

	protected override void OnFixedUpdate()
	{
		if ( !Chassis.IsValid() )
			return;

		var chair = Chair.IsValid() ? Chair : Components.Get<BaseChair>();
		if ( !chair.IsValid() || !chair.IsOccupied )
		{
			Chassis.DriverId = Guid.Empty;
			// Keep engine available for Network.Owner (dev-spawned vehicle / driving without entering seat); input falls back to Owner in DriveChassisBase.Driver.
			Chassis.EngineIgnition = Chassis.GameObject.Network.Owner is not null;
			return;
		}

		var player = chair.GetOccupant();
		if ( !player.IsValid() || player.Network?.Owner is null )
		{
			Chassis.DriverId = Guid.Empty;
			Chassis.EngineIgnition = Chassis.GameObject.Network.Owner is not null;
			return;
		}

		Chassis.DriverId = player.Network.Owner.Id;
		Chassis.EngineIgnition = true;
	}
}
