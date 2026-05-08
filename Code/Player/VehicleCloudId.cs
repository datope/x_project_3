using Sandbox;

/// <summary> Stable slug per prefab for cloud vehicle_tunes / vehicle_dragy keys. </summary>
public static class VehicleCloudId
{
	/// <summary> Root vehicle GameObject name > id (e.g. Lada2107New > lada2107new). </summary>
	public static string Resolve( GameObject root )
	{
		if ( root is null || !root.IsValid() )
			return "unknown";

		var n = root.Name ?? "";
		if ( string.Equals( n, "KamazBort", StringComparison.OrdinalIgnoreCase ) )
			return "kamaz_bort";
		if ( n.Contains( "2107" ) && !n.Contains( "2108" ) ) return "lada2107";
		if ( n.Contains( "2108" ) ) return "VeloxNeo";

		var s = n.ToLowerInvariant().Replace( " ", "_" );
		return string.IsNullOrEmpty( s ) ? "unknown" : s;
	}
}
