using System;
using VeloxNeo.Vehicles.Kamaz;

/// <summary> Resolves tune HUD min/max/step + per-stage kW caps from <see cref="VehicleCloudId"/>. </summary>
public static class VehicleTuneHudRanges
{
	public static VehicleTuneHudRangeProfile Resolve( string vehicleId ) => (vehicleId ?? "") switch
	{
		KamazTune.VehicleId => KamazBortTuneHudRanges.Profile,
		"lada2107" => Lada2107TuneHudRanges.Profile,
		"VeloxNeo" => Lada2107TuneHudRanges.Profile,
		_ => Lada2107TuneHudRanges.Profile
	};

	public static float GetMaxPowerKwCap( string vehicleId, int stage )
	{
		var caps = Resolve( vehicleId ).MaxPowerKwByTuneStage;
		if ( caps is null || caps.Length == 0 )
			return 0f;
		stage = Math.Clamp( stage, 0, caps.Length - 1 );
		return caps[stage];
	}
}
