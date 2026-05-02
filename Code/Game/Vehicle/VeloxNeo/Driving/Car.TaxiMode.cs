using System.Linq;

namespace VeloxNeo.Driving;

public sealed partial class VeloxNeoCar
{
	private const string TaxiSignModelPath = "models/carobjects/taxisign.vmdl";
	private const string TaxiCheckerTexturePath = "models/carobjects/mats/taxi_checkers.png";
	private const string TaxiVisualRootName = "__taxi_mode_visuals";

	private static readonly Color TaxiBodyColor = new( 1.0f, 0.78f, 0.0f, 1.0f );
	private static readonly Vector2 TaxiCheckerSize = new( 56f, 18f );

	private static Sprite _taxiCheckerSprite;

	private GameObject _taxiVisualRoot;
	private Color _preTaxiBodyColor;
	private bool _hasPreTaxiBodyColor;

	[Sync, Change( nameof( OnTaxiModeChanged ) )]
	public bool TaxiMode { get; private set; }

	public void SetTaxiMode( bool enabled )
	{
		if ( enabled == TaxiMode )
		{
			ApplyTaxiModeVisualState();
			return;
		}

		if ( enabled )
		{
			_preTaxiBodyColor = BaseBodyColor;
			_hasPreTaxiBodyColor = true;
			BaseBodyColor = TaxiBodyColor;
		}
		else if ( _hasPreTaxiBodyColor )
		{
			BaseBodyColor = _preTaxiBodyColor;
		}

		TaxiMode = enabled;
		ApplyTaxiModeVisualState();
	}

	private void OnTaxiModeChanged( bool oldValue, bool newValue )
	{
		ApplyTaxiModeVisualState();
	}

	private void ApplyTaxiModeVisualState()
	{
		if ( TaxiMode )
		{
			EnsureTaxiVisuals();
			return;
		}

		DestroyTaxiVisuals();
	}

	private void EnsureTaxiVisuals()
	{
		if ( _taxiVisualRoot.IsValid() )
			return;

		DestroyNamedTaxiVisuals();

		_taxiVisualRoot = new GameObject( true, TaxiVisualRootName );
		_taxiVisualRoot.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_taxiVisualRoot.Parent = GameObject;
		_taxiVisualRoot.LocalPosition = Vector3.Zero;
		_taxiVisualRoot.LocalRotation = Rotation.Identity;
		_taxiVisualRoot.LocalScale = 1f;

		CreateTaxiSignVisual();
		CreateTaxiCheckerSprite( "taxi_checkers_left", new Vector3( 10f, -45.2000008f, -5f ), new Rotation( 0f, 0f, 0.707106769f, 0.707106769f ), new Vector3( 1f, 1f, 3f ) );
		CreateTaxiCheckerSprite( "taxi_checkers_right", new Vector3( 10f, 45.2000008f, -5f ), new Rotation( 0f, 0f, -0.707106769f, 0.707106769f ), new Vector3( 1f, 1f, 3f ) );
	}

	private void CreateTaxiSignVisual()
	{
		var sign = new GameObject( true, "taxi_sign" );
		sign.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		sign.Parent = _taxiVisualRoot;
		sign.LocalPosition = new Vector3( 0f, 0f, 40f );
		sign.LocalRotation = new Rotation( 0f, 0f, 0.707106769f, 0.707106769f );
		sign.LocalScale = 1f;

		var renderer = sign.Components.Create<ModelRenderer>();
		renderer.Model = Model.Load( TaxiSignModelPath );
		renderer.Tint = Color.White;
	}

	private void CreateTaxiCheckerSprite( string name, Vector3 localPosition, Rotation localRotation, Vector3 localScale )
	{
		var sprite = GetTaxiCheckerSprite();
		if ( sprite is null )
			return;

		var spriteObject = new GameObject( true, name );
		spriteObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		spriteObject.Parent = _taxiVisualRoot;
		spriteObject.LocalPosition = localPosition;
		spriteObject.LocalRotation = localRotation;
		spriteObject.LocalScale = localScale;

		var renderer = spriteObject.Components.Create<SpriteRenderer>();
		renderer.Sprite = sprite;
		renderer.Size = TaxiCheckerSize;
		renderer.Billboard = SpriteRenderer.BillboardMode.None;
		renderer.Lighting = false;
		renderer.Shadows = false;
		renderer.Opaque = true;
		renderer.AlphaCutoff = 0.2f;
		renderer.DepthFeather = 0f;
		renderer.Color = Color.White;
	}

	private static Sprite GetTaxiCheckerSprite()
	{
		if ( _taxiCheckerSprite is not null )
			return _taxiCheckerSprite;

		var normalized = FileSystem.NormalizeFilename( TaxiCheckerTexturePath.TrimStart( '/' ) );
		var texture = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( !texture.IsValid || texture.IsError )
		{
			Log.Warning( $"taximode: could not load checker texture '{TaxiCheckerTexturePath}'" );
			return null;
		}

		_taxiCheckerSprite = Sprite.FromTexture( texture );
		return _taxiCheckerSprite;
	}

	private void DestroyTaxiVisuals()
	{
		if ( _taxiVisualRoot.IsValid() )
		{
			_taxiVisualRoot.Destroy();
			_taxiVisualRoot = null;
		}

		DestroyNamedTaxiVisuals();
	}

	private void DestroyNamedTaxiVisuals()
	{
		foreach ( var child in GameObject.Children.ToArray() )
		{
			if ( child.IsValid() && child.Name == TaxiVisualRootName )
				child.Destroy();
		}
	}
}
