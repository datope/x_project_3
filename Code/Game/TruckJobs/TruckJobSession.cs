using Sandbox;

public static class TruckJobSession
{
	private static bool _active;
	private static string _activeUnloadingPointId = "";

	public static bool IsActive => _active;

	public static void BeginPlaceholderJob()
	{
		if ( !Game.IsPlaying || !TruckJobPointMarker.IsLocalPlayerTruckDriver() )
			return;

		_active = true;
	}

	public static void Cancel()
	{
		_active = false;
		_activeUnloadingPointId = "";
	}

	public static bool IsLocalUnloadingTarget( TruckJobPointMarker marker )
	{
		return _active
			&& marker is { IsValid: true, PointKind: TruckJobPointKind.Unloading }
			&& !string.IsNullOrWhiteSpace( _activeUnloadingPointId )
			&& marker.PointId == _activeUnloadingPointId;
	}
}
