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

	/// <summary> Сколько пропов (моделей) надо погрузить — для UI. </summary>
	public int PropCount { get; set; }

	/// <summary> Расстояние «до точки сдачи» в км (заглушка для UI до карты). </summary>
	public float DistanceKm { get; set; }

	/// <summary> Награда в долларах. </summary>
	public long Payout { get; set; }

	/// <summary> Хост-локальное Time.Now, после которого заказ заменится. </summary>
	public float ExpiresAtHost { get; set; }
}

/// <summary>
/// Простой каталог типов грузов — позже заменится на реальные модели/иконки.
/// </summary>
public static class TruckCargoCatalog
{
	public readonly record struct CargoEntry( string Id, string Name, int MinProps, int MaxProps, long PricePerProp );

	public static readonly CargoEntry[] All =
	{
		new( "wood",        "Wooden Planks",   8, 18, 90 ),
		new( "steel",       "Steel Beams",     4, 10, 260 ),
		new( "cement",      "Cement Bags",    10, 24, 110 ),
		new( "fuel",        "Fuel Barrels",    6, 14, 320 ),
		new( "furniture",   "Furniture",       3,  8, 380 ),
		new( "crates",      "Wooden Crates",   8, 20, 120 ),
		new( "pipes",       "Concrete Pipes",  4,  9, 290 ),
		new( "hay",         "Hay Bales",      12, 26,  70 ),
		new( "electronics", "Electronics",     2,  6, 720 ),
		new( "tires",       "Truck Tires",     6, 12, 200 ),
	};

	public static CargoEntry RandomEntry() => All[Random.Shared.Int( 0, All.Length - 1 )];

	public static CargoEntry FindById( string id )
	{
		foreach ( var e in All )
		{
			if ( e.Id == id ) return e;
		}
		return All[0];
	}
}
