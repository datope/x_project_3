using Sandbox;
using System.Linq;
using VeloxNeo.Vehicles.Kamaz;

public static class TruckJobSession
{
	private const float MissingActiveSessionGraceSeconds = 10f;

	private static bool _active;
	private static TruckJobMission _mission;
	private static string _activeUnloadingPointId = "";
	private static string _localUnloadingPointId = "";
	private static GameObject _localUnloadingPointObject;
	private static float _startedAt;
	private static float _deliveryTimeLimitSeconds;
	private static TimeSince _lastBeginLocal;

	public static bool IsActive => _active;
	public static TruckJobMission Mission => _mission;
	public static string ActiveUnloadingPointId => _activeUnloadingPointId;
	public static bool HasTimeLimit => _active && _deliveryTimeLimitSeconds > 0f;
	public static float ElapsedSeconds => _active ? TruckJobBoard.HostTimeNow - _startedAt : 0f;
	public static float TimeLeftSeconds => HasTimeLimit ? MathF.Max( 0f, _deliveryTimeLimitSeconds - ElapsedSeconds ) : 0f;

	public static void UpdateRuntime()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || Connection.Local is null )
			return;

		var board = TruckJobBoard.Instance;
		if ( !board.IsValid() )
			return;

		var active = board.ActiveSessions.FirstOrDefault( session => session is not null && session.DriverId == Connection.Local.Id );
		if ( active is not null && active.Mission is not null )
		{
			if ( !_active || _mission?.Id != active.Mission.Id )
				BeginLocal( active.Mission, active.StartedAtHost );
			else
				EnsureLocalUnloadingPoint();
			return;
		}

		if ( _active && _lastBeginLocal > MissingActiveSessionGraceSeconds )
			Cancel();
	}

	public static void BeginLocal( TruckJobMission mission, float startedAtHost = 0f )
	{
		if ( mission is null || mission.Id == System.Guid.Empty || !Game.IsPlaying || !TruckJobPointMarker.IsLocalPlayerTruckDriver() )
			return;

		_active = true;
		_mission = mission;
		_activeUnloadingPointId = mission.UnloadingPointId ?? "";
		_startedAt = startedAtHost > 0f ? startedAtHost : TruckJobBoard.HostTimeNow;
		_deliveryTimeLimitSeconds = mission.HasTimeLimit ? mission.DeliveryTimeLimitSeconds : 0f;
		_lastBeginLocal = 0;

		TruckJobNavigationTarget.ShowUnloadingPoint( mission );
		EnsureLocalUnloadingPoint();
	}

	public static void Cancel()
	{
		_active = false;
		_mission = null;
		_activeUnloadingPointId = "";
		_startedAt = 0f;
		_deliveryTimeLimitSeconds = 0f;
		TruckJobNavigationTarget.Clear();
		DestroyLocalUnloadingPoint();
	}

	public static void RequestCancel()
	{
		if ( !_active )
			return;

		var board = TruckJobBoard.Instance;
		if ( board.IsValid() )
			board.CancelActiveMissionRpc();
	}

	public static bool IsLocalPlayerAtUnloadingZone( out bool stopped )
	{
		stopped = false;
		if ( !_active || string.IsNullOrWhiteSpace( _activeUnloadingPointId ) )
			return false;

		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return false;

		var marker = scene.GetAllComponents<TruckJobPointMarker>()
			.FirstOrDefault( x => x is { IsValid: true, PointKind: TruckJobPointKind.Unloading } && x.PointId == _activeUnloadingPointId );
		if ( marker is not { IsValid: true } || !marker.IsLocalPlayerInZone() )
			return false;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) || !vehicle.IsValid() )
			return false;
		if ( !string.Equals( VehicleCloudId.Resolve( vehicle.GameObject.Root ), KamazTune.VehicleId, System.StringComparison.OrdinalIgnoreCase ) )
			return false;

		if ( vehicle.Controller is { IsValid: true } controller )
			stopped = controller.TotalSpeed <= 8f / 3.6f * 39.3701f;

		return true;
	}

	public static bool IsLocalUnloadingTarget( TruckJobPointMarker marker )
	{
		return _active
			&& marker is { IsValid: true, PointKind: TruckJobPointKind.Unloading }
			&& !string.IsNullOrWhiteSpace( _activeUnloadingPointId )
			&& marker.PointId == _activeUnloadingPointId;
	}

	private static void EnsureLocalUnloadingPoint()
	{
		if ( !_active || string.IsNullOrWhiteSpace( _activeUnloadingPointId ) )
		{
			DestroyLocalUnloadingPoint();
			return;
		}

		if ( _localUnloadingPointObject.IsValid() && _localUnloadingPointId == _activeUnloadingPointId )
			return;

		DestroyLocalUnloadingPoint();
		_localUnloadingPointObject = GameManager.CreateLocalTruckUnloadingPointObject( _activeUnloadingPointId );
		_localUnloadingPointId = _localUnloadingPointObject.IsValid() ? _activeUnloadingPointId : "";
	}

	private static void DestroyLocalUnloadingPoint()
	{
		if ( _localUnloadingPointObject.IsValid() )
			_localUnloadingPointObject.Destroy();

		_localUnloadingPointObject = null;
		_localUnloadingPointId = "";
	}
}
