using VeloX;
using static VeloX.Transmission;

namespace Sandbox.Driving;

public sealed partial class Car : Vehicle
{
	[ClientEditable] public MaterialTypes Material { get => BodyRenderer.Attributes.GetComboEnum( "D_TYPE", MaterialTypes.Metallic ); set => BodyRenderer.Attributes.SetComboEnum( "D_TYPE", value ); }
	[ClientEditable, Range( 0, 90 )] public float MaxSteerAngle { get => ((VeloXCar)Controller).MaxSteerAngle; set => ((VeloXCar)Controller).MaxSteerAngle = value; }
	[ClientEditable, Range( -1, 1 )] public float GripOffset { get => ((VeloXCar)Controller).GripOffset; set => ((VeloXCar)Controller).GripOffset = value; }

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
		SetGlassTint( GlassTint );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		if ( !IsProxy && Controller.Driver is null )
		{
			Controller.Handbrake = 1;
			return;
		}

		if ( !Networking.IsHost )
			return;

		Controller.CanInputSwapping = true;
		Controller.Transmission.TransmissionType = TransmissionShiftType.Automatic;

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
