using Sandbox.Database.Dto;
using VeloX;
using static VeloX.Differential;

namespace Sandbox.Driving;

public sealed partial class Car
{
	[Property, Group( "Customs" ), Sync] public NetDictionary<TuningType, int> TuningLevels { get; set; } = [];
	[Saved, ClientEditable, Range( 0, 1f ), Property, Group( "Traction" ), Change( nameof( OnTurboBoostChanged ) ), Sync]
	public float TurboBoost { get; set; }

	private void OnTurboBoostChanged( float oldValue, float newValue ) => UpdateTurboPower();
	private void UpdateTurboPower()
	{
		float engineLvl = Math.Clamp( TuningLevels.GetValueOrDefault( TuningType.Engine, 0 ), 0, 5 );
		Controller.Engine.PowerMult = 1f + (engineLvl * 0.1f) * TurboBoost;
	}

	[Saved, Property, Group( "Customs" ), Sync, Change( nameof( OnDifferentialTypeChanged ) )]
	public DifferentialType DifferentialType { get; set; }

	private void OnDifferentialTypeChanged( DifferentialType _, DifferentialType value ) => SetDifferentialType( value );

	public void SetDifferentialType( DifferentialType type )
	{
		Controller.Differential.Type = type;
	}

	[Saved, Property, Group( "Customs" ), Sync, Change( nameof( OnEquippedTireChanged ) )]
	public TireType EquippedTire { get; set; } = TireType.Default;

	private void OnEquippedTireChanged( TireType _, TireType value ) => ApplyTires( value );

	private static readonly Dictionary<TireType, string> TirePaths = new()
	{
		[TireType.Default] = "frictions/default.tire",
		[TireType.Sport] = "frictions/sport.tire",
		[TireType.Performance] = "frictions/performance.tire",
		[TireType.Drift] = "frictions/drift.tire",
		[TireType.Comfort] = "frictions/comfort.tire",
		[TireType.OffRoad] = "frictions/offroad.tire",
		[TireType.AllTerrain] = "frictions/allterrain.tire",
		[TireType.Economy] = "frictions/economy.tire",
	};

	public static TirePreset GetTirePreset( TireType type )
	{
		if ( TirePaths.TryGetValue( type, out var path ) )
			return ResourceLibrary.Get<TirePreset>( path );
		return TirePreset.Default;
	}

	public void ApplyTires( TireType type )
	{
		var controller = Controller;
		if ( !controller.IsValid() ) return;

		var preset = GetTirePreset( type );
		foreach ( var wheel in controller.Wheels )
			wheel.Tire = preset;
	}

	private float _baseFrontalCd = -1f;

	public void ApplyTuningToVehicle()
	{
		var controller = Controller;

		if ( !controller.IsValid() ) return;

		var engine = controller.Engine;
		var transmission = controller.Transmission;
		//var brakes = controller.Brakes; // Assuming BrakeController or similar

		float engineLvl = Math.Clamp( TuningLevels.GetValueOrDefault( TuningType.Engine, 0 ), 0, 5 );
		float turbolvl = Math.Clamp( TuningLevels.GetValueOrDefault( TuningType.Turbo, 0 ), 0, 5 );
		float aeroLvl = Math.Clamp( TuningLevels.GetValueOrDefault( TuningType.Aero, 0 ), 0, 5 );
		//float brakeLvl = TuningLevels.GetValueOrDefault( TuningType.Brakes, 0 );

		// Engine: Increase peak power/torque by 10% per level (max +50% at lvl 5)
		engine.PowerMult = 1f + (engineLvl * 0.1f) * TurboBoost;
		engine.RPMMult = 1f + (turbolvl * 0.05f);

		// Aero: Reduce frontal drag coefficient by 5% per level (max -25% at lvl 5)
		if ( _baseFrontalCd < 0 )
			_baseFrontalCd = controller.FrontalCd;
		controller.FrontalCd = _baseFrontalCd * (1f - aeroLvl * 0.05f);

		// Tires
		ApplyTires( EquippedTire );

		// Transmission: Decrease shift time by 5% per level (faster shifts)
		//float shiftMult = 1f - (transLvl * 0.1f); // e.g., lvl 5: 75% of base shift time
		//transmission.ShiftDuration = baseShiftDuration * shiftMult;

	}


}
