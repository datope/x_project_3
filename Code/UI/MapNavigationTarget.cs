using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo;
using VeloxNeo.Driving;

namespace Sandbox.UI;

public readonly record struct MapNavigationDestination( string Id, string Title, string IconPath, Vector3 WorldPosition );

public static class MapNavigationTarget
{
	private const float ArrivalDistance = 950f;
	private static readonly Vector3 LadaButtonTeleportPosition = new( -18999.9355f, 95856.625f, 175.087479f );
	private static readonly Vector3 LadaDriverOwnerTeleportPosition = new( -19579.418f, 95859.6797f, 351.18811f );

	private static string _targetId = "";
	private static string _title = "";
	private static string _iconPath = "";
	private static Vector3 _position;

	public static bool HasTarget => !string.IsNullOrEmpty( _targetId );
	public static string TargetId => _targetId;
	public static string Title => _title;
	public static string IconPath => string.IsNullOrWhiteSpace( _iconPath ) ? "/ui/minimap/navigation.png" : _iconPath;
	public static Vector3 Position => _position;
	public static int Revision { get; private set; }

	public static IReadOnlyList<MapNavigationDestination> GetDestinations( Scene scene, Vector3 fromWorldPosition )
	{
		var destinations = new List<MapNavigationDestination>();
		if ( scene is null || !scene.IsValid() )
			return destinations;

		AddNearestTuneshop( scene, fromWorldPosition, destinations );
		AddTimeTrialStart( scene, DragData.DragId, "Dragstrip", "/ui/minimap/drag.png", destinations );
		AddNearestSpeedTrap( scene, fromWorldPosition, destinations );
		AddTimeTrialStart( scene, TimeTrial1Data.TrialId, "Time Trial 1", "/ui/minimap/time_trial.png", destinations );
		AddTimeTrialStart( scene, TimeTrial2Data.TrialId, "Time Trial 2", "/ui/minimap/time_trial.png", destinations );
		AddTimeTrialStart( scene, TimeTrial3Data.TrialId, "Time Trial 3", "/ui/minimap/time_trial.png", destinations );
		AddLadaButton( scene, destinations );

		return destinations;
	}

	public static void SetTarget( MapNavigationDestination destination )
	{
		if ( string.IsNullOrEmpty( destination.Id ) )
			return;

		_targetId = destination.Id;
		_title = destination.Title;
		_iconPath = NormalizeUiPath( destination.IconPath );
		_position = destination.WorldPosition;
		Revision++;
	}

	public static void Clear()
	{
		if ( !HasTarget )
			return;

		_targetId = "";
		_title = "";
		_iconPath = "";
		_position = Vector3.Zero;
		Revision++;
	}

	public static void TeleportToLadaButton()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying )
			return;

		var player = Player.FindLocalPlayer();
		if ( player is not { IsValid: true } )
			return;

		if ( VeloxNeoRaceRecords.TryGetLocalDrivenVeloxVehicle( out var drivenVehicle )
		     && drivenVehicle.IsValid()
		     && IsVehicleOwnedByLocalPlayer( drivenVehicle, player ) )
		{
			TeleportObject( drivenVehicle.GameObject.Root, LadaDriverOwnerTeleportPosition );
			return;
		}

		EjectLocalPlayerFromAnyChair( player );
		var body = player.Controller.GameObject;
		if ( !body.IsValid() )
			return;

		body.SetParent( null, true );
		TeleportObject( body, LadaButtonTeleportPosition );
	}

	private static bool IsVehicleOwnedByLocalPlayer( VeloxNeoVehicle vehicle, Player player )
	{
		if ( !vehicle.IsValid() || !player.IsValid() )
			return false;
		var playerOwner = player.Network.Owner;
		if ( playerOwner is null )
			return false;
		var vehicleOwner = vehicle.GameObject.Network.Owner;
		if ( vehicleOwner is null )
			vehicleOwner = Ownable.FindInSelfOrAncestors( vehicle.GameObject )?.Owner;
		return vehicleOwner is not null && vehicleOwner == playerOwner;
	}

	private static void EjectLocalPlayerFromAnyChair( Player player )
	{
		if ( player.Controller is not { IsValid: true } pc )
			return;
		var scene = player.Scene;
		if ( scene is null || !scene.IsValid )
			return;

		foreach ( var chair in scene.GetAll<BaseChair>() )
		{
			if ( !chair.IsValid() || !chair.IsOccupied )
				continue;
			if ( chair.GetOccupant() != pc )
				continue;

			chair.Eject( pc );
			return;
		}
	}

	public static void UpdateRuntime()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || !HasTarget )
			return;

		var player = Player.FindLocalPlayer();
		var scene = player?.Scene;
		if ( player is not { IsValid: true } || scene is null || !scene.IsValid || scene.IsEditor )
			return;

		RefreshTargetPosition( scene, player.GameObject.WorldPosition );

		var from = GetLocalNavigationOrigin( scene, player );
		if ( IsArrived( scene, from ) )
			Clear();
	}

	private static void TeleportObject( GameObject target, Vector3 worldPosition )
	{
		if ( !target.IsValid() || target.IsProxy )
			return;

		target.WorldPosition = worldPosition;
		target.Transform.ClearInterpolation();

		var chassis = target.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is { IsValid: true } && chassis.Body.IsValid() )
		{
			chassis.Body.Velocity = Vector3.Zero;
			chassis.Body.AngularVelocity = Vector3.Zero;
		}

		var body = target.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		if ( body.IsValid() )
		{
			body.Velocity = Vector3.Zero;
			body.AngularVelocity = Vector3.Zero;
		}
	}

	private static Vector3 GetLocalNavigationOrigin( Scene scene, Player player )
	{
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) && vehicle.IsValid() )
			return vehicle.WorldPosition;

		return player.GameObject.WorldPosition;
	}

	private static bool IsArrived( Scene scene, Vector3 fromWorldPosition )
	{
		if ( _targetId == "tuneshop" )
		{
			return scene.GetAllComponents<TuneshopEnterVolume>()
				.Any( x => x is { IsValid: true } && x.IsLocalPlayerInZone() );
		}

		if ( _targetId.StartsWith( "timetrial:", StringComparison.Ordinal ) )
		{
			var timeTrialId = _targetId["timetrial:".Length..];
			return scene.GetAllComponents<TimeTrialStartMarker>()
				.Any( x => x is { IsValid: true } && x.TimeTrialId == timeTrialId && x.IsLocalPlayerInZone() );
		}

		var delta = _position - fromWorldPosition;
		delta.z = 0f;
		return delta.LengthSquared <= ArrivalDistance * ArrivalDistance;
	}

	private static void RefreshTargetPosition( Scene scene, Vector3 fromWorldPosition )
	{
		var destinations = GetDestinations( scene, fromWorldPosition );
		var destination = destinations.FirstOrDefault( x => x.Id == _targetId );
		if ( string.IsNullOrEmpty( destination.Id ) )
			return;

		_title = destination.Title;
		_iconPath = NormalizeUiPath( destination.IconPath );
		_position = destination.WorldPosition;
	}

	private static void AddNearestTuneshop( Scene scene, Vector3 fromWorldPosition, List<MapNavigationDestination> destinations )
	{
		var tuneshop = scene.GetAllComponents<TuneshopEnterVolume>()
			.Where( x => x is { IsValid: true } )
			.OrderBy( x => (x.WorldPosition - fromWorldPosition).LengthSquared )
			.FirstOrDefault();

		if ( tuneshop is { IsValid: true } )
			destinations.Add( new MapNavigationDestination( "tuneshop", "Tuneshop", "/ui/minimap/wrench.png", tuneshop.WorldPosition ) );
	}

	private static void AddTimeTrialStart( Scene scene, string timeTrialId, string title, string iconPath, List<MapNavigationDestination> destinations )
	{
		var marker = scene.GetAllComponents<TimeTrialStartMarker>()
			.FirstOrDefault( x => x is { IsValid: true } && x.TimeTrialId == timeTrialId );

		if ( marker is { IsValid: true } )
			destinations.Add( new MapNavigationDestination( $"timetrial:{timeTrialId}", title, iconPath, marker.WorldPosition ) );
	}

	private static void AddNearestSpeedTrap( Scene scene, Vector3 fromWorldPosition, List<MapNavigationDestination> destinations )
	{
		var speedTrap = scene.GetAllComponents<SpeedTrapZone>()
			.Where( x => x is { IsValid: true } )
			.OrderBy( x => (x.WorldPosition - fromWorldPosition).LengthSquared )
			.FirstOrDefault();

		if ( speedTrap is { IsValid: true } )
			destinations.Add( new MapNavigationDestination( "speedtrap", "Speed Trap", "/ui/minimap/speedtrap.png", speedTrap.WorldPosition ) );
	}

	private static void AddLadaButton( Scene scene, List<MapNavigationDestination> destinations )
	{
		var button = scene.GetAllComponents<LadaSpawnerButton>().FirstOrDefault( x => x is { IsValid: true } );
		if ( button is { IsValid: true } )
			destinations.Add( new MapNavigationDestination( "lada", "LADA Button", "/ui/minimap/lada.png", button.WorldPosition ) );
	}

	private static string NormalizeUiPath( string path )
	{
		if ( string.IsNullOrWhiteSpace( path ) )
			return "/ui/minimap/navigation.png";

		var normalized = path.Trim().Replace( '\\', '/' );
		return normalized.StartsWith( '/' ) ? normalized : "/" + normalized;
	}
}
