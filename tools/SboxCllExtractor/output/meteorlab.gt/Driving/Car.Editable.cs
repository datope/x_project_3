using Sandbox.Database.Dto;
using static VeloX.Differential;

namespace Sandbox.Driving;

public sealed partial class Car
{

	[Saved, Sync, ClientEditable, Range( -1, 1 ), Property, Group( "Suspension" ), Change( nameof( OnSuspensionLengthChanged ) )]
	public float SuspensionLength { get; set; }

	private void OnSuspensionLengthChanged( float _, float value ) => SetSuspensionLength( value );

	public void SetSuspensionLength( float length )
	{
		UpdateSuspension();
	}

	[Saved, Sync, ClientEditable, Range( 0.9f, 1.1f ), Property, Group( "Suspension" ), Change( nameof( OnSuspensionStiffnessChanged ) )]
	public float SuspensionStiffness { get; set; } = 1;

	private void OnSuspensionStiffnessChanged( float _, float value ) => SetSuspensionStiffness( value );

	public void SetSuspensionStiffness( float stiffness )
	{
		UpdateSuspension();
	}

	[Saved, Sync, ClientEditable, Range( -0.3f, 0.3f ), Property, Group( "Suspension" ), Change( nameof( OnSuspensionOffsetChanged ) )]
	public float SuspensionOffset { get; set; }

	private void OnSuspensionOffsetChanged( float _, float value ) => SetSuspensionOffset( value );

	public void SetSuspensionOffset( float offset )
	{
		UpdateSuspension();
	}

	[Saved, Sync, ClientEditable, Range( 0.8f, 1.2f ), Property, Group( "Mass" ), Change( nameof( OnMassChanged ) )]
	public float Mass { get; set; }

	private void OnMassChanged( float _, float value ) => SetMass( value );

	public void SetMass( float mass )
	{
		Controller.OffsetMass = mass;
	}

	[Saved, Sync, ClientEditable, Range( -0.5f, 0.5f ), Property, Group( "Mass" ), Change( nameof( OnMassCenterXChanged ) )]
	public float MassCenterX { get; set; }

	private void OnMassCenterXChanged( float _, float value ) => SetMassCenterX( value );

	public void SetMassCenterX( float centerX )
	{
		UpdateMassCenter();
	}

	[Saved, Sync, ClientEditable, Range( -0.2f, 0.2f ), Property, Group( "Mass" ), Change( nameof( OnMassCenterZChanged ) )]
	public float MassCenterZ { get; set; }

	private void OnMassCenterZChanged( float _, float value ) => SetMassCenterZ( value );

	public void SetMassCenterZ( float centerZ )
	{
		UpdateMassCenter();
	}

	[Saved, Sync, ClientEditable, Range( -0.15f, 0.15f ), Property, Group( "Traction" ), Change( nameof( OnGripOffsetChanged ) )]
	public float GripOffset { get; set; }

	private void OnGripOffsetChanged( float _, float value ) => SetGripOffset( value );

	public void SetGripOffset( float offset )
	{
		Controller.GripOffset = offset;
	}

	[Saved, Sync, ClientEditable, Range( -10f, 10f ), Property, Group( "Steering" ), Change( nameof( OnMaxSteerAngleChanged ) )]
	public float MaxSteerAngle { get; set; }

	private void OnMaxSteerAngleChanged( float _, float value ) => SetMaxSteerAngle( value );

	public void SetMaxSteerAngle( float angle )
	{
		Controller.SteerAngleOffset = angle;
	}

	[Saved, Sync, ClientEditable, Range( -45f, 45f ), Property, Group( "Steering" ), Change( nameof( OnCasterChanged ) )]
	public float Caster { get; set; }

	private void OnCasterChanged( float _, float value ) => SetCaster( value );

	public void SetCaster( float caster )
	{
		Controller.Caster = caster;
	}

	public void UpdateSuspension()
	{
		foreach ( var item in Controller.Wheels )
		{
			if ( item.IsFront )
				item.LengthOffset = SuspensionLength + SuspensionOffset;
			else
				item.LengthOffset = SuspensionLength - SuspensionOffset;
			item.StiffnessOffset = SuspensionStiffness;
		}
	}

	private void UpdateMassCenter()
	{
		Controller?.Body.MassCenterOverride = Controller.InitMassCenter + new Vector3( MassCenterX, 0, MassCenterZ ) * 10f;
	}

	public void FromDto( VehicleDto dto )
	{
		InventoryId = dto.Id;

		// Auto-map all [Saved] properties (colors, suspension, steering, horn, dirt, etc.)
		VehiclePersistence.Load( this, dto );

		// Complex types that require manual conversion
		TuningLevels = dto.TuningLevels.ToNetDictionary() ?? [];
		EquippedTire = dto.EquippedTire;

		Stickers = dto.Stickers?.Select( Sticker.FromDto ).Where( s => s is not null ).ToList().ToNetList() ?? [];
	}

	/// <summary>
	/// Writes the current car state into an existing <see cref="VehicleDto"/> in-place.
	/// Does not touch <see cref="VehicleDto.Id"/> or <see cref="VehicleDto.CustomName"/>.
	/// </summary>
	public void SaveTo( VehicleDto dto )
	{
		dto.PrefabPath = PrefabPath;

		// Auto-map all [Saved] properties
		VehiclePersistence.Save( this, dto );

		// Complex types that require manual conversion
		dto.TuningLevels = TuningLevels.ToRegularDictionary();
		dto.EquippedTire = EquippedTire;
		dto.Stickers = Stickers?.Where( s => s is not null ).Select( s => s.ToDto() ).ToList() ?? [];
	}

	/// <summary>
	/// Creates a new <see cref="VehicleDto"/> snapshot of the current car state.
	/// </summary>
	public VehicleDto ToDto()
	{
		var dto = new VehicleDto { Id = InventoryId };
		SaveTo( dto );
		return dto;
	}

	/// <summary>
	/// Persists the current car state to the owner's inventory and saves player data.
	/// </summary>
	public void SaveToInventory()
	{
		var pData = PlayerData.For( Owner );
		if ( !pData.IsValid() ) return;

		var dto = pData.FindVehicle( InventoryId );
		if ( dto is null ) return;

		SaveTo( dto );
		pData.Save();
	}
}
