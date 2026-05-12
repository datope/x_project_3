using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using VeloxNeo.Driving;
using VeloxNeo.Vehicles.Kamaz;

/// <summary>
/// Сетевой синглтон. Хост держит общий пул из <see cref="MissionSlotCount"/> заказов; клиенты читают через
/// <see cref="MissionsJson"/>. Логика «кто первый забрал» — на хосте: <see cref="ClaimMissionRpc"/>.
/// </summary>
[Title( "Truck Job Board" )]
[Category( "Gameplay" )]
public sealed class TruckJobBoard : Component
{
	public const int MissionSlotCount = 5;
	private const string DebugFixedCargoId = "giant_watermelon";
	private const string DebugFixedLoadingPointId = "truck_load_001";
	private const string DebugFixedUnloadingPointId = "truck_unload_005";
	private const int DebugFixedBaseRatePerKm = 100;
	private const float DebugFixedDeliverySecondsPerKm = 90f;
	private const float WorldUnitToKilometer = 0.0254f / 1000f;
	private const float BaseSpeedPayoutCoefficient = 1f;
	private const long PickupBonus = 100;
	private const float LoadingZoneRadius = 175f;
	private const float LoadingZoneHalfHeight = 900f;
	private const float UnloadingZoneRadius = 450f;
	private const float UnloadingCargoRadius = 650f;
	private const float UnloadingZoneHalfHeight = 1200f;
	private const float InchPerSecondToKmh = 0.0254f * 3.6f;
	private const float CargoPreloadTimeoutSeconds = 45f;

	/// <summary> Минимальное/максимальное «время жизни» заказа на доске (секунды). </summary>
	private const float MissionMinLifetimeSeconds = 600f;
	private const float MissionMaxLifetimeSeconds = 1800f;

	/// <summary> Текущая доска как JSON; меняется только хостом, синкается всем. </summary>
	[Sync( SyncFlags.FromHost )] public string MissionsJson { get; set; } = "[]";

	/// <summary> Серверная ревизия (для клиентских хешей UI). </summary>
	[Sync( SyncFlags.FromHost )] public int Revision { get; set; }
	[Sync( SyncFlags.FromHost ), Change( nameof( OnHostNowChanged ) )] public float HostNow { get; set; }
	[Sync( SyncFlags.FromHost )] public string ActiveJobsJson { get; set; } = "[]";

	private readonly List<TruckJobMission> _hostMissions = new();
	private readonly Dictionary<Guid, ActiveTruckJob> _hostActiveJobsByDriver = new();
	private readonly Dictionary<Guid, PendingCargoPreload> _hostPendingCargoPreloadsByDriver = new();
	private readonly HashSet<Guid> _hostClaimingMissionIds = new();
	private TimeSince _lastHostClockSync;
	private float _hostNowSnapshot;
	private float _hostNowLocalReceivedAt;
	private bool _debugFixedMissionEnabled;

	private sealed class PendingCargoPreload
	{
		public Guid MissionId { get; init; }
		public Guid RequestId { get; init; }
		public float StartedAtHost { get; init; }
	}

	public static TruckJobBoard Instance
	{
		get
		{
			foreach ( var scene in Sandbox.Scene.All )
			{
				if ( scene is null || !scene.IsValid )
					continue;
				var found = scene.GetAllComponents<TruckJobBoard>().FirstOrDefault( x => x.IsValid() );
				if ( found is not null )
					return found;
			}
			return null;
		}
	}

	/// <summary> Кеш десериализации последнего JSON, чтобы не парсить каждый кадр. </summary>
	private string _lastDeserializedJson;
	private List<TruckJobMission> _lastDeserialized;
	private string _lastActiveDeserializedJson;
	private List<TruckJobActiveSession> _lastActiveDeserialized;

	public static float HostTimeNow => Instance is { IsValid: true } board && board.HostNow > 0f
		? board.EstimatedHostTimeNow
		: (float)Time.Now;

	/// <summary> Распарсенный список (host: «правда», client: из JSON). </summary>
	public IReadOnlyList<TruckJobMission> Missions
	{
		get
		{
			if ( !Networking.IsActive || Networking.IsHost )
				return _hostMissions;

			var json = MissionsJson;
			if ( _lastDeserialized is not null && _lastDeserializedJson == json )
				return _lastDeserialized;

			_lastDeserialized = TryDeserialize( json ) ?? new List<TruckJobMission>();
			_lastDeserializedJson = json;
			return _lastDeserialized;
		}
	}

	public IReadOnlyList<TruckJobActiveSession> ActiveSessions
	{
		get
		{
			if ( !Networking.IsActive || Networking.IsHost )
				return _hostActiveJobsByDriver
					.Select( pair => new TruckJobActiveSession( pair.Key, pair.Value.Mission, pair.Value.StartedAtHost ) )
					.ToArray();

			var json = ActiveJobsJson;
			if ( _lastActiveDeserialized is not null && _lastActiveDeserializedJson == json )
				return _lastActiveDeserialized;

			_lastActiveDeserialized = TryDeserializeActiveSessions( json ) ?? new List<TruckJobActiveSession>();
			_lastActiveDeserializedJson = json;
			return _lastActiveDeserialized;
		}
	}

	protected override void OnStart()
	{
		if ( Networking.IsActive && !Networking.IsHost )
		{
			CaptureHostNow( HostNow );
			return;
		}

		EnsureFilledHost();
		SyncHostClock();
		PushHostStateToSync();
	}

	private float EstimatedHostTimeNow
	{
		get
		{
			if ( !Networking.IsActive || Networking.IsHost )
				return (float)Time.Now;

			if ( _hostNowSnapshot <= 0f && HostNow > 0f )
				CaptureHostNow( HostNow );

			if ( _hostNowSnapshot <= 0f )
				return (float)Time.Now;

			return _hostNowSnapshot + MathF.Max( 0f, (float)Time.Now - _hostNowLocalReceivedAt );
		}
	}

	private void OnHostNowChanged( float oldValue, float newValue )
	{
		CaptureHostNow( newValue );
	}

	private void CaptureHostNow( float hostNow )
	{
		if ( hostNow <= 0f )
			return;

		_hostNowSnapshot = hostNow;
		_hostNowLocalReceivedAt = (float)Time.Now;
	}

	protected override void OnUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		UpdateHostClockSync();
		UpdatePendingCargoPreloadsHost();
		UpdateActiveJobsHost();

		var mutated = ExpireOldMissionsHost();
		mutated |= EnsureFilledHost();
		if ( mutated )
			PushHostStateToSync();
	}

	public void ForceRefreshHost()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		_debugFixedMissionEnabled = false;
		_hostMissions.Clear();
		EnsureFilledHost();
		PushHostStateToSync();
	}

	public void ForceRefreshDebugFixedMissionHost()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		_debugFixedMissionEnabled = true;
		_hostMissions.Clear();
		EnsureFilledHost();
		PushHostStateToSync();
	}

	private bool ExpireOldMissionsHost()
	{
		var now = (float)Time.Now;
		var removed = _hostMissions.RemoveAll( m => m is null || !_hostClaimingMissionIds.Contains( m.Id ) && m.ExpiresAtHost <= now );
		return removed > 0;
	}

	private void UpdateHostClockSync()
	{
		if ( _lastHostClockSync < 1f )
			return;

		_lastHostClockSync = 0;
		SyncHostClock();
	}

	private void SyncHostClock()
	{
		HostNow = (float)Time.Now;
	}

	private bool EnsureFilledHost()
	{
		var added = false;
		while ( _hostMissions.Count < MissionSlotCount )
		{
			_hostMissions.Add( CreateRandomMissionHost() );
			added = true;
		}
		added |= EnsureDebugFixedMissionHost();
		return added;
	}

	private bool EnsureDebugFixedMissionHost()
	{
		if ( !_debugFixedMissionEnabled )
			return false;

		if ( _hostMissions.Any( IsDebugFixedMission ) )
			return false;

		var mission = CreateDebugFixedMissionHost();
		if ( _hostMissions.Count < MissionSlotCount )
		{
			_hostMissions.Add( mission );
			return true;
		}

		var index = Random.Shared.Int( 0, MissionSlotCount - 1 );
		_hostMissions[index] = mission;
		return true;
	}

	private static bool IsDebugFixedMission( TruckJobMission mission )
	{
		return mission is not null
			&& mission.CargoId == DebugFixedCargoId
			&& mission.LoadingPointId == DebugFixedLoadingPointId
			&& mission.UnloadingPointId == DebugFixedUnloadingPointId
			&& mission.HasTimeLimit;
	}

	private static TruckJobMission CreateRandomMissionHost()
	{
		var entry = TruckCargoCatalog.RandomEntry();
		var loading = TruckJobPointCatalog.RandomLoadingPoint();
		var unloading = TruckJobPointCatalog.RandomUnloadingPoint();
		var props = TruckCargoCatalog.RandomPropCount( entry.Size );
		var distanceKm = MathF.Round( (loading.Position - unloading.Position).Length * WorldUnitToKilometer, 1 );
		var lifetime = Random.Shared.Float( MissionMinLifetimeSeconds, MissionMaxLifetimeSeconds );
		var baseRate = RoundToNearestTen( Random.Shared.Int( 50, 150 ) );
		var hasFailurePenalty = Random.Shared.Float() < 0.3f;
		var hasTimeLimit = Random.Shared.Float() < 0.4f;
		var quietRouteMultiplier = loading.HasQuarryRateBonus ? 1.5f : 1f;
		var successMultiplier = hasFailurePenalty ? 1.2f : 1f;
		var timeLimitMultiplier = hasTimeLimit ? 1.2f : 1f;
		var baseDistanceValue = distanceKm * baseRate;
		var penalty = hasFailurePenalty
			? RoundToNearestTen( baseDistanceValue * Random.Shared.Float( 0.1f, 0.3f ) )
			: 0L;
		var deliveryLimitSeconds = hasTimeLimit
			? RoundToNearestTen( distanceKm * Random.Shared.Float( 60f, 120f ) )
			: 0;
		var payout = PickupBonus + RoundToNearestTen( baseDistanceValue
			* entry.RewardMultiplier
			* quietRouteMultiplier
			* successMultiplier
			* timeLimitMultiplier
			* BaseSpeedPayoutCoefficient );

		return new TruckJobMission
		{
			Id = Guid.NewGuid(),
			CargoId = entry.Id,
			CargoName = entry.Name,
			CargoIdent = entry.Ident,
			PropCount = props,
			CargoSize = entry.Size,
			LoadingPointId = loading.Id,
			LoadingPointName = loading.DisplayName,
			UnloadingPointId = unloading.Id,
			UnloadingPointName = unloading.DisplayName,
			DistanceKm = distanceKm,
			BaseRatePerKm = baseRate,
			IsIllegal = entry.IsIllegal,
			HasFailurePenalty = hasFailurePenalty,
			FailurePenalty = penalty,
			HasTimeLimit = hasTimeLimit,
			DeliveryTimeLimitSeconds = deliveryLimitSeconds,
			CargoRewardMultiplier = entry.RewardMultiplier,
			SuccessMultiplier = successMultiplier,
			TimeLimitMultiplier = timeLimitMultiplier,
			QuietRouteMultiplier = quietRouteMultiplier,
			Payout = payout,
			ExpiresAtHost = (float)Time.Now + lifetime
		};
	}

	private static TruckJobMission CreateDebugFixedMissionHost()
	{
		var entry = TruckCargoCatalog.All.First( x => x.Id == DebugFixedCargoId );
		if ( !TruckJobPointCatalog.TryGetLoadingPoint( DebugFixedLoadingPointId, out var loading ) )
			throw new InvalidOperationException( $"Truck debug loading point is missing: {DebugFixedLoadingPointId}" );
		if ( !TruckJobPointCatalog.TryGetUnloadingPoint( DebugFixedUnloadingPointId, out var unloading ) )
			throw new InvalidOperationException( $"Truck debug unloading point is missing: {DebugFixedUnloadingPointId}" );

		var distanceKm = MathF.Round( (loading.Position - unloading.Position).Length * WorldUnitToKilometer, 1 );
		var deliveryLimitSeconds = RoundToNearestTen( distanceKm * DebugFixedDeliverySecondsPerKm );
		var baseDistanceValue = distanceKm * DebugFixedBaseRatePerKm;
		var timeLimitMultiplier = 1.2f;
		var payout = PickupBonus + RoundToNearestTen( baseDistanceValue
			* entry.RewardMultiplier
			* timeLimitMultiplier
			* BaseSpeedPayoutCoefficient );

		return new TruckJobMission
		{
			Id = Guid.NewGuid(),
			CargoId = entry.Id,
			CargoName = entry.Name,
			CargoIdent = entry.Ident,
			PropCount = 1,
			CargoSize = entry.Size,
			LoadingPointId = loading.Id,
			LoadingPointName = loading.DisplayName,
			UnloadingPointId = unloading.Id,
			UnloadingPointName = unloading.DisplayName,
			DistanceKm = distanceKm,
			BaseRatePerKm = DebugFixedBaseRatePerKm,
			IsIllegal = entry.IsIllegal,
			HasTimeLimit = true,
			DeliveryTimeLimitSeconds = deliveryLimitSeconds,
			CargoRewardMultiplier = entry.RewardMultiplier,
			TimeLimitMultiplier = timeLimitMultiplier,
			Payout = payout,
			ExpiresAtHost = (float)Time.Now + MissionMaxLifetimeSeconds
		};
	}

	private static int RoundToNearestTen( float value ) => Math.Max( 0, (int)(MathF.Round( value / 10f ) * 10f) );

	private void PushHostStateToSync()
	{
		MissionsJson = SerializeForSync( _hostMissions );
		ActiveJobsJson = SerializeActiveSessionsForSync();
		SyncHostClock();
		Revision++;
	}

	private static string SerializeForSync( List<TruckJobMission> source )
	{
		try
		{
			return JsonSerializer.Serialize( source );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to serialize missions" );
			return "[]";
		}
	}

	private static List<TruckJobMission> TryDeserialize( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) )
			return new List<TruckJobMission>();

		try
		{
			return JsonSerializer.Deserialize<List<TruckJobMission>>( json ) ?? new List<TruckJobMission>();
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to deserialize MissionsJson" );
			return new List<TruckJobMission>();
		}
	}

	private string SerializeActiveSessionsForSync()
	{
		try
		{
			var sessions = _hostActiveJobsByDriver
				.Select( pair => new TruckJobActiveSession( pair.Key, pair.Value.Mission, pair.Value.StartedAtHost ) )
				.ToList();
			return JsonSerializer.Serialize( sessions );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to serialize active truck sessions" );
			return "[]";
		}
	}

	private static List<TruckJobActiveSession> TryDeserializeActiveSessions( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) )
			return new List<TruckJobActiveSession>();

		try
		{
			return JsonSerializer.Deserialize<List<TruckJobActiveSession>>( json ) ?? new List<TruckJobActiveSession>();
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to deserialize ActiveJobsJson" );
			return new List<TruckJobActiveSession>();
		}
	}

	[Rpc.Host]
	public void ClaimMissionRpc( Guid missionId )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;
		if ( missionId == Guid.Empty )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		var pd = PlayerData.For( caller );
		if ( pd is not { IsValid: true } )
			return;
		if ( pd.JobTitle != GameManager.TruckDriverJobTitle )
			return;
		if ( _hostActiveJobsByDriver.ContainsKey( caller.Id ) )
			return;
		if ( _hostPendingCargoPreloadsByDriver.ContainsKey( caller.Id ) )
			return;

		var idx = _hostMissions.FindIndex( m => m is not null && m.Id == missionId );
		if ( idx < 0 )
			return;
		if ( !_hostClaimingMissionIds.Add( missionId ) )
			return;

		var mission = _hostMissions[idx];
		var preloadStarted = false;
		try
		{
			if ( !TruckJobPointCatalog.TryGetLoadingPoint( mission.LoadingPointId, out var loading ) )
			{
				caller.SendLog( LogLevel.Warn, "truck job: loading point not found." );
				return;
			}

			var kamaz = FindOwnedKamaz( caller );
			if ( !kamaz.IsValid() || !ObjectBoundsIntersectCylinder( kamaz, loading.Position, LoadingZoneRadius, LoadingZoneHalfHeight ) )
			{
				caller.SendLog( LogLevel.Warn, "truck job: park your KamAZ inside this loading point." );
				return;
			}

			var requestId = Guid.NewGuid();
			_hostPendingCargoPreloadsByDriver[caller.Id] = new PendingCargoPreload
			{
				MissionId = missionId,
				RequestId = requestId,
				StartedAtHost = (float)Time.Now
			};
			preloadStarted = true;

			using ( Rpc.FilterInclude( caller ) )
			{
				PreloadCargoForMissionClient( requestId, mission.Id, mission.CargoIdent, mission.CargoName );
			}
		}
		catch
		{
			_hostPendingCargoPreloadsByDriver.Remove( caller.Id );
			_hostClaimingMissionIds.Remove( missionId );
			throw;
		}
		finally
		{
			if ( !preloadStarted )
				_hostClaimingMissionIds.Remove( missionId );
		}
	}

	[Rpc.Host]
	public async void FinishCargoPreloadRpc( Guid requestId, Guid missionId, bool success )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		if ( !_hostPendingCargoPreloadsByDriver.TryGetValue( caller.Id, out var pending ) )
			return;
		if ( pending.RequestId != requestId || pending.MissionId != missionId )
			return;

		_hostPendingCargoPreloadsByDriver.Remove( caller.Id );

		try
		{
			if ( !success )
			{
				caller.SendLog( LogLevel.Warn, "truck job: cargo could not be loaded." );
				EndCargoPreloadForClient( caller, "Cargo could not be loaded." );
				return;
			}

			await CompletePreloadedCargoClaimHost( caller, missionId );
		}
		finally
		{
			_hostClaimingMissionIds.Remove( missionId );
		}
	}

	private async Task CompletePreloadedCargoClaimHost( Connection caller, Guid missionId )
	{
		var pd = PlayerData.For( caller );
		if ( pd is not { IsValid: true } || pd.JobTitle != GameManager.TruckDriverJobTitle )
		{
			EndCargoPreloadForClient( caller, "Truck job is no longer available." );
			return;
		}
		if ( _hostActiveJobsByDriver.ContainsKey( caller.Id ) )
		{
			EndCargoPreloadForClient( caller );
			return;
		}

		var idx = _hostMissions.FindIndex( m => m is not null && m.Id == missionId );
		if ( idx < 0 )
		{
			EndCargoPreloadForClient( caller, "This contract is no longer available." );
			return;
		}

		var mission = _hostMissions[idx];
		if ( !TruckJobPointCatalog.TryGetLoadingPoint( mission.LoadingPointId, out var loading ) )
		{
			caller.SendLog( LogLevel.Warn, "truck job: loading point not found." );
			EndCargoPreloadForClient( caller, "Loading point not found." );
			return;
		}

		var kamaz = FindOwnedKamaz( caller );
		if ( !kamaz.IsValid() || !ObjectBoundsIntersectCylinder( kamaz, loading.Position, LoadingZoneRadius, LoadingZoneHalfHeight ) )
		{
			caller.SendLog( LogLevel.Warn, "truck job: park your KamAZ inside this loading point." );
			EndCargoPreloadForClient( caller, "Park your KamAZ inside the loading point." );
			return;
		}

		var cargo = await GameManager.SpawnTruckMissionCargoForHost( caller, kamaz, mission );
		if ( cargo.Count <= 0 )
		{
			caller.SendLog( LogLevel.Warn, "truck job: cargo could not be spawned." );
			EndCargoPreloadForClient( caller, "Cargo could not be spawned." );
			return;
		}

		var removeIdx = _hostMissions.FindIndex( m => m is not null && m.Id == missionId );
		if ( removeIdx < 0 )
		{
			CleanupCargo( cargo );
			caller.SendLog( LogLevel.Warn, "truck job: this contract is no longer available." );
			EndCargoPreloadForClient( caller, "This contract is no longer available." );
			return;
		}

		RestoreTruckHealthForCargoLoad( kamaz );

		_hostMissions.RemoveAt( removeIdx );

		var active = new ActiveTruckJob
		{
			SessionId = Guid.NewGuid(),
			Driver = caller,
			Mission = mission,
			Kamaz = kamaz,
			Cargo = cargo,
			StartedAtHost = (float)Time.Now
		};
		_hostActiveJobsByDriver[caller.Id] = active;

		EnsureFilledHost();
		PushHostStateToSync();

		using ( Rpc.FilterInclude( caller ) )
		{
			BeginActiveMissionClient( SerializeMission( mission ), active.StartedAtHost );
		}
	}

	[Rpc.Broadcast]
	private static async void PreloadCargoForMissionClient( Guid requestId, Guid missionId, string cargoIdent, string cargoName )
	{
		if ( Application.IsDedicatedServer )
			return;

		Sandbox.UI.TruckCargoLoadingHud.Begin( cargoName );

		var success = false;
		try
		{
			success = await TryPreloadCargoModelClient( cargoIdent );
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"TruckJobBoard: failed to preload cargo '{cargoIdent}'" );
		}

		var board = Instance;
		if ( !board.IsValid() )
		{
			Sandbox.UI.TruckCargoLoadingHud.End( "Cargo board is unavailable." );
			return;
		}

		if ( success )
			Sandbox.UI.TruckCargoLoadingHud.WaitForServer( cargoName );
		else
			Sandbox.UI.TruckCargoLoadingHud.End( "Cargo could not be loaded." );

		board.FinishCargoPreloadRpc( requestId, missionId, success );
	}

	private static async Task<bool> TryPreloadCargoModelClient( string cargoIdent )
	{
		if ( string.IsNullOrWhiteSpace( cargoIdent ) )
			return false;

		var model = cargoIdent.EndsWith( ".vmdl", StringComparison.OrdinalIgnoreCase )
			? await ResourceLibrary.LoadAsync<Model>( cargoIdent )
			: await Cloud.Load<Model>( cargoIdent );

		return model is not null && !model.IsError;
	}

	private static void EndCargoPreloadForClient( Connection target, string message = "" )
	{
		if ( target is null )
			return;

		using ( Rpc.FilterInclude( target ) )
		{
			EndCargoPreloadClient( message );
		}
	}

	[Rpc.Broadcast]
	private static void EndCargoPreloadClient( string message )
	{
		if ( Application.IsDedicatedServer )
			return;

		Sandbox.UI.TruckCargoLoadingHud.End( message );
	}

	[Rpc.Host]
	public void CancelActiveMissionRpc()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		FailActiveJobHost( caller.Id, "Cancelled" );
	}

	private void UpdatePendingCargoPreloadsHost()
	{
		var now = (float)Time.Now;
		foreach ( var driverId in _hostPendingCargoPreloadsByDriver.Keys.ToArray() )
		{
			if ( !_hostPendingCargoPreloadsByDriver.TryGetValue( driverId, out var pending ) )
				continue;
			if ( now - pending.StartedAtHost < CargoPreloadTimeoutSeconds )
				continue;

			_hostPendingCargoPreloadsByDriver.Remove( driverId );
			_hostClaimingMissionIds.Remove( pending.MissionId );

			var driver = Connection.All.FirstOrDefault( c => c.Id == driverId );
			EndCargoPreloadForClient( driver, "Cargo loading timed out." );
		}
	}

	private void UpdateActiveJobsHost()
	{
		foreach ( var driverId in _hostActiveJobsByDriver.Keys.ToArray() )
		{
			if ( !_hostActiveJobsByDriver.TryGetValue( driverId, out var job ) )
				continue;

			if ( ShouldFailActiveJobHost( job, out var reason ) )
			{
				FailActiveJobHost( driverId, reason );
				continue;
			}

			SampleJobSpeed( job );

			if ( TryCompleteActiveJobHost( driverId, job ) )
				continue;
		}
	}

	private static void SampleJobSpeed( ActiveTruckJob job )
	{
		var car = job.Kamaz.IsValid()
			? job.Kamaz.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndDescendants )
			: null;

		if ( !car.IsValid() || car.Controller is not { IsValid: true } controller )
			return;

		job.SpeedKmhSum += controller.TotalSpeed * InchPerSecondToKmh;
		job.SpeedSampleCount++;
	}

	private static bool ShouldFailActiveJobHost( ActiveTruckJob job, out string reason )
	{
		reason = "";

		if ( job.Driver is null )
		{
			reason = "Driver left";
			return true;
		}

		var player = Player.FindForConnection( job.Driver );
		if ( !player.IsValid() || player.Health <= 0 )
		{
			reason = "Driver died";
			return true;
		}

		if ( !job.Kamaz.IsValid() )
		{
			reason = "Truck destroyed";
			return true;
		}

		var car = job.Kamaz.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndDescendants );
		if ( car.IsValid() && car.Health <= 0f )
		{
			reason = "Truck destroyed";
			return true;
		}

		if ( CountValidCargo( job ) <= 0 )
		{
			reason = "Cargo destroyed";
			return true;
		}

		if ( job.Mission.HasTimeLimit && (float)Time.Now - job.StartedAtHost > job.Mission.DeliveryTimeLimitSeconds )
		{
			reason = "Time expired";
			return true;
		}

		return false;
	}

	private bool TryCompleteActiveJobHost( Guid driverId, ActiveTruckJob job )
	{
		if ( !TruckJobPointCatalog.TryGetUnloadingPoint( job.Mission.UnloadingPointId, out var unloading ) )
			return false;

		if ( !IsObjectInCylinder( job.Kamaz.WorldPosition, unloading.Position, UnloadingZoneRadius, UnloadingZoneHalfHeight ) )
			return false;

		if ( !IsTruckStopped( job.Kamaz ) )
			return false;

		var delivered = CountCargoInZone( job, unloading.Position );
		if ( delivered <= 0 )
			return false;

		CompleteActiveJobHost( driverId, job, delivered );
		return true;
	}

	private void CompleteActiveJobHost( Guid driverId, ActiveTruckJob job, int delivered )
	{
		_hostActiveJobsByDriver.Remove( driverId );
		PushHostStateToSync();

		var initial = Math.Max( 1, job.Cargo.Count );
		var deliveredFraction = Math.Clamp( delivered / (float)initial, 0f, 1f );
		var elapsedSeconds = MathF.Max( 1f, (float)Time.Now - job.StartedAtHost );
		var secondsPerKm = elapsedSeconds / MathF.Max( 0.1f, job.Mission.DistanceKm );
		var speedCoefficient = GetTruckSpeedCoefficient( secondsPerKm );
		var baseDistanceValue = job.Mission.DistanceKm * job.Mission.BaseRatePerKm;
		var beforeCargoLoss = PickupBonus + baseDistanceValue
			* job.Mission.CargoRewardMultiplier
			* job.Mission.QuietRouteMultiplier
			* job.Mission.SuccessMultiplier
			* job.Mission.TimeLimitMultiplier
			* speedCoefficient;
		var payout = Math.Max( 0L, (long)Math.Round( beforeCargoLoss * deliveredFraction, MidpointRounding.AwayFromZero ) );
		var averageSpeedKmh = job.SpeedSampleCount > 0 ? job.SpeedKmhSum / job.SpeedSampleCount : 0f;

		var driverData = PlayerData.For( job.Driver );
		if ( driverData.IsValid() && payout > 0 )
		{
			EconomyService.AwardMoney(
				driverData,
				$"truck:job:{job.SessionId:N}",
				payout,
				"truck_job",
				new Dictionary<string, object>
				{
					["missionId"] = job.Mission.Id.ToString( "N" ),
					["cargoId"] = job.Mission.CargoId,
					["delivered"] = delivered,
					["initial"] = initial,
					["distanceKm"] = job.Mission.DistanceKm,
					["speedCoefficient"] = speedCoefficient
				} );
		}
		if ( driverData.IsValid() && SteamIdRules.IsUsableSteam64Id( driverData.SteamId ) )
			_ = PlayerVehicleCloudSync.PushTruckerStatsAsync( driverData.SteamId, true, delivered, payout );

		Sandbox.UI.TruckJobSummaryHud.ShowForDriver(
			job.Driver,
			true,
			job.Mission.CargoName,
			delivered,
			initial,
			job.Mission.DistanceKm,
			elapsedSeconds,
			averageSpeedKmh,
			speedCoefficient,
			deliveredFraction,
			PickupBonus,
			beforeCargoLoss,
			payout,
			"" );

		SendFinishActiveMissionClient( job.Driver );
		CleanupCargo( job );
	}

	private void FailActiveJobHost( Guid driverId, string reason )
	{
		if ( !_hostActiveJobsByDriver.Remove( driverId, out var job ) )
			return;
		PushHostStateToSync();

		var penalty = job.Mission.HasFailurePenalty ? job.Mission.FailurePenalty : 0L;
		var driverData = PlayerData.For( job.Driver );
		if ( driverData.IsValid() && penalty > 0 )
		{
			EconomyService.AwardMoney(
				driverData,
				$"truck:fail:{job.SessionId:N}",
				-penalty,
				"truck_job_failed",
				new Dictionary<string, object>
				{
					["missionId"] = job.Mission.Id.ToString( "N" ),
					["cargoId"] = job.Mission.CargoId,
					["reason"] = reason
				} );
		}
		if ( driverData.IsValid() && SteamIdRules.IsUsableSteam64Id( driverData.SteamId ) )
			_ = PlayerVehicleCloudSync.PushTruckerStatsAsync( driverData.SteamId, false, 0, 0 );

		Sandbox.UI.TruckJobSummaryHud.ShowForDriver(
			job.Driver,
			false,
			job.Mission.CargoName,
			CountValidCargo( job ),
			Math.Max( 1, job.Cargo.Count ),
			job.Mission.DistanceKm,
			MathF.Max( 0f, (float)Time.Now - job.StartedAtHost ),
			job.SpeedSampleCount > 0 ? job.SpeedKmhSum / job.SpeedSampleCount : 0f,
			1f,
			0f,
			PickupBonus,
			0f,
			-penalty,
			reason );

		SendFinishActiveMissionClient( job.Driver );
		CleanupCargo( job );
	}

	private static float GetTruckSpeedCoefficient( float secondsPerKm )
	{
		if ( secondsPerKm <= 30f )
			return 1.5f;
		if ( secondsPerKm >= 180f )
			return 0.5f;
		if ( secondsPerKm <= 90f )
			return 1f + (90f - secondsPerKm) / 60f * 0.5f;

		return 1f - (secondsPerKm - 90f) / 90f * 0.5f;
	}

	private static int CountValidCargo( ActiveTruckJob job )
	{
		return job.Cargo.Count( cargo => cargo.IsValid() );
	}

	private static int CountCargoInZone( ActiveTruckJob job, Vector3 center )
	{
		return job.Cargo.Count( cargo => cargo.IsValid() && IsObjectInCylinder( cargo.WorldPosition, center, UnloadingCargoRadius, UnloadingZoneHalfHeight ) );
	}

	private static bool IsObjectInCylinder( Vector3 position, Vector3 center, float radius, float halfHeight )
	{
		var dx = position.x - center.x;
		var dy = position.y - center.y;
		if ( dx * dx + dy * dy > radius * radius )
			return false;

		return MathF.Abs( position.z - center.z ) <= halfHeight;
	}

	private static bool ObjectBoundsIntersectCylinder( GameObject go, Vector3 center, float radius, float halfHeight )
	{
		if ( !go.IsValid() )
			return false;

		var bounds = go.GetBounds();
		if ( bounds.Maxs.z < center.z - halfHeight || bounds.Mins.z > center.z + halfHeight )
			return false;

		var qx = Math.Clamp( center.x, bounds.Mins.x, bounds.Maxs.x );
		var qy = Math.Clamp( center.y, bounds.Mins.y, bounds.Maxs.y );
		var ex = center.x - qx;
		var ey = center.y - qy;
		return ex * ex + ey * ey <= radius * radius;
	}

	private static bool IsTruckStopped( GameObject kamaz )
	{
		var car = kamaz.IsValid()
			? kamaz.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndDescendants )
			: null;

		return car.IsValid()
			&& car.Controller is { IsValid: true } controller
			&& controller.TotalSpeed <= 8f / 3.6f * 39.3701f;
	}

	private static void RestoreTruckHealthForCargoLoad( GameObject kamaz )
	{
		var car = kamaz.IsValid()
			? kamaz.Components.Get<VeloxNeoCar>( FindMode.EverythingInSelfAndDescendants )
			: null;

		if ( car.IsValid() )
			car.RestoreFullHealth();
	}

	private static void CleanupCargo( ActiveTruckJob job )
	{
		CleanupCargo( job.Cargo );
	}

	private static void CleanupCargo( IEnumerable<GameObject> cargoObjects )
	{
		foreach ( var cargo in cargoObjects )
		{
			if ( cargo.IsValid() )
				cargo.Destroy();
		}
	}

	private static GameObject FindOwnedKamaz( Connection owner )
	{
		foreach ( var scene in Sandbox.Scene.All )
		{
			if ( scene is null || !scene.IsValid )
				continue;

			foreach ( var vehicle in scene.GetAllComponents<VeloxNeoVehicle>() )
			{
				if ( !vehicle.IsValid() )
					continue;

				var go = vehicle.GameObject;
				var root = go.IsValid() ? go.Root : null;
				if ( !go.IsValid() || !root.IsValid() )
					continue;

				if ( !string.Equals( VehicleCloudId.Resolve( root ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase )
				     && !string.Equals( VehicleCloudId.Resolve( go ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase ) )
					continue;

				if ( root.Network.Active && root.Network.Owner == owner )
					return root;
				if ( go.Network.Active && go.Network.Owner == owner )
					return root;

				var ownable = root.Components.Get<Ownable>( FindMode.EverythingInSelf );
				if ( ownable.IsValid() && ownable.Owner == owner )
					return root;

				ownable = go.Components.Get<Ownable>( FindMode.EverythingInSelf );
				if ( ownable.IsValid() && ownable.Owner == owner )
					return root;
			}
		}

		return null;
	}

	private static string SerializeMission( TruckJobMission mission )
	{
		try
		{
			return JsonSerializer.Serialize( mission );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to serialize active mission" );
			return "";
		}
	}

	[Rpc.Broadcast]
	private static void BeginActiveMissionClient( string missionJson, float startedAtHost )
	{
		if ( Application.IsDedicatedServer )
			return;

		Sandbox.UI.TruckCargoLoadingHud.End();

		var mission = TryDeserializeMission( missionJson );
		if ( mission is not null )
			TruckJobSession.BeginLocal( mission, startedAtHost );
	}

	private static void SendFinishActiveMissionClient( Connection target )
	{
		if ( target is null )
			return;

		using ( Rpc.FilterInclude( target ) )
		{
			FinishActiveMissionClient();
		}
	}

	[Rpc.Broadcast]
	private static void FinishActiveMissionClient()
	{
		if ( Application.IsDedicatedServer )
			return;

		TruckJobSession.Cancel();
	}

	private static TruckJobMission TryDeserializeMission( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) )
			return null;

		try
		{
			return JsonSerializer.Deserialize<TruckJobMission>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to deserialize active mission" );
			return null;
		}
	}

	private sealed class ActiveTruckJob
	{
		public Guid SessionId { get; init; }
		public Connection Driver { get; init; }
		public TruckJobMission Mission { get; init; }
		public GameObject Kamaz { get; init; }
		public List<GameObject> Cargo { get; init; } = new();
		public float StartedAtHost { get; init; }
		public float SpeedKmhSum { get; set; }
		public int SpeedSampleCount { get; set; }
	}
}

public sealed record TruckJobActiveSession( Guid DriverId, TruckJobMission Mission, float StartedAtHost );
