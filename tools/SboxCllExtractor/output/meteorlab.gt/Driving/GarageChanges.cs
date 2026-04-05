using Sandbox.Database.Dto;
using Sandbox.Driving;

namespace Sandbox;

public record struct GarageChanges
{

	private float SuspensionLength { get; set; }
	private float SuspensionStiffness { get; set; }
	private float Mass { get; set; }
	private float MassCenterX { get; set; }
	private float MassCenterZ { get; set; }
	private float GripOffset { get; set; }
	private float SuspensionOffset { get; set; }
	private float TurboBoost { get; set; }
	private float MaxSteerAngle { get; set; }

	public GarageChanges( Car data ) : this()
	{
		SuspensionLength = data.SuspensionLength;
		SuspensionStiffness = data.SuspensionStiffness;
		Mass = data.Mass;
		MassCenterX = data.MassCenterX;
		MassCenterZ = data.MassCenterZ;
		GripOffset = data.GripOffset;
		SuspensionOffset = data.SuspensionOffset;
		TurboBoost = data.TurboBoost;
		MaxSteerAngle = data.MaxSteerAngle;
	}

	public readonly void Apply( Car data )
	{
		data.SuspensionLength = SuspensionLength;
		data.SuspensionStiffness = SuspensionStiffness;
		data.Mass = Mass;
		data.MassCenterX = MassCenterX;
		data.MassCenterZ = MassCenterZ;
		data.GripOffset = GripOffset;
		data.SuspensionOffset = SuspensionOffset;
		data.TurboBoost = TurboBoost;
		data.MaxSteerAngle = MaxSteerAngle;
	}
	public readonly void Apply( VehicleDto data )
	{
		data.SuspensionLength = SuspensionLength;
		data.SuspensionStiffness = SuspensionStiffness;
		data.Mass = Mass;
		data.MassCenterX = MassCenterX;
		data.MassCenterZ = MassCenterZ;
		data.GripOffset = GripOffset;
		data.SuspensionOffset = SuspensionOffset;
		data.TurboBoost = TurboBoost;
		data.MaxSteerAngle = MaxSteerAngle;
	}
}
