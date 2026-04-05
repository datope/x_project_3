using Sandbox.Driving;

namespace Sandbox;

public static class CarPropertiesWorkshop
{
	private static bool HasEditableProperties( Type type, PropertyDescription[] properties )
	{

		foreach ( var prop in properties )
		{
			if ( prop.HasAttribute<ClientEditableAttribute>() )
				return true;
		}

		return false;
	}
	private static void CollectProperties( Component[] components, ref List<SerializedProperty> Properties )
	{
		var firstComponent = components.First();

		var tl = TypeLibrary.GetType( firstComponent.GetType() );
		if ( tl is null ) return;

		bool hasProperties = HasEditableProperties( firstComponent.GetType(), tl.Properties );
		if ( !hasProperties ) return;

		var so = new MultiSerializedObject();

		foreach ( var component in components )
		{
			so.Add( TypeLibrary.GetSerializedObject( component ) );
		}

		so.Rebuild();

		foreach ( var desc in tl.Properties )
		{
			if ( !desc.HasAttribute<ClientEditableAttribute>() ) continue;

			Properties.Add( so.GetProperty( desc.Name ) );
		}
	}
	private static void CollectProperties( Component[] components, ref Dictionary<string, object> Properties )
	{
		var firstComponent = components.First();

		var tl = TypeLibrary.GetType( firstComponent.GetType() );
		if ( tl is null ) return;

		bool hasProperties = HasEditableProperties( firstComponent.GetType(), tl.Properties );
		if ( !hasProperties ) return;

		var so = new MultiSerializedObject();

		foreach ( var component in components )
		{
			so.Add( TypeLibrary.GetSerializedObject( component ) );
		}

		so.Rebuild();

		foreach ( var desc in tl.Properties )
		{
			if ( !desc.HasAttribute<ClientEditableAttribute>() ) continue;

			var prop = so.GetProperty( desc.Name );
			var componentType = prop.Parent.Targets.First().GetType().FullName;
			var key = $"{componentType}.{prop.Name}";
			var currentValue = prop.GetValue<object>();

			//var range = desc.GetCustomAttribute<RangeAttribute>();
			//if ( range is not null )
			//	currentValue = Math.Clamp( (float)currentValue, range.Min, range.Max );

			Properties[key] = currentValue;
		}
	}

	public static Storage.Entry Save( Car data )
	{
		var saveEntry = Storage.CreateEntry( "carproperty" );

		saveEntry.SetMeta( "author", Game.SteamId );
		saveEntry.SetMeta( "_v", 1 );
		saveEntry.SetMeta( "car", data.PrefabPath );

		Dictionary<string, object> Properties = [];
		foreach ( var c in data.Components.GetAll().Distinct().GroupBy( x => x.GetType() ) )
			CollectProperties( [.. c], ref Properties );

		saveEntry.Files.WriteJson( "properties", Properties );
		return saveEntry;
	}

	public static void Apply( Car data, Storage.Entry save )
	{
		Dictionary<string, object> load = [];
		load = save.Files.ReadJson( "properties", load );

		List<SerializedProperty> Properties = [];
		foreach ( var c in data.Components.GetAll().Distinct().GroupBy( x => x.GetType() ) )
			CollectProperties( [.. c], ref Properties );

		foreach ( var itemLoaded in load )
			foreach ( var itemCurr in Properties )
			{
				var componentType = itemCurr.Parent.Targets.First().GetType().FullName;
				var key = $"{componentType}.{itemCurr.Name}";

				if ( itemLoaded.Key == key )
					itemCurr.SetValue( itemLoaded.Value );
			}
	}

	public static void Publish( Car data )
	{
		Save( data ).Publish( new()
		{
			Title = "My best Properties",
			Description = "Try it ;)",
			Tags = null,
		} );
	}
}
