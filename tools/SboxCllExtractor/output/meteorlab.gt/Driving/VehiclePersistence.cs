using Sandbox.Database.Dto;

namespace Sandbox.Driving;

/// <summary>
/// Handles automatic property mapping between <see cref="Car"/> and <see cref="VehicleDto"/>
/// for all properties marked with <see cref="SavedAttribute"/>.
/// Complex types (NetDictionary, NetList&lt;Sticker&gt;) are handled manually in
/// <see cref="Car.FromDto"/> / <see cref="Car.SaveTo"/>.
/// </summary>
public static class VehiclePersistence
{
	private record struct PropertyMapping( PropertyDescription CarProp, PropertyDescription DtoProp );

	private static List<PropertyMapping> _mappings;

	private static void EnsureMappings()
	{
		if ( _mappings is not null ) return;
		_mappings = [];

		var carDesc = TypeLibrary.GetType<Car>();
		var dtoDesc = TypeLibrary.GetType<VehicleDto>();

		if ( carDesc is null || dtoDesc is null )
		{
			Log.Warning( "VehiclePersistence: TypeLibrary descriptors not available" );
			return;
		}

		foreach ( var carProp in carDesc.Properties )
		{
			var saved = carProp.GetCustomAttribute<SavedAttribute>();
			if ( saved is null ) continue;

			var dtoName = saved.Name ?? carProp.Name;
			var dtoProp = dtoDesc.GetProperty( dtoName );

			if ( dtoProp is null )
			{
				Log.Warning( $"VehiclePersistence: [Saved] property '{carProp.Name}' has no matching VehicleDto property '{dtoName}'" );
				continue;
			}

			_mappings.Add( new( carProp, dtoProp ) );
		}
	}

	/// <summary>
	/// Copies all <see cref="SavedAttribute"/>-marked properties from a <see cref="VehicleDto"/> to a <see cref="Car"/>.
	/// </summary>
	public static void Load( Car car, VehicleDto dto )
	{
		EnsureMappings();

		foreach ( var map in _mappings )
		{
			try
			{
				var value = map.DtoProp.GetValue( dto );

				// Nullable → non-nullable: keep Car default when DTO value is null.
				if ( value is null && map.CarProp.PropertyType.IsValueType )
					continue;

				map.CarProp.SetValue( car, value );
			}
			catch ( Exception ex )
			{
				Log.Warning( $"VehiclePersistence.Load: '{map.CarProp.Name}': {ex.Message}" );
			}
		}
	}

	/// <summary>
	/// Copies all <see cref="SavedAttribute"/>-marked properties from a <see cref="Car"/> to a <see cref="VehicleDto"/>.
	/// </summary>
	public static void Save( Car car, VehicleDto dto )
	{
		EnsureMappings();

		foreach ( var map in _mappings )
		{
			try
			{
				var value = map.CarProp.GetValue( car );
				map.DtoProp.SetValue( dto, value );
			}
			catch ( Exception ex )
			{
				Log.Warning( $"VehiclePersistence.Save: '{map.CarProp.Name}': {ex.Message}" );
			}
		}
	}
}
