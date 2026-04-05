using Sandbox.Database.Dto;
using Sandbox.Driving;
using Sandbox.UI;
using System.Text.Json.Serialization;
using VeloX;
using static Sandbox.HornChanger;
using static Sandbox.StickerEditor;

namespace Sandbox;

public sealed class VehicleManager : GameObjectSystem<VehicleManager>
{

	[JsonIgnore] private static Car ClientCar;
	//private static readonly NetDictionary<Guid, Car> ClientCars = [];

	private static List<CarResource> _carResources = [];
	private static readonly Dictionary<string, CarResource> _carResourcesByPath = new( StringComparer.OrdinalIgnoreCase );
	public static IReadOnlyList<CarResource> CarResources => _carResources;

	public static List<VehicleDto> _cars = [];
	public static IReadOnlyList<VehicleDto> Cars => _cars;

	public void LoadCars()
	{
		_carResources = [.. ResourceLibrary.GetAll<CarResource>().OrderBy( x => x.Price )];
		_carResourcesByPath.Clear();
		foreach ( var resource in _carResources )
		{
			if ( !string.IsNullOrWhiteSpace( resource?.PrefabPath ) )
				_carResourcesByPath[resource.PrefabPath] = resource;
		}

		_cars = [];
		foreach ( var res in _carResources )
		{
			if ( res.Prefab is null ) continue;
			_cars.Add( new VehicleDto() { PrefabPath = res.PrefabPath } );
		}
	}


	public static CarResource FindResource( string prefabPath )
	{
		if ( string.IsNullOrWhiteSpace( prefabPath ) )
			return null;

		return _carResourcesByPath.TryGetValue( prefabPath, out var resource ) ? resource : null;
	}


	public VehicleManager( Scene scene ) : base( scene )
	{
		Listen( Stage.SceneLoaded, -100, LoadCars, "LoadCars" );
	}

	public static Car FindMyCar()
	{
		if ( !Player.Local.IsValid() )
			return null;

		//ClientCars.TryGetValue( Connection.Local.Id, out var veh );
		return ClientCar;
		//var pos = Player.Local.WorldPosition;

		//var veh = Player.Local.Scene.FindInPhysics( new Sphere( pos, 1500 ) ).FirstOrDefault( x => !x.IsProxy && x.Components.TryGet<Car>( out var veh ) );
		//return veh.IsValid() ? veh.Components.Get<Car>() : null;
	}


	//[Rpc.Host]
	public static void RemoveCar()
	{
		RemoveCar( Connection.Local );
	}

	private static void RemoveCar( Connection caller ) => RemoveCar( caller.Id );
	private static void RemoveCar( Guid caller )
	{
		if ( ClientCar.IsValid() )
			ClientCar?.EjectPassengersAndDestroy();
		//if ( ClientCars.TryGetValue( caller, out var veh ) && veh.IsValid() )
		//	veh?.EjectPassengersAndDestroy();

	}

	public static void SpawnCar( VehicleDto veh )
	{

		SpawnCarCore( Connection.Local, veh, false );
	}

	public static void SpawnAndSitCar( VehicleDto veh )
	{

		SpawnCarCore( Connection.Local, veh, true );
	}

	private static void SpawnCarCore( Connection owner, VehicleDto veh, bool autoSit )
	{
		if ( owner is null || Current is null )
			return;

		var ownerId = owner.Id;
		var player = Player.For( owner );

		if ( !player.IsValid() )
			return;

		var dto = player.Data.FindVehicle( veh.Id );

		if ( dto is null )
		{
			using ( Rpc.FilterInclude( owner ) )
				Notification.BroadcastSound( "Vehicle Not Found", "You don't own this vehicle.", NotificationType.Error );
			return;
		}

		// Use the server-side prefab path from inventory, not the client-provided one
		var prefab = GameObject.GetPrefab( dto.PrefabPath );
		if ( !prefab.IsValid() )
			return;

		RemoveCar( owner );

		var pos = player.Controller.WorldTransform.WithRotation( player.Controller.EyeAngles.WithPitch( 0 ) );
		var go = prefab.Clone( pos.Add( Vector3.Forward * prefab.GetLocalBounds().Size.y, false ) );
		go.Tags.Add( "vehicle" );
		go.WorldRotation = go.WorldRotation.RotateAroundAxis( Vector3.Up, -90 );
		go.Network.AlwaysTransmit = false;
		go.Network.SetOwnerTransfer( OwnerTransfer.Fixed );
		go.Network.SetOrphanedMode( NetworkOrphaned.Destroy );

		go.Flags = go.Flags.WithFlag( GameObjectFlags.DontDestroyOnLoad, true );

		if ( !go.Components.TryGet<Car>( out var car ) )
		{
			go?.Destroy();
			throw new Exception( $"Something is wrong with your car, please try again" );
		}
		car.PlayerId = ownerId;

		//ClientCars[ownerId] = car;
		ClientCar = car;

		car.InventoryId = dto.Id;
		var icon = go.AddComponent<LocalCarIcon>();
		icon.Flags = icon.Flags.WithFlag( ComponentFlags.NotNetworked, true );

		dto.License ??= LicensePlateGenerator.Generate( "Japan" );
		car.FromDto( dto );

		go.NetworkSpawn( owner );

		if ( autoSit && car.Seats.Count > 0 )
		{
			if ( !Player.Local.IsValid() )
				return;
			car.Seats[0].Press( new() { Source = Player.Local.Controller } );

		}

		Log.Info( $"{owner.DisplayName}({owner}) spawned car: {car.Name}" );
	}

	//[Rpc.Host]
	public static void BuyCar( VehicleDto prefab )
	{
		var caller = Connection.Local;
		if ( caller is null || prefab is null )
			return;

		var playerData = PlayerData.For( caller );
		if ( !playerData.IsValid() )
			return;

		var res = FindResource( prefab.PrefabPath );

		if ( res is null )
			return;

		if ( playerData.WalletBalance < (ulong)res.Price )
			return;

		playerData.WalletBalance -= (ulong)res.Price;

		var cleanDto = new VehicleDto
		{
			PrefabPath = res.PrefabPath,
			Tint = prefab.Tint,
			License = prefab.License ?? LicensePlateGenerator.Generate( "Japan" ),
		};
		playerData.AddVehicle( cleanDto );

		var count = playerData.Inventory.Count;
		if ( count >= 1 ) Services.Achievements.Unlock( "buy_first_car" );
		if ( count >= 10 ) Services.Achievements.Unlock( "buy_10_cars" );
		if ( count >= 25 ) Services.Achievements.Unlock( "buy_25_cars" );
		if ( count >= 50 ) Services.Achievements.Unlock( "buy_50_cars" );

		playerData.Save();
		Log.Info( $"{caller} buy car: {res.Name}" );
	}


	public static readonly Dictionary<MaterialTypes, ulong> _materialPrices = new()
	{
		[MaterialTypes.Metallic] = 2000,
		[MaterialTypes.Glossy] = 1000,
		[MaterialTypes.Matte] = 4500,
		[MaterialTypes.Pearlescent] = 10000
	};
	public static IReadOnlyDictionary<MaterialTypes, ulong> MaterialPrices => _materialPrices;

	public static ulong GetMaterialPrice( MaterialTypes mat ) => _materialPrices.TryGetValue( mat, out ulong price ) ? price : 2000;

	public static void ApplyPaint( Car SelectedCar )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null )
			return;
		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() || SelectedCar.Network.OwnerId != caller.Id )
			return;
		var data = pData.FindVehicle( SelectedCar.InventoryId );
		if ( data is null )
			return;

		ulong price = 0;

		if ( SelectedCar.Tint != data.Tint )
			price += 4000;

		if ( SelectedCar.GlassTint != data.GlassTint )
			price += 5000;

		if ( SelectedCar.WheelsTint != data.WheelsTint )
			price += 2000;

		if ( SelectedCar.Material != data.Material )
			price += 10000;


		if ( pData.WalletBalance < price )
			return;

		pData.WalletBalance -= price;

		// Only update the paint properties on the DTO — don't SaveTo which writes all synced state
		data.Tint = SelectedCar.Tint;
		data.GlassTint = SelectedCar.GlassTint;
		data.WheelsTint = SelectedCar.WheelsTint;
		data.Material = SelectedCar.Material;
		pData.Save();

	}

	private static readonly List<HornEntry> _horns =
	[
		new() { Title= "Light 1", Path= "sounds/horns/car_horn_light_1.vsnd",Price =1000},
		new() { Title= "Medium 1", Path= "sounds/horns/car_horn_med_1.vsnd",Price = 5000},
		new() { Title= "Medium 2", Path= "sounds/horns/car_horn_med_2.vsnd",Price = 5000},
		new() { Title= "Medium 3", Path= "sounds/horns/car_horn_med_3.vsnd",Price = 5000},
		new() { Title= "Medium 4", Path= "sounds/horns/car_horn_med_4.vsnd",Price = 5000},
		new() { Title= "Medium 5", Path= "sounds/horns/car_horn_med_5.vsnd",Price = 5000},
		new() { Title= "Medium 6", Path= "sounds/horns/car_horn_med_6.vsnd",Price = 5000},
		new() { Title= "Medium 7", Path= "sounds/horns/car_horn_med_7.vsnd",Price = 5000},
		new() { Title= "Medium 8", Path= "sounds/horns/car_horn_med_8.vsnd",Price = 5000},
		new() { Title= "Medium 9", Path= "sounds/horns/car_horn_med_9.vsnd",Price = 5000},
		new() { Title= "Medium 10", Path= "sounds/horns/car_horn_med_10.vsnd",Price = 5000},
		new() { Title= "Truck 1", Path= "sounds/horns/large_truck_horn_1.vsnd",Price = 15000},
		new() { Title= "Truck 2", Path= "sounds/horns/large_truck_horn_2.vsnd",Price = 15000},
		new() { Title= "Police 1", Path= "sounds/horns/police_horn_1.vsnd",Price = 50000},
		new() { Title= "Police 2", Path= "sounds/horns/police_horn_2.vsnd",Price = 50000},
	];
	public static IReadOnlyList<HornEntry> Horns => _horns;

	public static ulong GetHornPrice( HornEntry SelectedHorn )
	{
		return SelectedHorn.Price;
	}


	//[Rpc.Host]
	public static void BuyHorn( Car SelectedCar, HornEntry SelectedHorn )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null ) return;
		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() ) return;
		if ( SelectedCar.Network.OwnerId != caller.Id )
			return;

		// Validate horn against server-side list — never trust client-provided price
		var serverHorn = _horns.FirstOrDefault( h => h.Path == SelectedHorn.Path );
		if ( string.IsNullOrEmpty( serverHorn.Path ) )
			return;

		ulong price = serverHorn.Price;
		if ( pData.WalletBalance < price )
			return;

		SelectedCar.HornSound = serverHorn.Path;
		var before = pData.WalletBalance;
		pData.WalletBalance -= price;

		// Only update horn on the DTO — don't SaveTo which writes all synced state
		var hornDto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( hornDto is not null )
			hornDto.Horn = serverHorn.Path;
		pData.Save();
	}



	public static ulong GetTuningPrice( int baseCarPrice, int currentLevel, TuningType type )
	{
		// Different multipliers per tuning type
		var percent = type switch
		{
			TuningType.Engine => 0.15f,
			TuningType.Turbo => 0.20f,
			TuningType.Transmission => 0.12f,
			TuningType.Suspension => 0.08f,
			TuningType.Tires => 0.06f,
			TuningType.Brakes => 0.05f,
			TuningType.Differential => 0.05f,
			TuningType.Aero => 0.18f,
			_ => 0.10f
		};
		var step = MathF.Max( 1f, baseCarPrice * percent );
		return (ulong)(step * (currentLevel + 1));
	}


	//[Rpc.Host]
	public static void BuyTuning( Car SelectedCar, TuningType type )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null ) return;
		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() ) return;
		if ( SelectedCar.Network.OwnerId != caller.Id )
			return;

		var dto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( dto is null ) return;

		// Read tuning level from server-side inventory, not from synced car
		int lvl = dto.GetTuningLevel( type );
		if ( lvl >= 5 ) return;

		ulong price = GetTuningPrice( SelectedCar.Price, lvl, type );

		if ( pData.WalletBalance < price )
			return;

		SelectedCar.TuningLevels[type] = lvl + 1;
		dto.TuningLevels ??= [];
		dto.TuningLevels[type] = lvl + 1;
		pData.WalletBalance -= price;
		pData.Save();
		SelectedCar.ApplyTuningToVehicle();
	}

	//[Rpc.Host]
	public static void BuyDiffChange( Car SelectedCar, Differential.DifferentialType type )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null ) return;
		var pData = PlayerData.For( caller );

		if ( !pData.IsValid() ) return;

		ulong price = GetTuningPrice( SelectedCar.Price, 0, TuningType.Differential );

		if ( pData.WalletBalance < price || SelectedCar.Network.OwnerId != caller.Id )
			return;

		SelectedCar.DifferentialType = type;
		pData.WalletBalance -= price;

		var diffDto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( diffDto is not null )
			diffDto.DifferentialType = type;
		pData.Save();
		SelectedCar.ApplyTuningToVehicle();
	}

	public static ulong GetTirePrice( int baseCarPrice, TireType type )
	{
		var percent = type switch
		{
			TireType.Default => 0f,
			TireType.Sport => 0.10f,
			TireType.Performance => 0.20f,
			TireType.Drift => 0.15f,
			TireType.Comfort => 0.06f,
			TireType.OffRoad => 0.12f,
			TireType.AllTerrain => 0.10f,
			TireType.Economy => 0.04f,
			_ => 0.10f
		};
		return (ulong)MathF.Max( 0f, baseCarPrice * percent );
	}

	public static void BuyTires( Car SelectedCar, TireType type )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null ) return;
		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() ) return;

		if ( SelectedCar.Network.OwnerId != caller.Id )
			return;

		var dto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( dto is null ) return;

		// Already equipped
		if ( dto.EquippedTire == type ) return;

		ulong price = GetTirePrice( SelectedCar.Price, type );

		if ( pData.WalletBalance < price )
			return;

		pData.WalletBalance -= price;
		dto.EquippedTire = type;
		SelectedCar.EquippedTire = type;
		pData.Save();
	}

	//[Rpc.Host]
	public static void ResetTuning( Car SelectedCar, TuningType type )
	{
		var caller = Connection.Local;
		if ( caller is null ) return;
		var pData = PlayerData.For( caller );

		if ( !pData.IsValid() ) return;
		if ( !SelectedCar.IsValid() ) return;

		if ( SelectedCar.Network.OwnerId != caller.Id )
			return;

		var dto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( dto is null ) return;

		// Read tuning level from server-side inventory, not from synced car
		int lvl = dto.GetTuningLevel( type );
		if ( lvl == 0 ) return;

		int currentLevel = Math.Clamp( lvl, 0, 5 );
		ulong refund = 0;
		for ( int i = 1; i <= currentLevel; i++ )
			refund += GetTuningPrice( SelectedCar.Price, i - 1, type );

		SelectedCar.TuningLevels[type] = 0;
		dto.TuningLevels ??= [];
		dto.TuningLevels[type] = 0;
		pData.WalletBalance += refund / 2;

		pData.Save();

		SelectedCar.ApplyTuningToVehicle();
	}


	//[Rpc.Host]
	public static void SaveGarageChanges( Car SelectedCar )
	{
		if ( !SelectedCar.IsValid() ) return;

		var caller = Connection.Local;
		if ( caller is null || SelectedCar.Network.OwnerId != caller.Id )
			return;

		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() ) return;

		var dto = pData.FindVehicle( SelectedCar.InventoryId );
		if ( dto is null ) return;

		// Only save [ClientEditable] properties — never SaveToInventory which writes ALL synced state
		dto.SuspensionLength = Math.Clamp( SelectedCar.SuspensionLength, -1f, 1f );
		dto.SuspensionStiffness = Math.Clamp( SelectedCar.SuspensionStiffness, 0.9f, 1.1f );
		dto.SuspensionOffset = Math.Clamp( SelectedCar.SuspensionOffset, -0.3f, 0.3f );
		dto.Mass = Math.Clamp( SelectedCar.Mass, 0.8f, 1.2f );
		dto.MassCenterX = Math.Clamp( SelectedCar.MassCenterX, -0.5f, 0.5f );
		dto.MassCenterZ = Math.Clamp( SelectedCar.MassCenterZ, -0.2f, 0.2f );
		dto.GripOffset = Math.Clamp( SelectedCar.GripOffset, -0.15f, 0.15f );
		dto.MaxSteerAngle = Math.Clamp( SelectedCar.MaxSteerAngle, -10f, 10f );
		dto.Caster = Math.Clamp( SelectedCar.Caster, -45f, 45f );
		dto.TurboBoost = Math.Clamp( SelectedCar.TurboBoost, 0f, 1f );
		pData.Save();
	}


	public const ulong StickerUnitPrice = 50;

	//[Rpc.Host]
	public static void BuyStickers( Car carData, StickerPurchase info )
	{
		var caller = Connection.Local;
		if ( caller is null ) return;

		var pData = PlayerData.For( caller );
		if ( !pData.IsValid() ) return;

		if ( !carData.IsValid() ) return;

		var dto = pData.FindVehicle( carData.InventoryId );
		if ( dto == null ) return;

		if ( carData.Network.OwnerId != caller.Id )
			return;

		// Calculate cost server-side — never trust client-provided cost
		var newStickers = info.Stickers?.Select( Sticker.FromDto ).Where( s => s is not null ).ToList() ?? [];
		var existingCount = dto.Stickers?.Count ?? 0;
		var addedCount = Math.Max( 0, newStickers.Count - existingCount );
		ulong cost = (ulong)addedCount * StickerUnitPrice;

		if ( pData.WalletBalance < cost )
			return;

		carData.Stickers = newStickers.ToNetList();
		carData.Tint = info.Tint;
		carData.WheelsTint = info.WheelTint;

		var before = pData.WalletBalance;
		pData.WalletBalance -= cost;

		// Only update sticker-related properties on the DTO
		dto.Stickers = newStickers.Select( s => s.ToDto() ).ToList();
		dto.Tint = info.Tint;
		dto.WheelsTint = info.WheelTint;
		pData.Save();
		carData.BroadcastStickers();
	}

	//[Rpc.Host]
	public static void ChangeProperty( Component c, string propertyName, object value )
	{
		if ( c is null ) return;

		var tl = TypeLibrary.GetType( c.GetType() );
		if ( tl is null ) return;

		var prop = tl.GetProperty( propertyName );
		if ( prop is null ) return;

		var range = prop.GetCustomAttribute<RangeAttribute>();
		if ( range is not null )
			value = Math.Clamp( (float)value, range.Min, range.Max );

		prop.SetValue( c, value );

		// Broadcast the change to everyone

		// BUG - this is optimal I think, but doesn't work??
		// c.GameObject.Network.Refresh( c );
		if ( prop.HasAttribute<SyncAttribute>() )
			return;

		c.GameObject.Network.Refresh();
	}


	public const float SellPriceMultiplier = 0.7f;


	public static ulong GetSellPrice( VehicleDto dto )
	{
		var res = FindResource( dto.PrefabPath );
		if ( res is null ) return 0;
		return (ulong)(res.Price * SellPriceMultiplier);
	}


	public static void SellCar( VehicleDto dto )
	{
		var caller = Rpc.Caller;
		if ( caller is null || dto is null )
			return;

		var playerData = PlayerData.For( caller );
		if ( !playerData.IsValid() )
			return;

		var owned = playerData.FindVehicle( dto.Id );
		if ( owned is null )
			return;

		var sellPrice = GetSellPrice( owned );
		if ( sellPrice == 0 )
			return;

		RemoveCar( caller );
		//if ( ClientCars.TryGetValue( caller.Id, out var activeCar ) && activeCar.IsValid() )
		//{
		//	activeCar.EjectPassengersAndDestroy();
		//}

		playerData.RemoveVehicle( owned );
		var res = FindResource( owned.PrefabPath );
		var carName = owned.CustomName ?? res?.Name ?? "car";
		playerData.WalletBalance += sellPrice;

		playerData.Save();

		if ( CarSpawnPanel.SelectedCar?.Id == owned.Id )
			CarSpawnPanel.SelectedCar = null;

		using ( Rpc.FilterInclude( caller ) )
			Notification.BroadcastSound( $"Sold {carName} for ${sellPrice:N0}!", "", NotificationType.Success );

		Log.Info( $"{caller} sold car: {res?.Name} for ${sellPrice}" );
	}

}
