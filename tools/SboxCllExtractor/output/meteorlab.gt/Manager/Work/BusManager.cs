using Sandbox.Driving;
using System.Collections;
using System.Threading;

namespace Sandbox;

public sealed partial class BusManager : GameObjectSystem, Component.INetworkListener, ITeleportListener, IRaceListener
{
	public enum WorkState
	{
		Idle = 0,
		OnRoute = 1,
		AtStop = 2,
		BetweenStops = 3,
		WaitingAtStop = 4,
		ApproachingStop = 5,
	}

	private class WorkProgress
	{
		public Guid PlayerId { get; init; }
		public ulong Earned { get; private set; } = 0;
		public WorkState State { get; set; } = WorkState.Idle;
		public BusRoute CurrentRoute { get; set; }
		public int CurrentStopIndex { get; set; } = 0;
		public BusStop CurrentStop { get; set; }
		public BusStop NextStop { get; set; }
		public TimeSince StartTime { get; set; }
		public TimeSince ArrivalTime { get; set; }
		public TimeSince DepartureTime { get; set; }
		public TimeSince WaitTimer { get; set; } = 0;
		public float RouteProgress { get; set; } = 0f;
		public bool IsAtStop { get; set; } = false;
		public bool HasStopped { get; set; } = false;
		public List<BusStop> CompletedStops { get; set; } = new();
		public CancellationTokenSource cancellationTokenSource { get; set; }
		public GameObject BusObject { get; set; }
		public Transform StopTransform { get; set; }
		public bool BusInStop { get; set; }
		public List<GameObject> CurrentPassengers { get; set; } = new();
		public void Earn( ulong cash )
		{
			Earned += cash;
		}

		public void Reset()
		{
			State = WorkState.Idle;
			CurrentRoute = null;
			CurrentStop = null;
			NextStop = null;
			CurrentStopIndex = 0;
			RouteProgress = 0f;
			IsAtStop = false;
			HasStopped = false;
			CompletedStops.Clear();
			DestroyBus();
		}

		public void DestroyBus()
		{
			if ( BusObject.IsValid() )
			{
				BusObject.Destroy();
				BusObject = null;
			}
		}

		public override string ToString()
		{
			return $"{Connection.Find( PlayerId )} Earned: {Earned} Stops: {CompletedStops.Count}";
		}
	}

	public static bool IsWorking => Progress is not null;
	private static readonly Dictionary<Guid, WorkProgress> PlayerWork = [];
	private static List<BusStop> BusStops;
	private static List<BusRoute> BusRoutes;

	private const float BaseFarePerStop = 10.0f;
	private const float OnTimeBonus = 5.0f;
	private const float LatePenalty = 3.0f;

	// Штрафы
	private const float StopMinTime = 3f; // секунд
	private const float StopMaxTime = 3f; // секунд
	private const float StopSpeedThreshold = 5f; // Максимальная скорость для регистрации остановки (км/ч)
												 //#endif

	public BusManager( Scene scene ) : base( scene )
	{
		PlayerWork.Clear();
		Progress = null;
		//#if SERVER
		Listen( Stage.SceneLoaded, 100, FindStopsAndRoutes, "FindStopsAndRoutes" );
		Listen( Stage.FinishFixedUpdate, 0, Update, "Update" );
		//#endif
	}

	private void FindStopsAndRoutes()
	{
		BusStops = Scene.Components.GetAll<BusStop>( FindMode.EverythingInSelfAndDescendants ).ToList();
		BusRoutes = Scene.Components.GetAll<BusRoute>( FindMode.EverythingInSelfAndDescendants ).ToList();

		foreach ( var stop in BusStops )
		{
			stop.GameObject.Enabled = false;
		}

		Log.Info( $"[Bus] Found {BusStops.Count} stops and {BusRoutes.Count} routes" );
	}

	public class ClientWorkProgress
	{
		public ulong Earned { get; init; } = 0;
		public WorkState State { get; init; } = WorkState.Idle;
		public BusStop CurrentStop { get; init; }
		public BusStop NextStop { get; init; }
		public int CurrentStopIndex { get; init; }
		public int TotalStops { get; init; }
		public TimeSince StartTime { get; init; }
		public TimeSince ArrivalTime { get; init; }
		public TimeSince DepartureTime { get; init; }
		public TimeSince WaitTimer { get; init; }
		public uint Penalties { get; init; } = 0;
		public int PassengersOnBoard { get; init; }
		public int MaxPassengers { get; init; }
		public float RouteProgress { get; init; }
		public bool HasStopped { get; init; }
		public float CurrentSpeed { get; init; }
	}

	public static ClientWorkProgress Progress { get; private set; }

	//[Rpc.Broadcast( NetFlags.HostOnly )]
	private static void ClientWorkUpdate( ClientWorkProgress work )
	{
		Progress = work;
	}

	bool ITeleportListener.CanTeleport( Package package, ref string reason )
	{
		if ( Progress is not null )
		{
			reason = "You are driving a bus route!";
			return false;
		}
		return true;
	}

	bool IRaceListener.CanRace( RaceTrack race, ref string reason )
	{
		if ( Progress is not null )
		{
			reason = "You are driving a bus route!";
			return false;
		}
		return true;
	}

	void Component.INetworkListener.OnDisconnected( Connection channel )
	{
		if ( !PlayerWork.TryGetValue( channel.Id, out var work ) )
			return;
		work.DestroyBus();
	}

	private static GameObject BusPrefab => GameObject.GetPrefab( "cars/bc_211_ma/bc_211_ma.prefab" );

	private static GameObject SpawnBus( WorkProgress work, BusRoute route )
	{
		if ( BusPrefab is null )
		{
			Log.Error( "Bus prefab not found!" );
			return null;
		}

		var bus = BusPrefab.Clone();
		bus.WorldTransform = Game.Random.FromList( route.BusSpawnPoints ).WorldTransform.Add( Vector3.Down * BusPrefab.GetLocalBounds().Mins, false ).WithScale( 1 );

		var car = bus.Components.Get<Car>();
		if ( !car.IsValid() )
		{
			bus.Destroy();
			return null;
		}

		car.OnLeave += ( seat, controller ) => OnLeave( work );
		car.OnEnter += ( seat, controller ) => OnEnter( work );
		bus.Tags.Add( "vehicle" );
		bus.Network.SetOwnerTransfer( OwnerTransfer.Fixed );
		bus.Network.SetOrphanedMode( NetworkOrphaned.Destroy );
		bus.NetworkSpawn( Connection.Find( work.PlayerId ) );
		//bus.Network.AlwaysTransmit = false;
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			Sit( car.Seats[0] );
		return bus;
	}

	//[Rpc.Broadcast( NetFlags.HostOnly )]
	private static void Sit( Seat seat )
	{
		seat.Press( new() { Source = Player.Local.Controller } );
	}

	private static void OnLeave( WorkProgress work )
	{
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			Notification.BroadcastSound( "Bus Leaved", "After 5 seconds, the bus will be removed" );
		work.cancellationTokenSource?.Cancel();
		work.cancellationTokenSource = new();
		work.BusObject?.GetComponent<Car>()?.Invoke( 5, () =>
		{
			if ( work.BusObject.IsValid() )
			{
				work.DestroyBus();
				FinishWork( work.PlayerId );
			}
		}, work.cancellationTokenSource.Token );
	}

	private static void OnEnter( WorkProgress work )
	{
		work.cancellationTokenSource?.Cancel();
	}


	//[Rpc.Host]
	public static void StartWork()
	{
		var caller = Connection.Local; // Rpc.Caller;
		var callerId = Connection.Local.Id; // Rpc.CallerId;

		//Assert.False( PlayerWork.ContainsKey( callerId ), $"WTF BRO?? {caller.SteamId} cheater!!!" );
		var player = Player.For( caller );
		var data = player.Data;

		if ( !data.IsValid() || !player.IsValid() )
			return;

		if ( BusRoutes.Count == 0 )
		{
			using ( Rpc.FilterInclude( caller ) )
				Notification.BroadcastSound( "No Routes Available", "There are no bus routes available at this time" );
			return;
		}

		var route = Game.Random.FromList( BusRoutes );
		var firstStop = route.Stops.FirstOrDefault();

		if ( firstStop == null )
		{
			using ( Rpc.FilterInclude( caller ) )
				Notification.BroadcastSound( "Invalid Route", "This route has no stops" );
			return;
		}

		var workProgress = new WorkProgress
		{
			PlayerId = callerId,
			StartTime = 0,
			CurrentRoute = route,
			CurrentStopIndex = 0,
			CurrentStop = firstStop,
		};

		workProgress.BusObject = SpawnBus( workProgress, route );

		if ( route.Stops.Count > 1 )
		{
			workProgress.NextStop = route.Stops[1];
			workProgress.State = WorkState.BetweenStops;
		}
		else
		{
			workProgress.NextStop = null;
			workProgress.State = WorkState.OnRoute;
		}
		Player.IsWorking = true;
		PlayerWork[callerId] = workProgress;
		using ( Rpc.FilterInclude( caller ) )
			firstStop.EnableMapPoint();
		WorkUpdate( PlayerWork[callerId] );

		using ( Rpc.FilterInclude( caller ) )
			Notification.BroadcastSound( "Bus Route Started", $"Route: {route.RouteName}" );

		Log.Info( $"[Bus] {caller} Start Work on route {route.RouteName}" );
	}



	//[Rpc.Host]

	public static void FinishWork() => FinishWork( Connection.Local /* Rpc.Caller */ );
	public static void FinishWork( Guid id ) => FinishWork( Connection.Find( id ) );

	public static void FinishWork( Connection caller )
	{
		var callerId = caller.Id;
		PlayerWork.TryGetValue( callerId, out var work );
		if ( work is null )
			return;

		//Assert.True( PlayerWork.TryGetValue( callerId, out var work ), $"WTF BRO?? {caller.SteamId} cheater!!!" );

		var data = PlayerData.For( caller );
		var player = Player.For( caller );

		if ( !data.IsValid() || !player.IsValid() )
			return;

		if ( data.IsValid() )
		{
			Log.Info( $"[Bus] {data.SteamId}({data.DisplayName}) Earned: ${work}" );

			data.WalletBalance += work.Earned;

			using ( Rpc.FilterInclude( caller ) )
			{
				Notification.BroadcastSound( "Route Ended", $"Total earnings: ${work.Earned}. Stops completed: {work.CompletedStops.Count}" );
				work.CurrentStop?.DisableMapPoint();
				work.NextStop?.DisableMapPoint();
				work.CurrentStop = null;
				work.NextStop = null;
			}

			RpcWorkStop( work );
		}

		work.DestroyBus();
		Player.IsWorking = false;
		PlayerWork.Remove( callerId );
		Log.Info( $"[Bus] {Connection.Find( work.PlayerId )} Finish Work {work}" );
	}

	private void Update()
	{
		foreach ( var kvp in PlayerWork )
		{
			var work = kvp.Value;
			var player = Player.For( kvp.Key );

			if ( !player.IsValid() )
			{
				PlayerWork.Remove( kvp.Key );
				continue;
			}

			var veh = player.CurrentVehicle;
			if ( !veh.IsValid() )
				continue;

			// Обновление скорости
			var CurrentSpeed = veh.Controller.TotalSpeed * 0.06858f; // Convert to km/h

			// Обновление прогресса маршрута
			if ( work.CurrentStop != null && work.NextStop != null )
			{
				var totalDistance = Vector3.DistanceBetween( work.CurrentStop.WorldPosition, work.NextStop.WorldPosition );
				var currentDistance = Vector3.DistanceBetween( veh.WorldPosition, work.CurrentStop.WorldPosition );
				work.RouteProgress = Math.Clamp( currentDistance / totalDistance, 0f, 1f );
			}

			if ( work.State == WorkState.ApproachingStop )
			{
				// Если автобус полностью остановился
				if ( CurrentSpeed <= StopSpeedThreshold )
				{
					work.State = WorkState.WaitingAtStop;
					work.HasStopped = true;
					work.WaitTimer = 0;

					using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
						Notification.BroadcastSound( "Bus Stopped", $"Please wait {StopMinTime} seconds" );

					WorkUpdate( work );
				}
				// Если автобус выехал из зоны остановки
				else if ( !work.IsAtStop )
				{
					work.State = WorkState.BetweenStops;
					work.HasStopped = false;

					using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
						Notification.BroadcastSound( "Stop Missed", "You left the stop area!" );

					WorkUpdate( work );
				}
			}

			// Проверка полной остановки на остановке
			if ( work.State == WorkState.WaitingAtStop )
			{
				// Если автобус снова начал движение до завершения ожидания
				if ( CurrentSpeed > StopSpeedThreshold )
				{
					work.HasStopped = false;
					work.WaitTimer = 0;

					// В зависимости от того, находится ли еще в зоне остановки
					work.State = work.IsAtStop ? WorkState.ApproachingStop : WorkState.BetweenStops;

					WorkUpdate( work );
				}
				// Если скорость ниже порога и автобус еще не был зафиксирован как остановившийся
				else if ( CurrentSpeed <= StopSpeedThreshold && !work.HasStopped )
				{
					work.HasStopped = true;
					work.WaitTimer = 0;

					using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
						Notification.BroadcastSound( "Bus Stopped", $"Please wait {StopMinTime} seconds" );

					WorkUpdate( work );
				}
				// Если автобус остановился и идет отсчет времени
				else if ( work.HasStopped )
				{

					// Если ожидание завершено
					if ( work.WaitTimer > StopMinTime )
					{
						work.State = WorkState.AtStop;
						work.DepartureTime = 0;
						WorkUpdate( work );
					}
				}
			}

			// Автоматическое отправление со остановки
			if ( work.State == WorkState.AtStop && work.DepartureTime > StopMaxTime )
			{
				DepartFromStop( work );
			}

		}
	}


	private static IEnumerator AnimatePassengerExchange( WorkProgress work, int exiting, int entering )
	{
		// Анимация выхода пассажиров
		for ( int i = 0; i < exiting && i < work.CurrentPassengers.Count; i++ )
		{
			var passenger = work.CurrentPassengers[i];
			// Анимация выхода
			yield return Task.Delay( 500 );
		}

		// Анимация входа пассажиров
		for ( int i = 0; i < entering; i++ )
		{
			// Создаем и анимируем вход пассажира
			yield return Task.Delay( 500 );
		}
	}

	private static GameObject GetPassanger()
	{
		var obj = GameObject.GetPrefab( "work/generic/random_passanger.prefab" );
		if ( obj == null )
		{
			Log.Error( "Passenger prefab not found!" );
			return null;
		}

		var passenger = obj.Clone();
		var dresser = passenger.Components.Get<Dresser>();
		if ( dresser != null )
		{
			dresser.Randomize();
			_ = dresser.Apply();
		}

		return passenger;
	}

	private static void ArriveAtStop( WorkProgress work )
	{
		// Уже на остановке - выходим
		if ( work.State == WorkState.AtStop || work.State == WorkState.WaitingAtStop || work.State == WorkState.ApproachingStop )
			return;

		work.State = WorkState.WaitingAtStop;
		work.HasStopped = true;
		work.WaitTimer = 0;
		work.StopTransform = work.BusObject.WorldTransform;

		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			Notification.BroadcastSound( "At Stop", $"Stop and wait {StopMinTime} seconds" );
		}
		WorkUpdate( work );
	}

	[Rpc.Host]
	public static void DepartFromStop()
	{
		//#if SERVER
		var callerId = Rpc.CallerId;

		if ( !PlayerWork.TryGetValue( callerId, out var work ) )
			return;

		if ( work.State != WorkState.AtStop )
			return;

		DepartFromStop( work );
		//#endif
	}
	private static void DepartFromStop( WorkProgress work )
	{
		// Проверяем, что автобус действительно находится в состоянии AtStop
		if ( work.State != WorkState.AtStop )
			return;

		if ( work.DepartureTime < StopMinTime )
		{
			using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
				Notification.BroadcastSound( "Wait for Passengers", $"Please wait at least {StopMinTime} seconds" );
			return;
		}

		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			work.CurrentStop?.DisableMapPoint();

		// Расчет дохода за остановку
		var fare = CalculateStopFare( work );
		work.Earn( fare );

		work.CompletedStops.Add( work.CurrentStop );
		work.CurrentStopIndex++;

		// Переход к следующей остановке
		var route = work.CurrentRoute;
		if ( work.CurrentStopIndex < route.Stops.Count )
		{
			work.CurrentStop = route.Stops[work.CurrentStopIndex];
			work.NextStop = work.CurrentStopIndex + 1 < route.Stops.Count
				? route.Stops[work.CurrentStopIndex + 1]
				: null;

			// Включаем карту для новой текущей остановки

			using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
				work.CurrentStop?.EnableMapPoint();
		}
		else
		{
			// Конец маршрута
			CompleteRoute( work );
			return;
		}

		work.State = WorkState.BetweenStops;
		work.HasStopped = false;
		work.DepartureTime = 0;

		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			Notification.BroadcastSound( "Departing", $"Heading to next stop" );
		}
		WorkUpdate( work );
	}

	private static void CompleteRoute( WorkProgress work )
	{
		var totalEarnings = CalculateRouteCompletionBonus( work );
		work.Earn( totalEarnings );

		// Отключаем все карты остановок
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			work.CurrentStop?.DisableMapPoint();
			work.NextStop?.DisableMapPoint();
		}

		// Завершаем работу
		FinishWork( work.PlayerId );
	}

	private static void WorkUpdate( WorkProgress work )
	{
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			ClientWorkUpdate( new()
			{
				Earned = work.Earned,
				State = work.State,
				CurrentStop = work.CurrentStop,
				NextStop = work.NextStop,
				CurrentStopIndex = work.CurrentStopIndex,
				TotalStops = work.CurrentRoute?.Stops.Count ?? 0,
				StartTime = work.StartTime,
				ArrivalTime = work.ArrivalTime,
				DepartureTime = work.DepartureTime,
				WaitTimer = work.WaitTimer,
				RouteProgress = work.RouteProgress,
				HasStopped = work.HasStopped
			} );
	}

	private static void RpcWorkStop( WorkProgress work )
	{
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			ClientWorkUpdate( null );
	}

	private static ulong CalculateStopFare( WorkProgress work )
	{
		if ( work.CurrentStop == null )
			return 0;

		var baseFare = BaseFarePerStop; // Convert to cents

		// Бонус за вовремя
		var timeAtStop = work.DepartureTime;
		var timeBonus = 0f;

		if ( timeAtStop >= StopMinTime && timeAtStop <= StopMinTime * 1.5f )
		{
			timeBonus = OnTimeBonus * 100;
		}
		else if ( timeAtStop > StopMinTime * 2f )
		{
			timeBonus = -LatePenalty * 100;
		}


		var totalFare = (ulong)Math.Max( baseFare + timeBonus, 100 );


		return totalFare;
	}

	private static ulong CalculateRouteCompletionBonus( WorkProgress work )
	{
		var completedStops = work.CompletedStops.Count;
		var routeStops = work.CurrentRoute.Stops.Count;
		var completionRatio = (float)completedStops / routeStops;

		var baseBonus = work.CurrentRoute.CompletionBonus;
		var completionBonus = baseBonus * completionRatio;

		return (ulong)completionBonus;
	}
	//#endif

	[Category( "Bus System" )]
	public sealed class BusStop : Component, Component.ITriggerListener
	{
		[Property] public string StopName { get; set; } = "Bus Stop";

		private GameObject MapPoint;

		//[Rpc.Broadcast]
		internal void EnableMapPoint()
		{
			GameObject.Enabled = true;
			if ( MapPoint.IsValid() )
				MapPoint.Destroy();

			MapPoint = new GameObject()
			{
				LocalPosition = Vector3.Up * 100,
				LocalRotation = Rotation.Identity,
				WorldScale = 1,
				Parent = GameObject
			};
			MapPoint.Flags = MapPoint.Flags.WithFlag( GameObjectFlags.NotNetworked, true );

			var icon = MapPoint.AddComponent<MinimapIcon>();
			icon.IconPath = "ui/icons/point.png";
			IMinimapIcon.Solo = icon;
		}

		//[Rpc.Broadcast]
		internal void DisableMapPoint()
		{
			GameObject.Enabled = false;
			MapPoint?.Destroy();
			MapPoint = null;
		}

		void ITriggerListener.OnTriggerEnter( GameObject other )
		{
			if ( other.IsProxy )
				return;

			if ( !other.Components.TryGet<Car>( out var veh ) )
				return;

			if ( !other.Components.TryGet<Rigidbody>( out var body ) )
				return;

			if ( veh.Driver is null )
				return;

			if ( !PlayerWork.TryGetValue( other.Network.OwnerId, out var work ) )
				return;

			// Проверяем, что это текущая остановка и автобус не на остановке
			if ( work.CurrentStop == this && work.State != WorkState.AtStop && work.State != WorkState.WaitingAtStop )
			{
				work.IsAtStop = true;

				var speed = veh.Controller.TotalSpeed * 0.06858f;
				if ( speed > StopSpeedThreshold )
				{
					using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
						Notification.BroadcastSound( "You entered the stop!", $"Please stop completely!" );
					work.State = WorkState.ApproachingStop;
					return;
				}

				ArriveAtStop( work );

				// Дополнительное оповещение
				using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
					Notification.BroadcastSound( "At Bus Stop", $"You have reached bus stop. Wait for {StopMinTime} seconds for passengers." );
			}
		}

		void ITriggerListener.OnTriggerExit( GameObject other )
		{
			if ( other.IsProxy )
				return;

			if ( !other.Components.TryGet<Car>( out var veh ) )
				return;

			if ( veh.Driver is null )
				return;

			if ( !PlayerWork.TryGetValue( other.Network.OwnerId, out var work ) )
				return;
			work.IsAtStop = false;

			if ( work.CurrentStop == this )
			{

				if ( work.State == WorkState.ApproachingStop || work.State == WorkState.WaitingAtStop )
				{
					work.HasStopped = false;
					work.WaitTimer = 0;
					work.State = WorkState.BetweenStops;

					using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
						Notification.BroadcastSound( "Stop Interrupted", "You left the stop before completing it!" );

					WorkUpdate( work );
				}
			}
		}

		protected override void DrawGizmos()
		{
			base.DrawGizmos();

			Gizmo.Draw.Color = Color.Green;

			Gizmo.Draw.Text( StopName, WorldTransform );
		}

		private static readonly Model PointModel = Model.Load( "models/generic/point.vmdl" );

		protected override void OnPreRender()
		{
			if ( Progress is null )
				return;

			if ( Progress.CurrentStop != this )
				return;

			Gizmo.Transform = WorldTransform.WithScale( new Vector3( 2, 2, 1 ) ).Add( Vector3.Down * 32, true );
			Gizmo.Draw.Model( PointModel );
		}
	}

	[Category( "Bus System" )]
	public sealed class BusRoute : Component
	{
		[Property] public string RouteName { get; set; } = "Route 101";
		[Property] public string RouteNumber { get; set; } = "101";
		[Property] public float BaseFare { get; set; } = 2.5f;
		[Property] public float CompletionBonus { get; set; } = 500f;
		[Property] public List<BusStop> Stops { get; set; } = new();
		[Property] internal List<GameObject> BusSpawnPoints { get; private set; }
		protected override void DrawGizmos()
		{
			base.DrawGizmos();

			var car = BusPrefab.GetComponent<Car>();
			Gizmo.Draw.Color = Gizmo.Draw.Color.WithAlphaMultiplied( 0.8f );
			foreach ( var item in BusSpawnPoints )
			{

				Gizmo.Draw.Model( car.BodyRenderer.Model, item.LocalTransform.Add( Vector3.Down * BusPrefab.GetLocalBounds().Mins, true ) );
			}

			if ( Stops.Count < 2 )
				return;

			Gizmo.Draw.IgnoreDepth = true;

			Gizmo.Draw.Color = Color.Blue;

			for ( int i = 0; i < Stops.Count - 1; i++ )
			{
				var current = Stops[i];
				var next = Stops[i + 1];

				if ( current != null && next != null )
				{
					Gizmo.Draw.Line( current.LocalPosition, next.LocalPosition );

					// Рисуем стрелки направления
					var direction = (next.LocalPosition - current.LocalPosition).Normal;
					var midPoint = (current.LocalPosition + next.LocalPosition) / 2;

					Gizmo.Draw.Arrow( midPoint, midPoint + direction * 50, 2000, 100 );
				}
			}

			// Подписи остановок
			Gizmo.Draw.Color = Color.Yellow;
			foreach ( var stop in Stops )
			{
				if ( stop != null )
				{
					Gizmo.Draw.Text( $"{RouteNumber}: {stop.StopName}", stop.LocalTransform );
				}
			}
		}
	}
}
