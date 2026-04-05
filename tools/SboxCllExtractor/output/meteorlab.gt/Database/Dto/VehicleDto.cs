using static VeloX.Differential;

namespace Sandbox.Database.Dto;

public class VehicleDto
{
	public int SchemaVersion { get; set; } = 1;
	public Guid Id { get; set; } = Guid.NewGuid();
	public string PrefabPath { get; set; }
	public string CustomName { get; set; }
	public CarLicense License { get; set; }
	public Color Tint { get; set; } = Color.White;
	public Color WheelsTint { get; set; } = Color.White;
	public Color GlassTint { get; set; } = new Color( 0.02f, 0.02f, 0.02f, 0.7f );
	public MaterialTypes? Material { get; set; } = MaterialTypes.Metallic;
	public Dictionary<TuningType, int> TuningLevels { get; set; } = [];
	public List<StickerDto> Stickers { get; set; } = [];
	public string Horn { get; set; } = "sounds/horns/car_horn_med_9.vsnd";
	public DifferentialType? DifferentialType { get; set; } = VeloX.Differential.DifferentialType.Open;
	public TireType EquippedTire { get; set; } = TireType.Default;

	public float SuspensionLength { get; set; }
	public float SuspensionStiffness { get; set; } = 1;
	public float Mass { get; set; } = 1;
	public float MassCenterX { get; set; }
	public float MassCenterZ { get; set; }
	public float GripOffset { get; set; }
	public float SuspensionOffset { get; set; }
	public float TurboBoost { get; set; } = 1;
	public float MaxSteerAngle { get; set; }
	public float Caster { get; set; } = 25;
	public float DirtAmount { get; set; }


	public int GetTuningLevel( TuningType type )
	{
		if ( TuningLevels is null ) return 0;
		return TuningLevels.TryGetValue( type, out var lvl ) ? lvl : 0;
	}

	public override int GetHashCode()
	{
		return Id.GetHashCode();
	}


	public override bool Equals( object obj )
	{
		return obj is VehicleDto dto && Equals( dto );
	}

	public bool Equals( VehicleDto other )
	{
		return Id == other.Id;
	}


}
