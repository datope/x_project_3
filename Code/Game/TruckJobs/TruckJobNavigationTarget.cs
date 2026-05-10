using Sandbox;
using System.Linq;

public static class TruckJobNavigationTarget
{
	private static Guid _missionId;
	private static string _title = "";
	private static Vector3 _position;
	private static string _pointId = "";
	private static TruckJobPointKind _pointKind;
	private static float _expiresAtHost;

	public static bool HasTarget => _missionId != Guid.Empty;
	public static string Title => _title;
	public static Vector3 Position => _position;
	public static string PointId => _pointId;
	public static TruckJobPointKind PointKind => _pointKind;
	public static bool IsLoadingTarget => HasTarget && _pointKind == TruckJobPointKind.Loading;
	public static bool IsUnloadingTarget => HasTarget && _pointKind == TruckJobPointKind.Unloading;
	public static float SecondsLeft => HasTarget ? MathF.Max( 0f, _expiresAtHost - TruckJobBoard.HostTimeNow ) : 0f;

	public static void ShowLoadingPoint( TruckJobMission mission )
	{
		if ( mission is null || mission.Id == Guid.Empty )
			return;

		if ( !TruckJobPointCatalog.TryGetLoadingPoint( mission.LoadingPointId, out var point ) )
			return;

		_missionId = mission.Id;
		_title = "Your cargo is here";
		_position = point.Position;
		_pointId = point.Id;
		_pointKind = TruckJobPointKind.Loading;
		_expiresAtHost = mission.ExpiresAtHost;
	}

	public static void ShowUnloadingPoint( TruckJobMission mission )
	{
		if ( mission is null || mission.Id == Guid.Empty )
			return;

		if ( !TruckJobPointCatalog.TryGetUnloadingPoint( mission.UnloadingPointId, out var point ) )
			return;

		_missionId = mission.Id;
		_title = "Deliver cargo here";
		_position = point.Position;
		_pointId = point.Id;
		_pointKind = TruckJobPointKind.Unloading;
		_expiresAtHost = mission.HasTimeLimit ? TruckJobBoard.HostTimeNow + mission.DeliveryTimeLimitSeconds : 0f;
	}

	public static void Clear()
	{
		_missionId = Guid.Empty;
		_title = "";
		_position = Vector3.Zero;
		_pointId = "";
		_pointKind = default;
		_expiresAtHost = 0f;
	}

	public static bool IsStillValid()
	{
		if ( _missionId == Guid.Empty )
			return false;

		if ( TruckJobSession.IsActive && TruckJobSession.Mission?.Id == _missionId )
			return true;

		var board = TruckJobBoard.Instance;
		return board is { IsValid: true } && board.Missions.Any( mission => mission is not null && mission.Id == _missionId );
	}
}
