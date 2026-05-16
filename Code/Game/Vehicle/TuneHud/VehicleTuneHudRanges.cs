using System;
using VeloxNeo.Vehicles.Kamaz;

/// <summary> Resolves tune HUD min/max/step + per-stage kW caps from <see cref="VehicleCloudId"/>. </summary>
public static class VehicleTuneHudRanges
{
	/// <summary> Same factor as Sandbox engine dyno CSV import: hp × 0.746 = kW. </summary>
	public const float KilowattsPerMetricHorsepower = 0.746f;

	/// <summary> Tune HUD power slider step in metric hp (maps to kW via <see cref="KilowattsPerMetricHorsepower"/>). </summary>
	public const float PowerSliderHorsepowerStep = 10f;

	public static float KilowattsToHorsepower( float kilowatts ) => kilowatts / KilowattsPerMetricHorsepower;

	public static float HorsepowerToKilowatts( float horsepower ) => horsepower * KilowattsPerMetricHorsepower;

	/// <summary> Rounds power to the nearest 10 metric hp (for HUD stage caps and slider grid). </summary>
	public static float RoundKilowattsToNearestTenHorsepower( float kilowatts ) =>
		HorsepowerToKilowatts( MathF.Round( KilowattsToHorsepower( kilowatts ) / 10f ) * 10f );

	public static VehicleTuneHudRangeProfile Resolve( string vehicleId ) => (vehicleId ?? "") switch
	{
		KamazTune.VehicleId => KamazBortTuneHudRanges.Profile,
		"lada2107" => Lada2107TuneHudRanges.Profile,
		"VeloxNeo" => Lada2107TuneHudRanges.Profile,
		_ => Lada2107TuneHudRanges.Profile
	};

	public static float GetMaxPowerKwMinHud( string vehicleId ) =>
		RoundKilowattsToNearestTenHorsepower( Resolve( vehicleId ).Powertrain.MaxPowerKwMin );

	public static float GetMaxPowerKwCap( string vehicleId, int stage )
	{
		var caps = Resolve( vehicleId ).MaxPowerKwByTuneStage;
		if ( caps is null || caps.Length == 0 )
			return 0f;
		stage = Math.Clamp( stage, 0, caps.Length - 1 );
		return RoundKilowattsToNearestTenHorsepower( caps[stage] );
	}
}
