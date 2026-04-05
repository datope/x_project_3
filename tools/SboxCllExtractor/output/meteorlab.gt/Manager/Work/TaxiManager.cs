using Sandbox.Driving;
namespace Sandbox;

public sealed partial class TaxiManager : GameObjectSystem, Component.INetworkListener, ITeleportListener, IRaceListener
{
	public enum WorkState
	{
		Idle = 0,
		HasPassenger = 1,
		Delivering = 2,
	}

	//#if SERVER
	private class WorkProgress
	{
		public Guid PlayerId { get; init; }
		public ulong Earned { get; private set; } = 0;
		public WorkState State { get; set; } = WorkState.Idle;
		public PassengerPreset Passenger { get; set; }
		public TaxiPoint CurrentPickupPoint { get; set; }
		public TaxiPoint CurrentDestinationPoint { get; set; }
		public TimeSince StartTime { get; set; }
		public TimeSince PickupTime { get; set; }
		public TimeSince MinSpeedViolationTimer { get; set; } = 0;
		public TimeSince MaxSpeedViolationTimer { get; set; } = 0;
		public uint Penalties { get; set; } = 0;
		public float Distance { get; set; } = 0;
		public bool WasFastDelivery { get; set; } = false;
		public bool MinSpeedViolationActive { get; set; } = false;
		public bool MaxSpeedViolationActive { get; set; } = false;

		public void Earn( ulong cash )
		{
			Earned += cash;
		}

		public void AddPenalty()
		{
			Penalties++;
		}

		public void Reset()
		{
			State = WorkState.Idle;
			CurrentPickupPoint = null;
			CurrentDestinationPoint = null;
			WasFastDelivery = false;
			Penalties = 0;
			MinSpeedViolationTimer = 0;
			MaxSpeedViolationTimer = 0;
			MinSpeedViolationActive = false;
			MaxSpeedViolationActive = false;
			Passenger = null;
		}

		public override string ToString()
		{
			return $"{Connection.Find( PlayerId )} Earned: {Earned} Penalties: {Penalties}";
		}
	}

	private static Dictionary<Guid, WorkProgress> PlayerWork { get; } = [];
	private static List<TaxiPoint> TaxiPoints { get; set; }

	public const float BaseFare = 1.0f;
	public const float PerKmRate = 1.5f;
	public const float WaitingRate = 0.5f;

	// Штрафы
	public const float PenaltyPerViolation = 5f; // 50 за нарушение
												  //#endif

	public TaxiManager( Scene scene ) : base( scene )
	{
		//#if SERVER
		Listen( Stage.SceneLoaded, 100, FindPoints, "FindPoints" );
		Listen( Stage.FinishFixedUpdate, 0, Update, "Update" );
		//#endif
	}

	private void FindPoints()
	{
		TaxiPoints = Scene.Components.GetAll<TaxiPoint>( FindMode.EverythingInSelfAndDescendants ).ToList();

		foreach ( var item in TaxiPoints )
		{
			item.GameObject.Enabled = false;
		}
	}

	public class ClientWorkProgress
	{
		public ulong Earned { get; init; } = 0;
		public WorkState State { get; init; } = WorkState.Idle;
		public TaxiPoint CurrentDestinationPoint { get; init; }
		public TimeSince StartTime { get; init; }
		public TimeSince PickupTime { get; init; }
		public uint Penalties { get; init; } = 0;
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
			reason = "You are at work!";
			return false;
		}
		return true;
	}

	bool IRaceListener.CanRace( RaceTrack race, ref string reason )
	{
		if ( Progress is not null )
		{
			reason = "You are at work!";
			return false;
		}
		return true;
	}

	void Component.INetworkListener.OnDisconnected( Connection channel )
	{
		if ( !PlayerWork.TryGetValue( channel.Id, out var work ) )
			return;

		work.CurrentDestinationPoint?.DisableHuman();
		work.CurrentPickupPoint?.DisableHuman();

	}

	//[Rpc.Host]
	public static void StartWork()
	{
		//#if SERVER

		var caller = Connection.Local;// Rpc.Caller;
		var callerId = caller.Id;

		//Assert.False( PlayerWork.ContainsKey( callerId ), $"WTF BRO?? {caller} cheater!!!" );
		var player = Player.For( caller );
		var data = player.Data;

		if ( !data.IsValid() || !player.IsValid() )
			return;
		if ( !player.CurrentVehicle.IsValid() )
			return;

		Player.IsWorking = true;
		PlayerWork[callerId] = new()
		{
			PlayerId = callerId,
			StartTime = 0
		};

		WorkUpdate( PlayerWork[callerId] );
		using ( Rpc.FilterInclude( caller ) )
			Notification.BroadcastSound( "Taxi Job Started", "Drive around the city to find passengers" );
		Log.Info( $"[Taxi] {caller} Start Work" );
		//#endif
	}

	//[Rpc.Host]
	public static void FinishWork()
	{
		//#if SERVER
		var caller = Connection.Local;
		var callerId = caller.Id;
		PlayerWork.TryGetValue( callerId, out var work );
		if ( work is null )
			return;
		//Assert.True( PlayerWork.TryGetValue( callerId, out var work ), $"WTF BRO?? {caller} cheater!!!" );

		var data = PlayerData.For( caller );
		var player = Player.For( caller );

		if ( !data.IsValid() || !player.IsValid() )
			return;

		if ( data.IsValid() )
		{
			Log.Info( $"[Taxi] {data.SteamId}({data.DisplayName}) Earned: ${work}" );
			using ( Rpc.FilterInclude( caller ) )
			{
				Notification.BroadcastSound( "Shift Ended", $"Total earnings: ${work.Earned}" );
				work.CurrentPickupPoint?.DisableMapPoint();
				work.CurrentDestinationPoint?.DisableMapPoint();
			}

			work.CurrentPickupPoint?.DisableHuman();
			work.CurrentDestinationPoint?.GameObject.Enabled = false;
			RpcWorkStop( work );
		}

		Player.IsWorking = false;
		PlayerWork.Remove( callerId );
		Log.Info( $"[Taxi] {Connection.Find( work.PlayerId )} Finish Work {work}" );
		//#endif
	}

	//#if SERVER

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

			if ( work.State == WorkState.Idle )
			{
				if ( Game.Random.Float() < 0.001f )
					AssignNewPickupPoint( work );
			}
			else if ( work.State == WorkState.Delivering )
			{
				var veh = player.CurrentVehicle;
				if ( veh.IsValid() )
				{
					CheckSpeedViolations( work, veh );
				}
			}

		}
	}

	private static void CheckSpeedViolations( WorkProgress work, Car veh )
	{
		var speed = veh.Controller.TotalSpeed * 0.06858f;
		var passenger = work.Passenger;

		// Проверка минимальной скорости
		if ( speed < passenger.MinAcceptableSpeed )
		{
			if ( !work.MinSpeedViolationActive )
			{
				work.MinSpeedViolationTimer = 0;
				work.MinSpeedViolationActive = true;
			}
			else if ( work.MinSpeedViolationTimer > 2.0f )
			{
				ApplySpeedViolationPenalty( work, "too slow" );
				work.MinSpeedViolationTimer = 0;
			}
		}
		else
		{
			work.MinSpeedViolationActive = false;
			work.MinSpeedViolationTimer = 0;
		}

		if ( passenger.MaxAcceptableSpeed > 0 && speed > passenger.MaxAcceptableSpeed )
		{
			if ( !work.MaxSpeedViolationActive )
			{
				work.MaxSpeedViolationTimer = 0;
				work.MaxSpeedViolationActive = true;
			}
			else if ( work.MaxSpeedViolationTimer > 2.0f )
			{
				ApplySpeedViolationPenalty( work, "too fast" );
				work.MaxSpeedViolationTimer = 0;
			}
		}
		else
		{
			work.MaxSpeedViolationActive = false;
			work.MaxSpeedViolationTimer = 0;
		}
	}

	private static void ApplySpeedViolationPenalty( WorkProgress work, string reason )
	{
		work.AddPenalty();
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			Notification.BroadcastSound( "Speed Violation", $"You're driving {reason}! Penalty: ${PenaltyPerViolation}" );
	}

	private static void WorkUpdate( WorkProgress work )
	{
		TaxiPoint point = null;
		if ( work.State == WorkState.Delivering )
			point = work.CurrentDestinationPoint;
		else if ( work.State == WorkState.HasPassenger )
			point = work.CurrentPickupPoint;

		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			ClientWorkUpdate( new()
			{
				Earned = work.Earned,
				State = work.State,
				CurrentDestinationPoint = point,
				StartTime = work.StartTime,
				PickupTime = work.PickupTime,
				Penalties = work.Penalties
			} );
	}

	private static void RpcWorkStop( WorkProgress work )
	{
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
			ClientWorkUpdate( null );
	}

	private static void PickupPassenger( WorkProgress work )
	{
		if ( !PlayerWork.ContainsValue( work ) )
			return;

		if ( work.State != WorkState.HasPassenger )
			return;

		// Рассчитываем расстояние между точками
		if ( work.CurrentPickupPoint != null && work.CurrentDestinationPoint != null )
		{
			work.Distance = Vector3.DistanceBetween(
				work.CurrentPickupPoint.WorldPosition,
				work.CurrentDestinationPoint.WorldPosition );
		}

		// Assign destination point
		if ( !AssignDestinationPoint( work ) )
		{
			Log.Warning( "Failed to assign destination point" );
			return;
		}

		work.State = WorkState.Delivering;
		work.PickupTime = 0;
		WorkUpdate( work );
		work.CurrentPickupPoint.DisableHuman();

		string message = work.Passenger.PickupMessage;

		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			work.CurrentPickupPoint.DisableMapPoint();
			work.CurrentDestinationPoint.EnableMapPoint();
			Notification.BroadcastSound( "Passenger Picked Up", message );
		}
	}

	private static void AssignNewPickupPoint( WorkProgress work )
	{
		if ( !PlayerWork.ContainsValue( work ) )
			return;

		if ( TaxiPoints.Count == 0 )
		{
			Log.Warning( "No taxi points available!" );
			return;
		}

		var availablePoints = TaxiPoints
			.Where( p => p != work.CurrentPickupPoint && p != work.CurrentDestinationPoint )
			.ToList();

		if ( availablePoints.Count == 0 )
			availablePoints = TaxiPoints;

		work.CurrentPickupPoint = Game.Random.FromList( availablePoints );
		work.State = WorkState.HasPassenger;

		work.Passenger = Game.Random.FromArray( ResourceLibrary.GetAll<PassengerPreset>( "work/taxi/passengers" ).ToArray() );

		WorkUpdate( work );
		work.CurrentPickupPoint.EnableHuman( work.Passenger );
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			work.CurrentPickupPoint.EnableMapPoint();
			Notification.BroadcastSound( "New Fare Available", "A passenger is waiting at the marked location" );
		}

		Log.Info( $"[Taxi] Assigned new pickup point for {Connection.Find( work.PlayerId )}" );
	}

	private static void DeliverPassenger( WorkProgress work )
	{
		if ( !PlayerWork.ContainsValue( work ) )
			return;

		if ( work.State != WorkState.Delivering )
			return;

		var fare = CalculateFare( work );
		work.Earn( fare );
		var data = PlayerData.For( work.PlayerId );
		if ( data.IsValid() )
		{
			data.WalletBalance += fare;
		}
		string message = GetDeliveryMessage( work, fare );

		WorkUpdate( work );
		using ( Rpc.FilterInclude( Connection.Find( work.PlayerId ) ) )
		{
			work.CurrentDestinationPoint.DisableMapPoint();
			Notification.BroadcastSound( "Fare Completed", message );
		}

		DailyMissionTracker.OnTaxiDelivery();

		work.Reset();
	}

	private static string GetDeliveryMessage( WorkProgress work, ulong fare )
	{

		var baseMessage = $"You earned ${fare} for this trip";

		if ( work.Penalties > 0 )
			baseMessage += $"\nPenalties: ${work.Penalties * PenaltyPerViolation}";
		else
			baseMessage += "\n+ Perfect ride bonus!";

		if ( work.WasFastDelivery )
			return baseMessage + "\n+ Bonus for fast delivery!";


		return baseMessage;
	}

	private static bool AssignDestinationPoint( WorkProgress work )
	{
		if ( !PlayerWork.ContainsValue( work ) )
			return false;

		if ( TaxiPoints.Count < 2 )
		{
			Log.Warning( "Not enough taxi points for destination!" );
			return false;
		}

		var availablePoints = TaxiPoints
			.Where( p => p != work.CurrentPickupPoint )
			.ToList();

		work.CurrentDestinationPoint = Game.Random.FromList( availablePoints );
		work.CurrentDestinationPoint?.GameObject.Enabled = true;

		return true;
	}

	private static ulong CalculateFare( WorkProgress work )
	{
		if ( work.CurrentPickupPoint == null || work.CurrentDestinationPoint == null )
			return 0;

		// Calculate distance between points
		var distance = work.Distance;
		if ( distance == 0 )
		{
			distance = Vector3.DistanceBetween(
				work.CurrentPickupPoint.WorldPosition,
				work.CurrentDestinationPoint.WorldPosition );
		}

		// Convert to kilometers (assuming 1 unit = 1 meter)
		var distanceKm = distance.InchToMeter() / 1000f;

		// Calculate total fare
		var totalFare = BaseFare + (distanceKm * PerKmRate);

		// Calculate time-based modifiers
		var deliveryTime = work.PickupTime;

		// Расчет ожидаемого времени (предполагаем среднюю скорость 50 км/ч)
		var expectedTime = (distanceKm / 50.0f) * 3600.0f; // в секундах

		// Проверяем быструю доставку
		work.WasFastDelivery = deliveryTime < expectedTime * 0.7f;

		// Базовый модификатор
		float modifier = 1.0f + work.Passenger.DeliveryBonus;

		if ( work.WasFastDelivery )
			modifier += work.Passenger.FastDeliveryBonus;
		else if ( deliveryTime > expectedTime * work.Passenger.MaxAcceptableTimeMultiplier )
			modifier -= 0.3f;

		if ( work.Penalties == 0 )
			modifier += 0.5f;

		modifier = Math.Max( modifier, 0.2f );

		// Convert to ulong (cents for precision)
		return (ulong)Math.Max( (totalFare * 100 * modifier) - work.Penalties * PenaltyPerViolation, 100 );
	}
	//#endif


	// Настройки предпочтений пассажиров
	private class PassengerPreference
	{
		public float FastDeliveryBonus { get; init; } = 0.0f;
		public float MaxAcceptableTimeMultiplier { get; init; } = 2.0f; // Максимальное приемлемое время (относительно ожидаемого)
		public float MinAcceptableSpeed { get; init; } = 0f;
		public float MaxAcceptableSpeed { get; init; } = 0f;
		public List<ClothingContainer.ClothingEntry> Clothings { get; init; }
	}

	public sealed class TaxiPoint : Component, Component.ITriggerListener
	{

		private static readonly Model PointModel = Model.Load( "models/generic/point.vmdl" );
		private GameObject Human;
		private GameObject MapPoint;

		internal async void EnableHuman( PassengerPreset preset )
		{
			GameObject.Enabled = true;
			Human = new GameObject()
			{
				LocalPosition = 0,
				LocalRotation = Rotation.Identity,
				WorldScale = 1,
				Parent = GameObject
			};
			Human.Flags = Human.Flags.WithFlag( GameObjectFlags.NotNetworked, true );

			var renderer = Human.AddComponent<SkinnedModelRenderer>();
			renderer.Model = await Model.LoadAsync( preset.Model );
			var dresser = Human.AddComponent<Dresser>();
			dresser.Source = Dresser.ClothingSource.Manual;
			dresser.Clothing = preset.Clothings.Select( x => new ClothingContainer.ClothingEntry( x ) ).ToList();
			dresser.BodyTarget = renderer;
			await dresser.Apply();
		}

		internal void DisableHuman()
		{
			Human?.Destroy();
			GameObject.Enabled = false;
		}

		//[Rpc.Broadcast]
		internal void EnableMapPoint()
		{
			GameObject.Enabled = true;
			if ( MapPoint.IsValid() )
				MapPoint.Destroy();

			MapPoint = new GameObject()
			{
				LocalPosition = 0,
				LocalRotation = Rotation.Identity,
				WorldScale = 1,
				Parent = GameObject
			};
			MapPoint.Flags = MapPoint.Flags.WithFlag( GameObjectFlags.NotNetworked, true );
			var icon = MapPoint.AddComponent<MinimapIcon>();
			icon.IconPath = "ui/icons/point.png";
			IMinimapElement.Solo = icon;
		}

		//[Rpc.Broadcast]
		internal void DisableMapPoint()
		{
			GameObject.Enabled = false;
			MapPoint?.Destroy();
		}

		//#if SERVER
		void ITriggerListener.OnTriggerEnter( GameObject other )
		{

			if ( !other.Components.TryGet<Car>( out var veh ) )
				return;

			if ( !other.Components.TryGet<Rigidbody>( out var body ) )
				return;

			if ( veh.Driver is null )
				return;

			if ( !PlayerWork.TryGetValue( other.Network.OwnerId, out var work ) )
				return;

			if ( work.State == WorkState.Delivering && work.CurrentDestinationPoint == this )
				DeliverPassenger( work );
			else if ( work.State == WorkState.HasPassenger && work.CurrentPickupPoint == this )
				PickupPassenger( work );
		}
		//#endif

		protected override void OnPreRender()
		{
			if ( Progress is null )
				return;

			if ( Progress.CurrentDestinationPoint != this )
				return;

			Gizmo.Transform = WorldTransform.WithScale( 1 ).Add( Vector3.Down * 32, true ).Add( Vector3.Forward * 70, false );
			Gizmo.Draw.Model( PointModel );
		}

	}

}
