using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;
using Sandbox.UI;
using VeloxNeo.Driving;

/// <summary> Local state for the drag run: timer, selected distance, ordered gates and PB upload. </summary>
public static class DragSession
{
	private static bool _active;
	private static float _startTime;
	private static int _progressCompleted;
	private static DragDistance _distance = DragDistance.OneQuarter;
	private static readonly List<float> _splitTimes = new();
	private static readonly List<GameObject> _spawnedGates = new();
	private static GameObject _spawnParent;
	private static float _lastPassTime = -1e9f;

	private const float MinSecondsBetweenPasses = 0.35f;
	private const float MinSecondsAfterStartBeforePass = 0.25f;

	public static bool IsActive =>
		_active
		|| (RaceStartCountdown.IsActive && RaceStartCountdown.Mode == RaceStartCountdown.CountdownMode.Drag);

	public static bool IsRunning => _active;

	public static bool IsCountdownActive =>
		RaceStartCountdown.IsActive && RaceStartCountdown.Mode == RaceStartCountdown.CountdownMode.Drag;

	public static DragDistance ActiveDistance => _distance;
	public static int ProgressCompleted => _progressCompleted;
	public static IReadOnlyList<float> SplitTimes => _splitTimes;
	public static float ElapsedSeconds => _active ? (float)Time.Now - _startTime : 0f;
	public static int ActiveGateCount => DragData.GetGateCount( _distance );

	public static float CountdownElapsed => IsCountdownActive ? RaceStartCountdown.Elapsed : 0f;

	public static float CountdownNormalized => IsCountdownActive
		? Math.Clamp( CountdownElapsed / Math.Max( 0.001f, StartCountdownData.ReleaseAt ), 0f, 1f )
		: 0f;

	public static string CountdownText => IsCountdownActive ? RaceStartCountdown.CountdownText : "";
	public static float CountdownStepProgress => IsCountdownActive ? RaceStartCountdown.CountdownStepProgress : 0f;

	public static bool IsLocalPlayerInAnyStartZone( Scene scene )
	{
		if ( scene is null || !scene.IsValid() || scene.IsEditor || !Game.IsPlaying )
			return false;

		foreach ( var marker in scene.GetAllComponents<TimeTrialStartMarker>() )
		{
			if ( marker is not { IsValid: true } || marker.TimeTrialId != DragData.DragId )
				continue;

			if ( marker.IsLocalPlayerInZone() )
				return true;
		}

		return false;
	}

	public static bool TryStart( Scene scene, DragDistance distance )
	{
		if ( IsActive || scene is null || !scene.IsValid() || !Game.IsPlaying )
			return false;

		if ( TimeTrial1Session.IsActive || TimeTrial2Session.IsActive || TimeTrial3Session.IsActive )
			return false;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) )
			return false;

		_active = false;
		_distance = distance;
		_progressCompleted = 0;
		_splitTimes.Clear();
		_lastPassTime = -1e9f;
		ClearSpawned();

		if ( !RaceStartCountdown.TryBegin( scene, vehicle, RaceStartCountdown.CountdownMode.Drag, () => StartRunAfterCountdown( scene ) ) )
			return false;

		VehicleRaceUiMirror.BroadcastCountdownBegin( vehicle, RaceStartCountdown.CountdownMode.Drag );
		DragyHud.SuppressForTimeTrial();
		DragHud.NotifyStateChanged();
		return true;
	}

	private static void StartRunAfterCountdown( Scene scene )
	{
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vehMirror ) && vehMirror.IsValid() )
			VehicleRaceUiMirror.BroadcastRunStarted( vehMirror, RaceUiMirror.Kind.Drag, _distance );
		_active = true;
		_startTime = (float)Time.Now;
		_lastPassTime = -1e9f;
		RefreshGateVisuals( scene );
		DragHud.PreloadLeaderboard( _distance );
		DragHud.NotifyStateChanged();
	}

	public static void Cancel( Scene scene )
	{
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vCancel ) && vCancel.IsValid() )
			VehicleRaceUiMirror.BroadcastRaceClear( vCancel );
		if ( RaceStartCountdown.IsActive && RaceStartCountdown.Mode == RaceStartCountdown.CountdownMode.Drag )
			RaceStartCountdown.Cancel();

		_active = false;
		ClearSpawned();
		DragHud.NotifyStateChanged();
	}

	public static bool OnGateTrigger( Scene scene, int gateIndex )
	{
		if ( scene is not { IsValid: true } || !Game.IsPlaying || !_active )
			return false;

		if ( gateIndex != _progressCompleted )
			return false;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out _ ) )
			return false;

		var t = (float)Time.Now;
		if ( t - _startTime < MinSecondsAfterStartBeforePass )
			return false;

		if ( t - _lastPassTime < MinSecondsBetweenPasses )
			return false;

		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/map/speedtrap.sound" );

		var elapsedFromStart = t - _startTime;
		_splitTimes.Add( elapsedFromStart );
		_lastPassTime = t;
		_progressCompleted++;

		DragHud.NotifySplit( gateIndex + 1, elapsedFromStart, _distance );
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vSp ) && vSp.IsValid() )
			VehicleRaceUiMirror.BroadcastDragSplit( vSp, gateIndex + 1, elapsedFromStart, _distance );

		if ( _progressCompleted >= ActiveGateCount )
		{
			_active = false;
			ClearSpawned();
			var shouldCompleteOnboarding = OnboardingFlow.IsActive && OnboardingFlow.CurrentTask == 2;
			var pushResult = TryPushDragPbIfImproved( elapsedFromStart, _splitTimes, _distance, shouldCompleteOnboarding );
			DragHud.NotifyFinished( elapsedFromStart, _splitTimes, _distance, pushResult.CloudWrite );
			if ( TimeTrial1Session.TryGetLocalVehicle( out var vFin ) && vFin.IsValid() )
				VehicleRaceUiMirror.BroadcastDragFinished( vFin, elapsedFromStart, _distance );
			OnboardingFlow.NotifyDragstripFinished( pushResult.PushedOnboardingWithDrag );
			return true;
		}

		RefreshGateVisuals( scene );
		DragHud.NotifyStateChanged();
		return true;
	}

	private static (bool PushedOnboardingWithDrag, Task CloudWrite) TryPushDragPbIfImproved( float totalSeconds, IReadOnlyList<float> cumulativeSplits, DragDistance distance, bool includeOnboardingCompletion )
	{
		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd )
			return (false, Task.CompletedTask);

		var sid = pd.SteamId;
		if ( !SteamIdRules.IsUsableSteam64Id( sid ) )
			return (false, Task.CompletedTask);

		var recordId = DragData.GetRecordId( distance );
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( sid, out var row )
		     && row?.DragRecords is { } map
		     && map.TryGetValue( recordId, out var oldPb )
		     && oldPb is not null
		     && totalSeconds >= oldPb.TotalSeconds - 0.0001f )
			return (false, Task.CompletedTask);

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) || !vehicle.IsValid() )
			return (false, Task.CompletedTask);

		var dto = new DragRecordCloudDto
		{
			TotalSeconds = totalSeconds,
			Splits = cumulativeSplits is { Count: > 0 } ? new List<float>( cumulativeSplits ) : new(),
			VehicleId = VehicleCloudId.Resolve( vehicle.GameObject ),
			DistanceKey = DragData.GetDistanceKey( distance )
		};

		if ( includeOnboardingCompletion )
		{
			return (true, PlayerVehicleCloudSync.PushDragRecordWithOnboardingStepAsync( sid, recordId, dto, OnboardingFlow.DragstripCompletedStep ));
		}

		return (false, PlayerVehicleCloudSync.PushDragRecordAsync( sid, recordId, dto ));
	}

	private static void EnsureSpawnParent( Scene scene )
	{
		if ( _spawnParent.IsValid() )
			return;

		var start = scene.GetAllComponents<TimeTrialStartMarker>()
			.FirstOrDefault( marker => marker is { IsValid: true } && marker.TimeTrialId == DragData.DragId );

		if ( start is { IsValid: true } && start.GameObject?.Parent is { IsValid: true } parent )
		{
			_spawnParent = parent;
			return;
		}

		_spawnParent = new GameObject( true, "DragObjects_Runtime" );
		_spawnParent.Flags |= GameObjectFlags.NotSaved;
	}

	private static void ClearSpawned()
	{
		foreach ( var gate in _spawnedGates )
		{
			if ( gate.IsValid() )
				gate.Destroy();
		}

		_spawnedGates.Clear();
	}

	private static void RefreshGateVisuals( Scene scene )
	{
		ClearSpawned();
		if ( !_active )
			return;

		EnsureSpawnParent( scene );
		if ( !_spawnParent.IsValid() )
			return;

		var positions = DragData.GetGatePositions( _distance );
		if ( _progressCompleted >= positions.Count )
			return;

		SpawnGate( positions[_progressCompleted], _progressCompleted, _progressCompleted == positions.Count - 1 );
	}

	private static void SpawnGate( Vector3 position, int index, bool isFinish )
	{
		var gate = new GameObject( true, $"drag_gate_{index + 1}" );
		gate.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		gate.Parent = _spawnParent;
		gate.WorldPosition = position;
		gate.WorldRotation = DragData.GateWorldRotation;
		gate.LocalScale = DragData.GateRootScale;

		var zone = gate.Components.Create<DragGateZone>();
		zone.GateIndex = index;
		zone.GateLabel = DragData.GetGateLabel( _distance, index );
		zone.IsFinishGate = isFinish;

		_spawnedGates.Add( gate );
	}
}
