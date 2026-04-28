using System.Linq;
using Sandbox;
using VeloxNeo.Driving;

/// <summary> Кто в VeloxNeo за рулём / пассажир, SteamId водителя — для рекордов и зеркала UI. </summary>
public static class VeloxNeoRaceRecords
{
	public static bool TryGetLocalOccupiedVeloxVehicle( out VeloxNeoVehicle vehicle )
	{
		vehicle = null;
		var player = Player.FindLocalPlayer();
		if ( !player.IsValid() )
			return false;
		var pc = player.Controller;
		if ( !pc.IsValid() )
			return false;
		var chair = player.Scene.GetAll<BaseChair>()
			.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		if ( chair is null || !chair.IsValid() )
			return false;
		var root = chair.GameObject.Root;
		if ( !root.Components.TryGet<VeloxNeoVehicle>( out var v ) || !v.IsValid() )
			return false;
		vehicle = v;
		return true;
	}

	public static bool TryGetLocalDrivenVeloxVehicle( out VeloxNeoVehicle vehicle )
	{
		vehicle = null;
		if ( !TryGetLocalOccupiedVeloxVehicle( out var v ) || !v.IsValid() )
			return false;
		var player = Player.FindLocalPlayer();
		if ( !player.IsValid() || player.Controller is not { IsValid: true } pc )
			return false;
		var chair = player.Scene.GetAll<BaseChair>()
			.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		if ( chair is not VeloxNeoVehicle.Seat seat || !seat.IsDriver )
			return false;
		vehicle = v;
		return true;
	}

	public static bool IsLocalPlayerDriverOf( VeloxNeoVehicle vehicle )
	{
		if ( vehicle is not { IsValid: true } )
			return false;
		if ( !TryGetLocalOccupiedVeloxVehicle( out var occ ) || occ != vehicle )
			return false;
		var player = Player.FindLocalPlayer();
		if ( !player.IsValid() || player.Controller is not { IsValid: true } pc )
			return false;
		var chair = player.Scene.GetAll<BaseChair>()
			.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		return chair is VeloxNeoVehicle.Seat seat && seat.IsDriver;
	}

	public static bool TryGetDriverSteamId( VeloxNeoVehicle vehicle, out long steamId )
	{
		steamId = 0L;
		if ( vehicle is not { IsValid: true } )
			return false;
		var driver = vehicle.Driver;
		if ( !driver.IsValid() )
			return false;
		var scene = vehicle.Scene;
		if ( scene is not { IsValid: true } )
			return false;
		var pl = scene.GetAllComponents<Player>().FirstOrDefault( p => p.Controller == driver );
		var pd = pl?.PlayerData;
		if ( pd is not { IsValid: true } || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return false;
		steamId = pd.SteamId;
		return true;
	}
}
