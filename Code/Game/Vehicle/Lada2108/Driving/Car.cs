using Lada2108;
using static Lada2108.Transmission;

namespace Lada2108.Driving;

public sealed partial class Lada2108Car : Lada2108Vehicle
{
	[RequireComponent] public Sandbox.Driving.VehicleRadio Radio { get; set; }
	[ClientEditable] public Lada2108.MaterialTypes Material { get => BodyRenderer.Attributes.GetComboEnum( "D_TYPE", Lada2108.MaterialTypes.Metallic ); set => BodyRenderer.Attributes.SetComboEnum( "D_TYPE", value ); }
	[ClientEditable, Range( 0, 90 )] public float MaxSteerAngle { get => ((Lada2108Chassis)Controller).MaxSteerAngle; set => ((Lada2108Chassis)Controller).MaxSteerAngle = value; }
	[ClientEditable, Range( -1, 1 )] public float GripOffset { get => ((Lada2108Chassis)Controller).GripOffset; set => ((Lada2108Chassis)Controller).GripOffset = value; }

	[ClientEditable, Change( nameof( OnGlassTintChanged ) )]
	public Color GlassTint { get; set; } = new Color( 0.02f, 0.02f, 0.02f, 0.7f );

	private void OnGlassTintChanged( Color _, Color newTint ) => SetGlassTint( newTint );

	public void SetGlassTint( Color tint )
	{
		BodyRenderer.Attributes.Set( "GlassTint", tint );
	}

	protected override void OnStart()
	{
		base.OnStart();
		if ( BodyRenderer.IsValid() )
			SetGlassTint( GlassTint );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		if ( !IsProxy && Controller is { IsValid: true } && Controller.Driver is null )
			return;

		// Only the host should push gearbox state over the network; offline / no lobby still needs automatic.
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( Controller is not { IsValid: true } || Controller.Transmission is not { IsValid: true } )
			return;

		Controller.CanInputSwapping = true;
		Controller.Transmission.TransmissionType = TransmissionShiftType.Automatic;
		Controller.Transmission.DNRShiftType = AutomaticTransmissionDNRShiftType.Auto;
	}

	protected override void DrawGizmos()
	{
		base.DrawGizmos();

		for ( int i = 0; i < Seats.Count; i++ )
		{
			Seat item = Seats[i];
			Gizmo.Draw.Text( (i + 1).ToString(), item.WorldTransform.Add( Vector3.Up * 50, true ) );
		}
	}
}
