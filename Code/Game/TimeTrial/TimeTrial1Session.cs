using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;
using Sandbox.UI;
using VeloxNeo.Driving;

/// <summary> Локальное состояние таймтриала 1: таймер, отсечки, динамические чекпойнты (только клиент текущего игрока). </summary>
public static class TimeTrial1Session
{
	private static bool _active;
	private static float _startTime;
	private static int _progressCompleted;
	private static readonly List<float> _sectorTimes = new();
	private static readonly List<GameObject> _spawnedVisuals = new();
	private static GameObject _spawnParent;
	private static float _lastPassTime = -1e9f;
	private const float MinSecondsBetweenPasses = 0.35f;
	private const float MinSecondsAfterStartBeforePass = 0.4f;

	public static bool IsActive =>
		_active
		|| (RaceStartCountdown.IsActive && RaceStartCountdown.Mode == RaceStartCountdown.CountdownMode.TimeTrial1);
	public static int ProgressCompleted => _progressCompleted;
	/// <summary> Время от старта до проезда каждого чекпойнта (кумулятивно, по порядку CP). </summary>
	public static IReadOnlyList<float> SectorTimes => _sectorTimes;
	public static float ElapsedSeconds => _active ? (float)Time.Now - _startTime : 0f;

	public static bool IsLocalPlayerInAnyStartZone( Scene scene )
	{
		if ( scene is null || !scene.IsValid() || scene.IsEditor || !Game.IsPlaying )
			return false;

		foreach ( var m in scene.GetAllComponents<TimeTrialStartMarker>() )
		{
			if ( m is not { IsValid: true } || m.TimeTrialId != TimeTrial1Data.TrialId )
				continue;
			if ( m.IsLocalPlayerInZone() )
				return true;
		}

		return false;
	}

	public static bool TryStart( Scene scene )
	{
		if ( IsActive || scene is null || !scene.IsValid() || !Game.IsPlaying )
			return false;

		if ( TimeTrial2Session.IsActive || TimeTrial3Session.IsActive || DragSession.IsActive )
			return false;

		if ( !TryGetLocalVehicle( out var vehicle ) )
			return false;

		_active = false;
		_progressCompleted = 0;
		_sectorTimes.Clear();
		_lastPassTime = -1e9f;
		ClearSpawned();

		if ( !RaceStartCountdown.TryBegin( scene, vehicle, RaceStartCountdown.CountdownMode.TimeTrial1, () => StartRunAfterCountdown( scene ) ) )
			return false;

		VehicleRaceUiMirror.BroadcastCountdownBegin( vehicle, RaceStartCountdown.CountdownMode.TimeTrial1 );
		DragyHud.SuppressForTimeTrial();
		TimeTrialHud.NotifyStateChanged();
		return true;
	}

	private static void StartRunAfterCountdown( Scene scene )
	{
		if ( TryGetLocalVehicle( out var vehMirror ) && vehMirror.IsValid() )
			VehicleRaceUiMirror.BroadcastRunStarted( vehMirror, RaceUiMirror.Kind.TimeTrial1 );
		_active = true;
		_startTime = (float)Time.Now;
		_lastPassTime = -1e9f;
		EnsureSpawnParent( scene );
		RefreshCheckpointVisuals( scene );
		TimeTrialHud.PreloadLeaderboard( TimeTrial1Data.TrialId );
		TimeTrialHud.NotifyStateChanged();
	}

	/// <summary> Вызывается с меша финиша (<see cref="TimeTrialFinishMeshTrigger"/>). </summary>
	public static void OnFinishLineMeshTrigger( Scene scene, float t )
	{
		if ( scene is not { IsValid: true } || !Game.IsPlaying || !_active )
			return;
		if ( !TryGetLocalVehicle( out _ ) )
			return;
		if ( _progressCompleted != TimeTrial1Data.LastCheckpointIndex )
			return;
		if ( t - _startTime < MinSecondsAfterStartBeforePass )
			return;
		if ( t - _lastPassTime < MinSecondsBetweenPasses )
			return;

		var nextIdx = _progressCompleted;
		var elapsedFromStart = t - _startTime;
		_sectorTimes.Add( elapsedFromStart );
		_lastPassTime = t;
		_progressCompleted++;

		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/map/speedtrap.sound" );

		TimeTrialHud.NotifySplit( nextIdx + 1, elapsedFromStart, TimeTrial1Data.TrialId );
		if ( TryGetLocalVehicle( out var vSplit0 ) && vSplit0.IsValid() )
			VehicleRaceUiMirror.BroadcastTimeTrialSplit( vSplit0, nextIdx + 1, elapsedFromStart, TimeTrial1Data.TrialId );

		if ( _progressCompleted >= TimeTrial1Data.CheckpointWorldPositions.Count )
		{
			var total = t - _startTime;
			_active = false;
			ClearSpawned();
			var cloudWrite = TryPushTimeTrialPbIfImproved( total, _sectorTimes );
			TimeTrialHud.NotifyFinished( total, _sectorTimes, TimeTrial1Data.TrialId, cloudWrite );
			if ( TryGetLocalVehicle( out var vFin0 ) && vFin0.IsValid() )
				VehicleRaceUiMirror.BroadcastTimeTrialFinished( vFin0, total, TimeTrial1Data.TrialId );
			return;
		}

		RefreshCheckpointVisuals( scene );
		TimeTrialHud.NotifyStateChanged();
	}

	public static void Cancel( Scene scene )
	{
		if ( TryGetLocalVehicle( out var vCancel ) && vCancel.IsValid() )
			VehicleRaceUiMirror.BroadcastRaceClear( vCancel );
		if ( RaceStartCountdown.IsActive && RaceStartCountdown.Mode == RaceStartCountdown.CountdownMode.TimeTrial1 )
			RaceStartCountdown.Cancel();
		_active = false;
		ClearSpawned();
		TimeTrialHud.NotifyStateChanged();
	}

	public static void Tick( Scene scene )
	{
		if ( scene is null || !scene.IsValid() || !Game.IsPlaying )
			return;

		if ( !_active )
			return;

		if ( !TryGetLocalVehicle( out var v ) )
			return;

		var root = v.GameObject.Root;
		var b = root.GetBounds();
		var t = (float)Time.Now;

		if ( t - _startTime < MinSecondsAfterStartBeforePass )
			return;

		if ( t - _lastPassTime < MinSecondsBetweenPasses )
			return;

		if ( _progressCompleted >= TimeTrial1Data.CheckpointWorldPositions.Count )
			return;

		var nextIdx = _progressCompleted;
		// Финиш: только <see cref="TimeTrialFinishMeshTrigger"/> + ModelCollider по мешу (как спидтрап).
		if ( nextIdx == TimeTrial1Data.LastCheckpointIndex )
			return;

		if ( !TryHitCheckpoint( nextIdx, b ) )
			return;

		var elapsedFromStart = t - _startTime;
		_sectorTimes.Add( elapsedFromStart );
		_lastPassTime = t;
		_progressCompleted++;

		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/map/speedtrap.sound" );

		TimeTrialHud.NotifySplit( nextIdx + 1, elapsedFromStart, TimeTrial1Data.TrialId );
		if ( TryGetLocalVehicle( out var vSplit1 ) && vSplit1.IsValid() )
			VehicleRaceUiMirror.BroadcastTimeTrialSplit( vSplit1, nextIdx + 1, elapsedFromStart, TimeTrial1Data.TrialId );

		if ( _progressCompleted >= TimeTrial1Data.CheckpointWorldPositions.Count )
		{
			var total = t - _startTime;
			_active = false;
			ClearSpawned();
			var cloudWrite = TryPushTimeTrialPbIfImproved( total, _sectorTimes );
			TimeTrialHud.NotifyFinished( total, _sectorTimes, TimeTrial1Data.TrialId, cloudWrite );
			if ( TryGetLocalVehicle( out var vFin1 ) && vFin1.IsValid() )
				VehicleRaceUiMirror.BroadcastTimeTrialFinished( vFin1, total, TimeTrial1Data.TrialId );
			return;
		}

		RefreshCheckpointVisuals( scene );
		TimeTrialHud.NotifyStateChanged();
	}

	/// <summary> Отправка в облако только при улучшении <paramref name="totalSeconds"/> (отсечки уезжают вместе с забегом). </summary>
	private static Task TryPushTimeTrialPbIfImproved( float totalSeconds, IReadOnlyList<float> cumulativeSplits )
	{
		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd )
			return Task.CompletedTask;
		var sid = pd.SteamId;
		if ( !SteamIdRules.IsUsableSteam64Id( sid ) )
			return Task.CompletedTask;
		var tid = TimeTrial1Data.TrialId;
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( sid, out var row )
		     && row?.TimeTrialRecords is { } map
		     && map.TryGetValue( tid, out var oldPb )
		     && oldPb is not null
		     && totalSeconds >= oldPb.TotalSeconds - 0.0001f )
			return Task.CompletedTask;

		if ( !TryGetLocalVehicle( out var veh ) || !veh.IsValid() )
			return Task.CompletedTask;
		var vehicleId = VehicleCloudId.Resolve( veh.GameObject );

		var dto = new TimeTrialPbCloudDto
		{
			TotalSeconds = totalSeconds,
			Splits = cumulativeSplits is { Count: > 0 } ? new List<float>( cumulativeSplits ) : new(),
			VehicleId = vehicleId
		};
		return PlayerVehicleCloudSync.PushTimeTrialRecordAsync( sid, tid, dto );
	}

	private static bool TryHitCheckpoint( int index, BBox vehicleBounds )
	{
		var pos = TimeTrial1Data.CheckpointWorldPositions[index];
		var r = TimeTrial1Data.InterCheckpointRadiusMeters.MeterToInch();
		var dx = vehicleBounds.Center.x - pos.x;
		var dy = vehicleBounds.Center.y - pos.y;
		var dz = vehicleBounds.Center.z - pos.z;
		return dx * dx + dy * dy + dz * dz <= r * r;
	}

	private static void EnsureSpawnParent( Scene scene )
	{
		if ( _spawnParent.IsValid() )
			return;

		var start = scene.GetAllComponents<TimeTrialStartMarker>()
			.FirstOrDefault( m => m is { IsValid: true } && m.TimeTrialId == TimeTrial1Data.TrialId );
		if ( start is { IsValid: true } && start.GameObject?.Parent is { IsValid: true } p )
		{
			_spawnParent = p;
			return;
		}

		_spawnParent = new GameObject( true, "TimeTrial1Objects_Runtime" );
		_spawnParent.Flags |= GameObjectFlags.NotSaved;
	}

	private static void ClearSpawned()
	{
		foreach ( var g in _spawnedVisuals )
		{
			if ( g.IsValid() )
				g.Destroy();
		}
		_spawnedVisuals.Clear();
	}

	private static void RefreshCheckpointVisuals( Scene scene )
	{
		ClearSpawned();
		if ( !_active )
			return;

		EnsureSpawnParent( scene );
		if ( !_spawnParent.IsValid() )
			return;

		var indices = GetVisibleCheckpointIndices();
		foreach ( var i in indices )
		{
			SpawnOne( scene, i );
		}
	}

	/// <summary> После <paramref name="progressCompleted" /> пройденных: какие чекпойнты показать. </summary>
	private static int[] GetVisibleCheckpointIndices()
	{
		var n = TimeTrial1Data.CheckpointWorldPositions.Count;
		if ( _progressCompleted >= n )
			return Array.Empty<int>();

		if ( _progressCompleted == n - 1 )
			return new[] { n - 1 };

		return new[] { _progressCompleted, _progressCompleted + 1 };
	}

	private static void SpawnOne( Scene scene, int index )
	{
		var pos = TimeTrial1Data.CheckpointWorldPositions[index];
		var go = new GameObject( true, $"tt1_cp_{index + 1}" );
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		go.Parent = _spawnParent;
		go.WorldPosition = pos;
		go.WorldRotation = index < TimeTrial1Data.CheckpointWorldRotations.Count
			? TimeTrial1Data.CheckpointWorldRotations[index]
			: Rotation.Identity;
		var rootS = index == TimeTrial1Data.LastCheckpointIndex
			? TimeTrial1Data.LastCheckpointRootScale
			: TimeTrial1Data.IntermediateCheckpointRootScale;
		go.LocalScale = new Vector3( rootS, rootS, rootS );

		var m = go.Components.Create<TimeTrialCheckpointMarker>();
		m.CheckpointId = $"cp_{index + 1}";
		
		if ( index == TimeTrial1Data.LastCheckpointIndex )
		{
			m.UseModelMeshTrigger = true;
			m.ArrowIconPath = "models/sprites/finish.png";
			m.BillboardMode = SpriteRenderer.BillboardMode.Always;
		}

		_spawnedVisuals.Add( go );
	}

	public static bool TryGetLocalVehicle( out VeloxNeoVehicle vehicle ) =>
		VeloxNeoRaceRecords.TryGetLocalDrivenVeloxVehicle( out vehicle );
}
