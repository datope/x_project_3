using Lada2108;
using static Lada2108.Transmission;

namespace Lada2108.Driving;

public sealed partial class Lada2108Car : Lada2108Vehicle
{
	[RequireComponent] public Sandbox.Driving.VehicleRadio Radio { get; set; }
	[ClientEditable] public Lada2108.MaterialTypes Material { get => BodyRenderer.Attributes.GetComboEnum( "D_TYPE", Lada2108.MaterialTypes.Metallic ); set => BodyRenderer.Attributes.SetComboEnum( "D_TYPE", value ); }
	[ClientEditable, Range( 0, 90 )] public float MaxSteerAngle { get => ((Lada2108Chassis)Controller).MaxSteerAngle; set => ((Lada2108Chassis)Controller).MaxSteerAngle = value; }
	[ClientEditable, Range( -1, 1 )] public float GripOffset { get => ((Lada2108Chassis)Controller).GripOffset; set => ((Lada2108Chassis)Controller).GripOffset = value; }

	private Color _glassTint = new Color( 0.02f, 0.02f, 0.02f, 0.7f );
	[ClientEditable, Change( nameof( OnGlassTintChanged ) )]
	public Color GlassTint { get => _glassTint; set { _glassTint = value; SetGlassTint( value ); } }

	private Color _fariTint = new Color( 1f, 1f, 1f, 1f );
	[ClientEditable, Change( nameof( OnFariTintChanged ) )]
	public Color FariTint { get => _fariTint; set { _fariTint = value; SetFariTint( value ); } }

	private float _bodyRoughness = 1.65f;
	[ClientEditable, Change( nameof( OnBodyRoughnessChanged ) )]
	public float BodyRoughness { get => _bodyRoughness; set { _bodyRoughness = value; SetBodyRoughness( value ); } }

	private float _bodyMetalness = 0.558f;
	[ClientEditable, Change( nameof( OnBodyMetalnessChanged ) )]
	public float BodyMetalness { get => _bodyMetalness; set { _bodyMetalness = value; SetBodyMetalness( value ); } }

	private float _wheelsRoughness = 1.0f;
	[ClientEditable, Change( nameof( OnWheelsRoughnessChanged ) )]
	public float WheelsRoughness { get => _wheelsRoughness; set { _wheelsRoughness = value; SetWheelsRoughness( value ); } }

	private void OnGlassTintChanged( Color _, Color newTint ) => SetGlassTint( newTint );
	private void OnFariTintChanged( Color _, Color newTint ) => SetFariTint( newTint );
	private void OnBodyRoughnessChanged( float _, float val ) => SetBodyRoughness( val );
	private void OnBodyMetalnessChanged( float _, float val ) => SetBodyMetalness( val );
	private void OnWheelsRoughnessChanged( float _, float val ) => SetWheelsRoughness( val );

	public void SetGlassTint( Color tint )
	{
		if ( BodyRenderer.IsValid() )
			BodyRenderer.Attributes.Set( "GlassTint", tint );
	}

	public void SetFariTint( Color tint )
	{
		if ( BodyRenderer.IsValid() )
			BodyRenderer.Attributes.Set( "FariTint", tint );
	}

	public void SetBodyRoughness( float val )
	{
		if ( BodyRenderer.IsValid() )
			BodyRenderer.Attributes.Set( "BodyRoughness", val );
	}

	public void SetBodyMetalness( float val )
	{
		if ( BodyRenderer.IsValid() )
			BodyRenderer.Attributes.Set( "BodyMetalness", val );
	}

	public void SetWheelsRoughness( float val )
	{
		if ( WheelsRenderers == null ) return;
		foreach ( var wr in WheelsRenderers )
		{
			if ( wr.IsValid() )
				wr.Attributes.Set( "WheelRoughness", val );
		}
	}

	protected override void OnStart()
	{
		base.OnStart();
		if ( BodyRenderer.IsValid() )
		{
			SetGlassTint( GlassTint );
			SetFariTint( FariTint );
			SetBodyRoughness( BodyRoughness );
			SetBodyMetalness( BodyMetalness );
		}
		SetWheelsRoughness( WheelsRoughness );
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
