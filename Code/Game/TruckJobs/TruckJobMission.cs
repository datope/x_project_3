using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandbox;

/// <summary>
/// Один грузовой заказ. Хост генерирует, клиенты получают через <see cref="TruckJobBoard.MissionsJson"/>.
/// </summary>
public sealed class TruckJobMission
{
	/// <summary> Стабильный id для клика «забрать», sync, поиска. </summary>
	public Guid Id { get; set; } = Guid.NewGuid();

	/// <summary> Идентификатор груза в каталоге (см. <see cref="TruckCargoCatalog"/>). </summary>
	public string CargoId { get; set; } = "";

	/// <summary> Человекочитаемое имя (можно показывать без локали). </summary>
	public string CargoName { get; set; } = "";

	/// <summary> Spawnmenu ident/model source for the cargo prop. </summary>
	public string CargoIdent { get; set; } = "";

	/// <summary> Сколько пропов (моделей) надо погрузить — для UI. </summary>
	public int PropCount { get; set; }

	/// <summary> Размер партии груза (UI мини-панели). </summary>
	public TruckCargoSize CargoSize { get; set; } = TruckCargoSize.Medium;

	public string LoadingPointId { get; set; } = "";
	public string LoadingPointName { get; set; } = "";
	public string UnloadingPointId { get; set; } = "";
	public string UnloadingPointName { get; set; } = "";

	/// <summary> Route distance in kilometers, computed from loading/unloading world positions. </summary>
	public float DistanceKm { get; set; }

	public int BaseRatePerKm { get; set; }
	public bool IsIllegal { get; set; }
	public bool HasFailurePenalty { get; set; }
	public long FailurePenalty { get; set; }
	public bool HasTimeLimit { get; set; }
	public int DeliveryTimeLimitSeconds { get; set; }
	public float CargoRewardMultiplier { get; set; } = 1f;
	public float SuccessMultiplier { get; set; } = 1f;
	public float TimeLimitMultiplier { get; set; } = 1f;
	public float QuietRouteMultiplier { get; set; } = 1f;

	/// <summary> Estimated reward for clean delivery with average taxi-style speed coefficient. </summary>
	public long Payout { get; set; }

	/// <summary> Хост-локальное Time.Now, после которого заказ заменится. </summary>
	public float ExpiresAtHost { get; set; }
}

public enum TruckCargoSize
{
	Small,
	Medium,
	Large
}

public static class TruckCargoCatalog
{
	public readonly record struct CargoEntry(
		string Id,
		string Name,
		string Ident,
		TruckCargoSize Size,
		float RewardMultiplier = 1f,
		bool IsIllegal = false );

	public static readonly CargoEntry[] All =
	{
		new( "explosive_barrels", "Explosive Barrels", "facepunch.oildrumexplosive", TruckCargoSize.Medium, 2f ),
		new( "watermelons", "Watermelons", "facepunch.watermelon", TruckCargoSize.Small, 1.75f ),
		new( "giant_watermelon", "Giant Watermelon", "facepunch.watermelon", TruckCargoSize.Large, 2f ),
		new( "tool_chests", "Tool Chests", "facepunch.toolchest", TruckCargoSize.Medium ),
		new( "cabinets", "Cabinets", "facepunch.cabinet_a3", TruckCargoSize.Medium ),
		new( "wooden_chairs", "Wooden Chairs", "facepunch.wooden_chair_a", TruckCargoSize.Small ),
		new( "water_drums", "Water Drums", "facepunch.water_drum_01", TruckCargoSize.Medium ),
		new( "wheelbarrows", "Wheelbarrows", "facepunch.metalwheelbarrow", TruckCargoSize.Medium ),
		new( "hoovers", "Hoovers", "facepunch.hoovera", TruckCargoSize.Small ),
		new( "washing_machines", "Washing Machines", "facepunch.washingmachine", TruckCargoSize.Medium ),
		new( "human_bodies", "Human Bodies", "fpopium.crackhead_02", TruckCargoSize.Medium, 1.5f, true ),
		new( "moose_bodies", "Moose Bodies", "fish.moose", TruckCargoSize.Large, 1.5f, true ),
		new( "ladas", "Lada", "xcars/2107new/2107body.vmdl", TruckCargoSize.Large ),
		new( "forklifts", "Forklifts", "starblue.forklifttruck", TruckCargoSize.Large )
	};

	public static CargoEntry RandomEntry() => All[Random.Shared.Int( 0, All.Length - 1 )];

	public static int RandomPropCount( TruckCargoSize size ) => size switch
	{
		TruckCargoSize.Small => Random.Shared.Int( 5, 10 ),
		TruckCargoSize.Medium => Random.Shared.Int( 2, 4 ),
		_ => 1
	};

	public static CargoEntry FindById( string id )
	{
		foreach ( var e in All )
		{
			if ( e.Id == id ) return e;
		}
		return All[0];
	}
}
