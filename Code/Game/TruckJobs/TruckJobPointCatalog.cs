using System.Globalization;
using Sandbox;

public static class TruckJobPointCatalog
{
	/// <summary> Грубая ячейка позиции водителя: меняется при сдвиге ~на <paramref name="cellWorldUnits"/> по X/Y, чтобы списки заказов перерисовывали «км до погрузки» без каждого кадра. </summary>
	public static int LocalDriverDistanceGridHash( float cellWorldUnits = 500f )
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying )
			return 0;

		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() )
			return 0;

		var from = player.GameObject.WorldPosition;
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) && vehicle.IsValid() )
			from = vehicle.WorldPosition;

		var gx = (int)System.MathF.Floor( from.x / cellWorldUnits );
		var gy = (int)System.MathF.Floor( from.y / cellWorldUnits );
		return HashCode.Combine( gx, gy );
	}

	/// <summary> Горизонтальная дистанция от локального игрока (или его машины) до точки погрузки по каталогу; пусто если не в игре / нет игрока. </summary>
	public static string FormatHorizontalDriveDistanceToLoadingPoint( string loadingPointId )
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying )
			return "";
		if ( string.IsNullOrWhiteSpace( loadingPointId ) || !TryGetLoadingPoint( loadingPointId, out var point ) )
			return "";

		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() )
			return "";

		var from = player.GameObject.WorldPosition;
		if ( TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) && vehicle.IsValid() )
			from = vehicle.WorldPosition;

		var d = point.Position - from;
		d.z = 0f;
		return FormatHorizontalWorldUnitsAsDistance( d.Length );
	}

	private static string FormatHorizontalWorldUnitsAsDistance( float worldUnits )
	{
		var meters = worldUnits * 0.0254f;
		var inv = CultureInfo.InvariantCulture;
		if ( meters >= 1000f )
			return $"{(meters / 1000f).ToString( "0.0", inv )} km";

		return $"{MathF.Ceiling( meters ).ToString( "0", inv )} m";
	}

	public readonly record struct RoutePoint( string Id, string DisplayName, Vector3 Position, bool HasQuarryRateBonus = false );

	public static readonly RoutePoint[] LoadingPoints =
	{
		new( "truck_load_001", "Coastal Construction Site", new Vector3( -37014.5117f, 132413.109f, -14.3267345f ) ),
		new( "truck_load_002", "Rail Cargo Yard", new Vector3( 42916.7461f, 13048.3496f, -75.8880005f ) ),
		new( "truck_load_003", "Quarry", new Vector3( 25560.5898f, -89050.7734f, 739.786987f ), HasQuarryRateBonus: true )
	};

	public static readonly RoutePoint[] UnloadingPoints =
	{
		new( "truck_unload_001", "Seaport 1", new Vector3( 48528.9766f, -3843.74292f, -54.7558441f ) ),
		new( "truck_unload_002", "Seaport 2", new Vector3( 53445.6797f, 26089.5762f, 85.9913406f ) ),
		new( "truck_unload_003", "City Construction Site", new Vector3( -8481.89062f, 51024.3594f, 300.075012f ) ),
		new( "truck_unload_004", "Shopping Mall", new Vector3( -59637.7891f, 50718.8125f, 530.765991f ) ),
		new( "truck_unload_005", "Business District Construction Site", new Vector3( -24833.6211f, 80480.6562f, 360.893402f ) ),
		new( "truck_unload_006", "Bridge Construction", new Vector3( 971.652344f, 64655.3555f, 102.528999f ) ),
		new( "truck_unload_007", "Stadium", new Vector3( 8874.19043f, 125337.828f, -3.72147369f ) ),
		new( "truck_unload_008", "Coastal Construction Site", new Vector3( -39104.9453f, 129427.812f, -10.8899908f ) ),
		new( "truck_unload_009", "Ranger Station", new Vector3( -85896.9297f, -46834.1484f, 4767.52734f ) ),
		new( "truck_unload_010", "Village Construction Site", new Vector3( -25852.9668f, -99867.3438f, 3761.22266f ) )
	};

	/// <summary> Quarry — в ~3 раза реже равномерного (было ⅓, стало ¹⁄₉). </summary>
	public static RoutePoint RandomLoadingPoint()
	{
		const int quarryIndex = 2;
		var r = Random.Shared.Int( 0, 8 );
		if ( r == 0 )
			return LoadingPoints[quarryIndex];
		return LoadingPoints[(r - 1) / 4];
	}
	public static RoutePoint RandomUnloadingPoint() => UnloadingPoints[Random.Shared.Int( 0, UnloadingPoints.Length - 1 )];

	public static bool TryGetLoadingPoint( string id, out RoutePoint point )
	{
		foreach ( var candidate in LoadingPoints )
		{
			if ( candidate.Id == id )
			{
				point = candidate;
				return true;
			}
		}

		point = default;
		return false;
	}

	public static bool TryGetUnloadingPoint( string id, out RoutePoint point )
	{
		foreach ( var candidate in UnloadingPoints )
		{
			if ( candidate.Id == id )
			{
				point = candidate;
				return true;
			}
		}

		point = default;
		return false;
	}
}
