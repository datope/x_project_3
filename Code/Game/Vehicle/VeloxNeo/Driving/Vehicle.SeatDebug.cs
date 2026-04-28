using System.Linq;
using Sandbox;

namespace VeloxNeo.Driving;

public partial class VeloxNeoVehicle
{
	[ConCmd( "seatdebug", ConVarFlags.Server | ConVarFlags.Cheat, Help = "Look at a vehicle, then seatdebug 1-4 to sit in that seat (1 = first seat, usually driver)." )]
	private static void SeatDebugCmd( Connection source, int seatIndex )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			Log.Warning( "seatdebug: developer access required" );
			return;
		}

		if ( !Application.CheatsEnabled )
		{
			Log.Warning( "seatdebug: cheats not enabled" );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() || player.Controller is not { } pc || !pc.IsValid() )
		{
			Log.Warning( "seatdebug: no player for connection" );
			return;
		}

		var scene = player.Scene;
		if ( scene is null || !scene.IsValid )
			return;

		if ( !TryGetVehicleFromPlayerLook( player, out var vehicle ) || !vehicle.IsValid() )
		{
			Log.Warning( "seatdebug: look at a vehicle (trace missed)" );
			return;
		}

		EnsureSeatsList( vehicle );

		if ( seatIndex < 1 || seatIndex > vehicle.Seats.Count )
		{
			Log.Warning( $"seatdebug: use 1–{vehicle.Seats.Count}" );
			return;
		}

		var target = vehicle.Seats[seatIndex - 1];
		if ( !target.IsValid() )
		{
			Log.Warning( "seatdebug: seat invalid" );
			return;
		}

		if ( target.IsOccupied && target.GetOccupant() != pc )
		{
			Log.Warning( "seatdebug: seat occupied" );
			return;
		}

		if ( target.GetOccupant() == pc )
		{
			Log.Info( $"seatdebug: already in seat {seatIndex}" );
			return;
		}

		var current = scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == pc );
		if ( current.IsValid() && current != target )
			current.Eject( pc );

		if ( !target.CanEnter( pc ) )
		{
			Log.Warning( "seatdebug: CanEnter false (doors locked?)" );
			return;
		}

		target.Sit( pc );
		Log.Info( $"seatdebug: seat {seatIndex}/{vehicle.Seats.Count} ({vehicle.GameObject.Name})" );
	}

	private static void EnsureSeatsList( VeloxNeoVehicle vehicle )
	{
		if ( vehicle.Seats is null )
			vehicle.Seats = [];

		if ( vehicle.Seats.Count > 0 )
			return;

		foreach ( var seat in vehicle.Components.GetAll<Seat>( FindMode.EverythingInSelfAndDescendants ) )
			vehicle.Seats.Add( seat );

		vehicle.SortSeatsForEntryOrder();
	}

	private static bool TryGetVehicleFromPlayerLook( Player player, out VeloxNeoVehicle vehicle )
	{
		vehicle = null;

		var eyes = player.EyeTransform;
		var tr = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * 1400f )
			.IgnoreGameObject( player.GameObject )
			.WithoutTags( "player" )
			.Run();

		var go = tr.GameObject;
		while ( go.IsValid() )
		{
			if ( go.Components.TryGet<VeloxNeoVehicle>( out var v ) )
			{
				vehicle = v;
				return true;
			}

			go = go.Parent;
		}

		return false;
	}
}
