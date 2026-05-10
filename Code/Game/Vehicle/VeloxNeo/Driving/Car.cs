using System;
using VeloxNeo;
using VeloxNeo.Vehicles.Kamaz;
using static VeloxNeo.Transmission;

namespace VeloxNeo.Driving;

public sealed partial class VeloxNeoCar : VeloxNeoVehicle
{
	public const int LicensePlateTextMaxLength = 8;

	private string _prefabLicensePlateText = "";

	[RequireComponent] public Sandbox.Driving.VehicleRadio Radio { get; set; }
	[ClientEditable] public VeloxNeo.MaterialTypes Material { get => BodyRenderer.Attributes.GetComboEnum( "D_TYPE", VeloxNeo.MaterialTypes.Metallic ); set => BodyRenderer.Attributes.SetComboEnum( "D_TYPE", value ); }
	[ClientEditable, Range( 0, 90 )] public float MaxSteerAngle { get => ((VeloxNeoChassis)Controller).MaxSteerAngle; set => ((VeloxNeoChassis)Controller).MaxSteerAngle = value; }
	[ClientEditable, Range( -1, 1 )] public float GripOffset { get => ((VeloxNeoChassis)Controller).GripOffset; set => ((VeloxNeoChassis)Controller).GripOffset = value; }

	[Sync, ClientEditable, Change( nameof( OnLicensePlateTextChanged ) )]
	public string LicensePlateText { get; set; } = "";

	public string PrefabLicensePlateText => _prefabLicensePlateText;
	public string EffectiveLicensePlateText => string.IsNullOrWhiteSpace( LicensePlateText )
		? _prefabLicensePlateText
		: LicensePlateText;

	[Sync, ClientEditable, Change( nameof( OnBaseBodyColorChanged ) )]
	public Color BaseBodyColor { get; set; } = Color.Red;

	[Sync, ClientEditable, Change( nameof( OnGlassTintChanged ) )]
	public Color GlassTint { get; set; } = new Color( 0.0f, 0.0f, 0.0f, 0.7f );

	[Sync, ClientEditable, Change( nameof( OnBodyRoughnessChanged ) )]
	public float BodyRoughness { get; set; } = 1.65f;

	[Sync, ClientEditable, Change( nameof( OnBodyMetalnessChanged ) )]
	public float BodyMetalness { get; set; } = 0.558f;

	[Sync, ClientEditable, Change( nameof( OnWheelsRoughnessChanged ) )]
	public float WheelsRoughness { get; set; } = 1.0f;

	[Sync, ClientEditable, Change( nameof( OnWheelsMetalnessChanged ) )]
	public float WheelsMetalness { get; set; } = 0.0f;

	[Sync, ClientEditable, Change( nameof( OnBodyPaintFadeChanged ) )]
	public float BodyPaintFade { get; set; } = 0.0f;

	private void OnBaseBodyColorChanged( Color _, Color val ) => UpdateFadedBody();
	private void OnGlassTintChanged( Color _, Color newTint ) => SetGlassTint( newTint );
	private void OnBodyRoughnessChanged( float _, float val ) => UpdateFadedBody();
	private void OnBodyMetalnessChanged( float _, float val ) => UpdateFadedBody();
	private void OnWheelsRoughnessChanged( float _, float val ) => SetWheelsRoughness( val );
	private void OnWheelsMetalnessChanged( float _, float val ) => SetWheelsMetalness( val );
	private void OnBodyPaintFadeChanged( float _, float val ) => UpdateFadedBody();
	private void OnLicensePlateTextChanged( string _, string val ) => ApplyLicensePlateText( EffectiveLicensePlateText );

	public void SetLicensePlateText( string text )
	{
		var normalized = NormalizeLicensePlateText( text );
		LicensePlateText = normalized == _prefabLicensePlateText ? "" : normalized;
		ApplyLicensePlateText( EffectiveLicensePlateText );
	}

	public static string NormalizeLicensePlateText( string text )
	{
		text = (text ?? "").Trim();
		return text.Length > LicensePlateTextMaxLength
			? text[..LicensePlateTextMaxLength]
			: text;
	}

	private void CapturePrefabLicensePlateText()
	{
		foreach ( var renderer in Components.GetAll<TextRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( !renderer.IsValid() || renderer.GameObject.Name != "plate_text" )
				continue;

			_prefabLicensePlateText = NormalizeLicensePlateText( renderer.TextScope.Text );
			if ( string.IsNullOrWhiteSpace( _prefabLicensePlateText ) )
				_prefabLicensePlateText = NormalizeLicensePlateText( renderer.Text );
			return;
		}
	}

	private void ApplyLicensePlateText( string text )
	{
		text = NormalizeLicensePlateText( text );

		foreach ( var renderer in Components.GetAll<TextRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( !renderer.IsValid() || renderer.GameObject.Name != "plate_text" )
				continue;

			var scope = renderer.TextScope;
			scope.Text = text;
			renderer.TextScope = scope;
			renderer.Text = text;
		}
	}

	private bool IsBodyPaintHudMaterial( Material m )
	{
		if ( m is null || string.IsNullOrEmpty( m.Name ) )
			return false;
		if ( m.Name.Contains( "BaseColorCuzov", StringComparison.OrdinalIgnoreCase ) )
			return true;
		// Для КамАЗа красим только главный кузов material.vmat, не все материалы
		if ( KamazTune.IsMainBodyPaintMaterial( m ) )
			return true;
		return false;
	}

	private void ForEachBodyPaintHudMaterialIndex( ModelRenderer renderer, Action<int> useIndex )
	{
		if ( !renderer.IsValid() || renderer.Model == null )
			return;
		var mats = renderer.Model.Materials;
		for ( var i = 0; i < mats.Count(); i++ )
		{
			if ( !IsBodyPaintHudMaterial( mats[i] ) )
				continue;
			useIndex( i );
		}
	}

	private void UpdateFadedBody()
	{
		var fade = BodyPaintFade;
		
		// Color
		var bodyColor = TaxiMode ? TaxiBodyColor : BaseBodyColor;
		var hsv = bodyColor.ToHsv();
		hsv.Saturation = MathX.Lerp( hsv.Saturation, 0.0f, fade * 0.8f );
		hsv.Value = MathX.Lerp( hsv.Value, 0.8f, fade * 0.5f );
		var finalColor = hsv.ToColor();
		
		// Сбрасываем глобальный Tint всей модели в белый
		Color = Color.White;
		
		if ( !BodyRenderer.IsValid() || BodyRenderer.Model == null )
			return;

		var finalRough = MathX.Lerp( BodyRoughness, 2.0f, fade );
		var finalMetal = MathX.Lerp( BodyMetalness, 0.0f, fade );

		ForEachBodyPaintHudMaterialIndex( BodyRenderer, idx =>
		{
			OverrideMaterialParamAtIndex( BodyRenderer, idx, "g_vColorTint", finalColor );
			OverrideMaterialParamAtIndex( BodyRenderer, idx, "g_flRoughnessScaleFactor", finalRough );
			OverrideMaterialParamAtIndex( BodyRenderer, idx, "g_flMetalness", finalMetal );
		} );
	}

	private void OverrideMaterialParamAtIndex( ModelRenderer renderer, int materialIndex, string paramName, float val )
	{
		if ( !renderer.IsValid() || renderer.Model == null )
			return;
		var mats = renderer.Model.Materials;
		if ( (uint)materialIndex >= (uint)mats.Count() )
			return;

		var origMat = mats[materialIndex];
		var overMat = renderer.Materials.GetOverride( materialIndex );
		if ( overMat is null )
		{
			overMat = origMat.CreateCopy();
			renderer.Materials.SetOverride( materialIndex, overMat );
		}
		overMat.Set( paramName, val );
	}

	private void OverrideMaterialParamAtIndex( ModelRenderer renderer, int materialIndex, string paramName, Color val )
	{
		if ( !renderer.IsValid() || renderer.Model == null )
			return;
		var mats = renderer.Model.Materials;
		if ( (uint)materialIndex >= (uint)mats.Count() )
			return;

		var origMat = mats[materialIndex];
		var overMat = renderer.Materials.GetOverride( materialIndex );
		if ( overMat is null )
		{
			overMat = origMat.CreateCopy();
			renderer.Materials.SetOverride( materialIndex, overMat );
		}
		overMat.Set( paramName, new Vector4( val.r, val.g, val.b, val.a ) );
	}

	private void OverrideMaterialParam( ModelRenderer renderer, string matNamePart, string paramName, float val )
	{
		if ( !renderer.IsValid() || renderer.Model == null ) return;
		var origMat = System.Linq.Enumerable.FirstOrDefault( renderer.Model.Materials, x => x.Name.Contains( matNamePart, System.StringComparison.OrdinalIgnoreCase ) );
		if ( origMat == null ) return;
		int idx = renderer.Model.Materials.IndexOf( origMat );
		if ( idx < 0 ) return;

		var overMat = renderer.Materials.GetOverride( idx );
		if ( overMat == null )
		{
			overMat = origMat.CreateCopy();
			renderer.Materials.SetOverride( idx, overMat );
		}
		overMat.Set( paramName, val );
	}

	private void OverrideMaterialParam( ModelRenderer renderer, string matNamePart, string paramName, Color val )
	{
		if ( !renderer.IsValid() || renderer.Model == null ) return;
		var origMat = System.Linq.Enumerable.FirstOrDefault( renderer.Model.Materials, x => x.Name.Contains( matNamePart, System.StringComparison.OrdinalIgnoreCase ) );
		if ( origMat == null ) return;
		int idx = renderer.Model.Materials.IndexOf( origMat );
		if ( idx < 0 ) return;

		var overMat = renderer.Materials.GetOverride( idx );
		if ( overMat == null )
		{
			overMat = origMat.CreateCopy();
			renderer.Materials.SetOverride( idx, overMat );
		}
		overMat.Set( paramName, new Vector4( val.r, val.g, val.b, val.a ) );
	}

	private void OverrideMaterialParam( ModelRenderer renderer, string matNamePart, string paramName, Vector2 val )
	{
		if ( !renderer.IsValid() || renderer.Model == null ) return;
		var origMat = System.Linq.Enumerable.FirstOrDefault( renderer.Model.Materials, x => x.Name.Contains( matNamePart, System.StringComparison.OrdinalIgnoreCase ) );
		if ( origMat == null ) return;
		int idx = renderer.Model.Materials.IndexOf( origMat );
		if ( idx < 0 ) return;

		var overMat = renderer.Materials.GetOverride( idx );
		if ( overMat == null )
		{
			overMat = origMat.CreateCopy();
			renderer.Materials.SetOverride( idx, overMat );
		}
		overMat.Set( paramName, val );
	}

	public void SetGlassTint( Color tint )
	{
		OverrideMaterialParam( BodyRenderer, "steclo", "g_vColorTint", tint );
		OverrideMaterialParam( BodyRenderer, "steclo", "g_flOpacityScale", tint.a );

		// Headlights tint using the same value
		OverrideMaterialParam( BodyRenderer, "fari", "g_vColorTint", tint );
		OverrideMaterialParam( BodyRenderer, "fari", "g_flOpacityScale", tint.a );

		if ( !BodyRenderer.IsValid() || BodyRenderer.Model == null )
			return;
		var mats = BodyRenderer.Model.Materials;
		for ( var i = 0; i < mats.Count(); i++ )
		{
			if ( !KamazTune.IsGlassTintMaterial( mats[i] ) )
				continue;
			OverrideMaterialParamAtIndex( BodyRenderer, i, "g_vColorTint", tint );
			OverrideMaterialParamAtIndex( BodyRenderer, i, "g_flOpacityScale", tint.a );
		}
	}

	public void SetBodyRoughness( float val )
	{
		ForEachBodyPaintHudMaterialIndex( BodyRenderer, idx =>
			OverrideMaterialParamAtIndex( BodyRenderer, idx, "g_flRoughnessScaleFactor", val ) );
	}

	public void SetBodyMetalness( float val )
	{
		ForEachBodyPaintHudMaterialIndex( BodyRenderer, idx =>
			OverrideMaterialParamAtIndex( BodyRenderer, idx, "g_flMetalness", val ) );
	}

	public void SetWheelsRoughness( float val )
	{
		if ( WheelsRenderers == null ) return;
		foreach ( var wr in WheelsRenderers )
		{
			OverrideMaterialParam( wr, "disk", "g_flRoughnessScaleFactor", val );
			OverrideMaterialParam( wr, "Wheel", "g_flRoughnessScaleFactor", val );
			KamazTune.TryApplyHudToKamazWheelModel( wr, WheelsColor, val, WheelsMetalness );
		}
	}

	public void SetWheelsMetalness( float val )
	{
		if ( WheelsRenderers == null ) return;
		foreach ( var wr in WheelsRenderers )
		{
			OverrideMaterialParam( wr, "disk", "g_flMetalness", val );
			OverrideMaterialParam( wr, "Wheel", "g_flMetalness", val );
			KamazTune.TryApplyHudToKamazWheelModel( wr, WheelsColor, WheelsRoughness, val );
		}
	}

	protected override void OnStart()
	{
		base.OnStart();
		CapturePrefabLicensePlateText();
		ApplySpawnHealth();
		if ( BodyRenderer.IsValid() )
		{
			SetGlassTint( GlassTint );
			// Для КамАЗа не перезаписываем материалы автоматически — оставляем родные из vmdl.
			if ( VehicleCloudId.Resolve( GameObject ) != Vehicles.Kamaz.KamazTune.VehicleId )
				UpdateFadedBody();
		}
		if ( VehicleCloudId.Resolve( GameObject ) != Vehicles.Kamaz.KamazTune.VehicleId )
		{
			SetWheelsRoughness( WheelsRoughness );
			SetWheelsMetalness( WheelsMetalness );
		}
		ApplyLicensePlateText( EffectiveLicensePlateText );
		ApplyTaxiModeVisualState();
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		if ( !IsProxy && Controller is { IsValid: true } && Controller.Driver is null )
			return;

		// Only the host should push gearbox state over the network.
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		if ( Controller is not { IsValid: true } || Controller.Transmission is not { IsValid: true } )
			return;

		Controller.CanInputSwapping = true;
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
