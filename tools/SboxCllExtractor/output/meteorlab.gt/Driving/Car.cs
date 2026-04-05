using VeloX;
using static Sandbox.Component;
using static VeloX.Transmission;

namespace Sandbox.Driving;

public class MenuEditableAttribute : Attribute
{
}

public sealed partial class Car : Component, Component.IPressable, PlayerController.IEvents, Component.ICollisionListener, INetworkVisible
{

	[Property] public List<Seat> Seats { get; set; } = [];
	[MenuEditable, Sync] public bool DoorsLocked { get; set; }

	[MenuEditable] public bool Ignition { get => Controller.EngineIgnition; set => Controller.EngineIgnition = value; }
	public ulong OwnerSteamID => Owner?.SteamId ?? 0L;
	public string OwnerName => Owner?.DisplayName ?? "";
	public bool IsOwner => !IsProxy;// Connection.Local.Id == PlayerId;

	public Connection Owner => Connection.Find( PlayerId );
	public Guid PlayerId { get; set; }
	public PlayerController Driver
	{
		get
		{
			if ( Seats.Count == 0 )
				return null;

			return Seats[0].Occupant;
		}
	}
	public List<PlayerController> Passengers
	{
		get
		{
			var list = new List<PlayerController>();
			for ( int i = 0; i < Seats.Count; i++ )
			{
				var s = Seats[i];
				if ( s.IsValid() && !s.IsDriver && s.Occupant.IsValid() )
					list.Add( s.Occupant );
			}
			return list;
		}
	}
	public bool HasPassengers
	{
		get
		{
			for ( int i = 0; i < Seats.Count; i++ )
			{
				var s = Seats[i];
				if ( s.IsValid() && !s.IsDriver && s.Occupant.IsValid() )
					return true;
			}
			return false;
		}
	}

	public BBox Bounds => BodyRenderer.Model.Bounds;

	[RequireComponent, Property] public VeloXCar Controller { get; private set; }
	public Collider Collider => Controller.Collider;

	private ModelRenderer _cachedBodyRenderer;
	public ModelRenderer BodyRenderer => _cachedBodyRenderer ??= Collider.Components.Get<ModelRenderer>( FindMode.EverythingInSelf );

	private List<ModelRenderer> _cachedWheelsRenderers;
	public IReadOnlyList<ModelRenderer> WheelsRenderers
	{
		get
		{
			if ( _cachedWheelsRenderers is null )
			{
				_cachedWheelsRenderers = new List<ModelRenderer>( Controller.Wheels.Count );
				for ( int i = 0; i < Controller.Wheels.Count; i++ )
					_cachedWheelsRenderers.Add( Controller.Wheels[i].Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) );
			}
			return _cachedWheelsRenderers;
		}
	}

	/// <summary>
	/// The inventory item ID linking this car to the owner's inventory.
	/// <see cref="Guid.Empty"/> means the car is not tied to any inventory entry (e.g. a temporary spawn).
	/// </summary>
	public Guid InventoryId { get; set; }

	/// <summary>
	/// Whether this car is a purchased vehicle tied to a player's inventory.
	/// </summary>
	public bool IsOwnedVehicle => InventoryId != Guid.Empty;

	/// <summary>
	/// Resolves the prefab resource path from the engine — no need to store it manually.
	/// </summary>
	public string PrefabPath => GameObject.PrefabInstanceSource;

	/// <summary>
	/// The <see cref="CarResource"/> asset for this car, resolved at runtime from the prefab path.
	/// </summary>
	public CarResource Resource => VehicleManager.FindResource( PrefabPath );

	public string Name => Resource?.Name ?? "";
	public int Price => Resource?.Price ?? 0;
	public int Horsepower => Resource?.Horsepower ?? 0;
	public bool IsNew => Resource?.IsNew ?? false;

	public event Action<Seat, PlayerController> OnEnter;
	public event Action<Seat, PlayerController> OnLeave;

	internal void OnCarEnter( Seat seat, PlayerController player )
	{
		OnEnter?.Invoke( seat, player );
	}

	internal void OnCarLeave( Seat seat, PlayerController player )
	{
		OnLeave?.Invoke( seat, player );
	}

	public Material BodyMaterial;


	[Rpc.Host]
	public void EjectPassengers()
	{
		foreach ( var pass in Passengers )
		{
			pass?.GameObject.SetParent( null );
			pass?.GameObject.WorldPosition += Vector3.Up * 50;
		}
	}

	[Rpc.Host]
	public void EjectPassengersAndDestroy()
	{
		Driver?.GameObject.SetParent( null );
		Driver?.GameObject.WorldPosition += Vector3.Up * 50;
		foreach ( var pass in Passengers )
		{
			pass?.GameObject.SetParent( null );
			pass?.GameObject.WorldPosition += Vector3.Up * 50;
		}
		DestroyGameObject();
	}

	private static readonly string[] SlotInputNames = ["Slot1", "Slot2", "Slot3", "Slot4", "Slot5", "Slot6", "Slot7"];

	protected override void OnUpdate()
	{
		if ( !Player.Local.IsValid() )
			return;
		UpdateRadio();

		if ( !Player.Local.IsInAnyVehicle || Player.Local.CurrentVehicle != this )
			return;

		int seatCount = Math.Min( Seats.Count, 7 );
		for ( int i = 0; i < seatCount; ++i )
		{
			var seat = Seats[i];
			if ( seat.IsOccupied || (IsProxy && seat.IsDriver) )
				continue;
			if ( Input.Pressed( SlotInputNames[i] ) )
				seat.Press( new() { Source = Player.Local.Controller } );
		}


		if ( IsOwner )
		{
			UpdateHorn();
		}
	}

	private PlayerController lastDriver;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		bool allOccupied = true;
		for ( int i = 0; i < Seats.Count; i++ )
		{
			if ( !Seats[i].IsOccupied )
			{
				allOccupied = false;
				break;
			}
		}
		if ( allOccupied )
			return null;

		return new( "Sit", "airline_seat_recline_normal", "" );
	}
	bool IPressable.CanPress( IPressable.Event e )
	{
		if ( !e.Source.Components.TryGet<PlayerController>( out var contr ) )
			return false;

		if ( !e.Source.Components.TryGet<Player>( out var player ) )
			return false;

		if ( player.IsInAnyVehicle )
			return false;


		bool found = false;
		for ( int i = 0; i < Seats.Count; i++ )
		{
			var s = Seats[i];
			if ( s.IsValid() && s.Occupant == contr )
			{
				found = true;
				break;
			}
		}
		return !found;
	}

	public bool Press( IPressable.Event e )
	{
		if ( !e.Source.Components.TryGet<Player>( out var player ) )
			return false;
		if ( DoorsLocked )
		{
			Notification.Sound( "Doors Locked!", null, NotificationType.Error );
			return false;
		}

		foreach ( var seat in Seats )
		{
			if ( seat.IsOccupied || (IsProxy && seat.IsDriver) )
				continue;
			seat.Press( e );
			return true;
		}

		return false;
	}

	protected override void OnStart()
	{
		IVehicleListener.Post( x => x.OnVehicleSpawn( this ) );

		foreach ( var item in GameObject.Components.GetAll<LicensePlateComponent>( FindMode.EverythingInSelfAndDescendants ) )
			item.License = License;

		ApplyTuningToVehicle();
		ApplyAllSavedProperties();
		InitStickers();
		_lightControllers = Components.GetAll<LightController>( FindMode.EverythingInDescendants ).ToList();

		// Cache renderer lists to avoid per-frame GetAll allocations
		var body = BodyRenderer;
		if ( body.IsValid() )
			_cachedBodyRenderers = body.Components.GetAll<Renderer>( FindMode.EnabledInSelfAndDescendants ).ToList();
		if ( _lightControllers != null )
		{
			_cachedLightControllerRenderers = new List<List<Renderer>>( _lightControllers.Count );
			for ( int i = 0; i < _lightControllers.Count; i++ )
				_cachedLightControllerRenderers.Add( _lightControllers[i].LightObject.Components.GetAll<Renderer>( FindMode.EnabledInSelfAndDescendants ).ToList() );
		}

		body?.SceneObject?.Batchable = false;
		InitDirt();
	}

	protected override void OnPreRender()
	{
		_ = StickerBaker.BakeAndApply( this, StickerOverride ?? _sortedStickers );
	}

	/// <summary>
	/// Applies all [Saved] visual and physics properties to the vehicle.
	/// Called on spawn so that networked values loaded from persistence are reflected
	/// without waiting for a Change callback (which only fires on actual value changes).
	/// </summary>
	private void ApplyAllSavedProperties()
	{
		// Painting
		SetTint( Tint );
		SetWheelsTint( WheelsTint );
		SetMaterial( Material );
		SetGlassTint( GlassTint );

		// Suspension & steering
		UpdateSuspension();
		SetMass( Mass );
		UpdateMassCenter();
		SetGripOffset( GripOffset );
		SetMaxSteerAngle( MaxSteerAngle );
		SetCaster( Caster );

		// Drivetrain
		SetDifferentialType( DifferentialType );
	}

	protected override void OnDestroy()
	{
		IVehicleListener.Post( x => x.OnVehicleDestroy( this ) );
		StickerBaker.Cleanup( this );

		if ( Application.IsHeadless )
			return;
		MusicPlayer?.Stop();
		MusicPlayer?.Dispose();

		base.OnDestroy();
	}

	[Property] public int BasePayload { get; private set; } = 50;
	[Property] public float PayloadMult { get; private set; } = 1;
	[Saved, Sync] public CarLicense License { get; set; }

	public const float BuoyancyForce = 1500000f; // Выталкивающая сила
	public const float WaterDrag = 5f; // Сопротивление воды
	public const float WaterAngularDrag = 10f; // Угловое сопротивление
	public const float SubmergeThreshold = 0.3f; // Порог погружения (0-1)
	public const float FloodRate = 0.1f; // Скорость затопления
	public const float EngineFloodDepth = 0.5f; // Глубина затопления двигателя

	private float currentSubmergeAmount = 0f; // Текущая степень затопления (0-1)
	private bool isSubmerged = false;
	private List<Collider> waterColliders = new();
	private TimeSince timeSinceLastWaterCheck = 0f;


	private TimeUntil nextPayment;


	protected override void OnFixedUpdate()
	{
		UpdateLights();
		var isLocalDriver = !IsProxy;
		var isVehicleOwner = IsOwner;
		var driverChanged = lastDriver != Driver;
		var shouldProcessPayment = isVehicleOwner &&
								   Controller.IsOnGround &&
								   Controller.TotalSpeed > 50;

		if ( isLocalDriver )
		{
			UpdateDirt();

			if ( driverChanged )
			{

				Controller.DriverId = Driver?.Network?.Owner.Id ?? Guid.Empty;
				Controller.EngineIgnition = Driver.IsValid();
				lastDriver = Driver;
			}
		}

		if ( Controller.Driver is null )
		{
			Controller.Handbrake = 1;
			return;
		}

		if ( shouldProcessPayment )
		{
			UpdateVehicleStatistics();
		}
		if ( isLocalDriver )
		{
			UpdateTransmission();

			// Проверяем контакт с водой каждые 0.1 секунды для оптимизации
			if ( timeSinceLastWaterCheck > 0.1f )
			{
				UpdateWaterContact();
				timeSinceLastWaterCheck = 0f;
			}

			// Обрабатываем физику плавучести
			if ( waterColliders.Count > 0 )
			{
				ProcessBuoyancy();
				ProcessFlooding();
			}
		}


		if ( Controller.IsOnGround && Controller.TotalSpeed > 50 )
		{
			ProcessSpeedPayment();
		}

	}

	private void UpdateWaterContact()
	{
		// Сбрасываем список коллайдеров воды
		waterColliders.Clear();

		// Также проверяем через Touching для надежности
		foreach ( Collider item in Controller.Body.Touching )
		{
			if ( item.Tags.Contains( "water" ) && !waterColliders.Contains( item ) )
			{
				waterColliders.Add( item );
			}
		}

		// Обновляем состояние затопления
		isSubmerged = waterColliders.Count > 0;
	}


	private void ProcessBuoyancy()
	{
		if ( !isSubmerged || Controller.Body == null ) return;

		// Получаем границы коллайдера машины
		var bounds = Collider.LocalBounds;
		float carHeight = bounds.Size.z; // Высота машины

		// Находим средний уровень воды по всем коллайдерам
		float totalWaterLevel = 0f;
		foreach ( var waterCollider in waterColliders )
		{
			totalWaterLevel += waterCollider.LocalBounds.Maxs.z; // Верхний уровень воды
		}
		float averageWaterLevel = totalWaterLevel / waterColliders.Count;

		// Вычисляем глубину погружения
		float carBottom = bounds.Mins.z;
		float submersionDepth = Math.Max( 0, averageWaterLevel - carBottom );
		float submergeRatio = Math.Clamp( submersionDepth / carHeight, 0f, 1f );

		// Обновляем текущую степень затопления
		currentSubmergeAmount = Math.Clamp( currentSubmergeAmount + (submergeRatio > SubmergeThreshold ? FloodRate * Time.Delta : -FloodRate * Time.Delta), 0f, 1f );

		// Применяем силу Архимеда (выталкивающую силу)
		if ( submergeRatio > 0.1f )
		{
			// Добавляем демпфирование для стабилизации
			Controller.Body.Velocity *= Math.Clamp( 1f - WaterDrag * submergeRatio * Time.Delta, 0.1f, 1f );
			Controller.Body.AngularVelocity *= Math.Clamp( 1f - WaterAngularDrag * submergeRatio * Time.Delta, 0.1f, 1f );
		}

	}
	private void ProcessFlooding()
	{
		// Если машина достаточно затоплена, она начинает тонуть
		if ( currentSubmergeAmount > 0.8f )
		{
			// Дополнительная сила тяжести при затоплении
			float sinkForce = currentSubmergeAmount * 20000f;
			Controller.Body.ApplyForce( Vector3.Down * sinkForce );

			// Постепенное отключение систем
			if ( currentSubmergeAmount > 0.9f )
			{
				Controller.EngineIgnition = false;
			}
		}
	}
	private void UpdateVehicleStatistics()
	{
		Services.Stats.Increment( "km", Controller.TotalSpeed.InchToMeter() / 60f * 0.06858f * Time.Delta );
		Services.Stats.SetValue( "max_speed", Controller.TotalSpeed * 0.06858f );
	}

	private void UpdateTransmission()
	{
		if ( Settings.Current.ManualTransmission )
		{
			Controller.CanInputSwapping = false;
			Controller.Transmission.TransmissionType = TransmissionShiftType.Manual;
		}
		else
		{
			Controller.CanInputSwapping = true;
			Controller.Transmission.TransmissionType = TransmissionShiftType.Automatic;
		}
	}

	private void ProcessSpeedPayment()
	{
		if ( Controller.ForwardSpeed < 400 )
			return;

		if ( !nextPayment )
			return;

		var data = PlayerData.For( PlayerId );
		if ( !data.IsValid() )
			return;

		// Calculate base payment
		var speed = Math.Clamp( Controller.TotalSpeed.InchToMeter(), 0, 100 );
		var basePayment = BasePayload + (speed * PayloadMult);

		// XP-based bonuses
		var levelBonus = data.Level * 2; // Fixed bonus per level
		var xpProgressBonus = data.LevelProgress * 50; // Bonus based on current level progress

		// Skill-based multiplier (higher levels get better multipliers but with diminishing returns)
		var skillMultiplier = 1f + MathF.Log( data.Level + 1 ) * 0.1f;

		// Total calculation
		var totalPayment = (basePayment + levelBonus + xpProgressBonus) * skillMultiplier;

		// Apply random variation
		totalPayment *= Game.Random.Float( 0.8f, 1.2f );

		// Give payment
		data.WalletBalance += (ulong)totalPayment;

		// XP reward scales with level (higher levels need more XP)
		var baseXPReward = basePayment * 0.05f;
		var levelXPMultiplier = 1f + (data.Level * 0.02f);
		var xpReward = baseXPReward * levelXPMultiplier;

		data.AddExperience( xpReward );

		// Optional: Bonus XP for high-speed achievements
		if ( Controller.ForwardSpeed > 800 )
		{
			var speedBonusXP = (Controller.ForwardSpeed - 800) * 0.1f;
			data.AddExperience( speedBonusXP );
		}

		nextPayment = 2;

	}

	protected override void DrawGizmos()
	{
		base.DrawGizmos();

		for ( int i = 0; i < Seats.Count; i++ )
		{
			Seat item = Seats[i];
			if ( item.IsValid() )
				Gizmo.Draw.Text( (i + 1).ToString(), item.LocalTransform.Add( Vector3.Up * 50, true ) );
		}
	}

	private const float PartitionGridSpaceSize = 256.0f * 39.37f;

	private (int x, int y) GetCellForPosition( Vector3 position )
	{
		int xCell = (int)Math.Floor( position.x / PartitionGridSpaceSize );
		int yCell = (int)Math.Floor( position.y / PartitionGridSpaceSize );
		return (xCell, yCell);
	}

	bool INetworkVisible.IsVisibleToConnection( Connection connection, in BBox worldBounds )
	{
		if ( Networking.IsHost )
			return true;

		if ( !GameObject.IsRoot )
			return false; // In Garage

		var data = PlayerData.For( connection );

		if ( !data.IsValid() )
			return true; // Data not available yet (e.g. host migration) — default visible

		if ( !PlayerData.Local.IsValid() )
			return true;

		if ( data.CurrentMap != PlayerData.Local.CurrentMap )
			return false; // not current map 

		var player = Player.For( connection );
		if ( !player.IsValid() )
			return true; // Player not resolved yet — default visible

		var (playerCellX, playerCellY) = GetCellForPosition( player.WorldPosition );
		var (carCellX, carCellY) = GetCellForPosition( WorldPosition );

		return Math.Abs( carCellX - playerCellX ) <= 1 && Math.Abs( carCellY - playerCellY ) <= 1;
	}
}
