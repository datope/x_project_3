using Sandbox;
using System.Linq;

public static class TruckJobNavigationTarget
{
	private static Guid _missionId;
	private static string _title = "";
	private static Vector3 _position;

	public static bool HasTarget => _missionId != Guid.Empty;
	public static string Title => _title;
	public static Vector3 Position => _position;

	public static void ShowLoadingPoint( TruckJobMission mission )
	{
		if ( mission is null || mission.Id == Guid.Empty )
			return;

		if ( !TruckJobPointCatalog.TryGetLoadingPoint( mission.LoadingPointId, out var point ) )
			return;

		_missionId = mission.Id;
		_title = "Your cargo is here";
		_position = point.Position;
	}

	public static void Clear()
	{
		_missionId = Guid.Empty;
		_title = "";
		_position = Vector3.Zero;
	}

	public static bool IsStillValid()
	{
		if ( _missionId == Guid.Empty )
			return false;

		var board = TruckJobBoard.Instance;
		return board is { IsValid: true } && board.Missions.Any( mission => mission is not null && mission.Id == _missionId );
	}
}
