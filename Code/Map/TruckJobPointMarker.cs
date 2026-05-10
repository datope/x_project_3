using System;
using System.Linq;
using Sandbox;
using Sandbox.Rendering;
using Sandbox.UI;

public enum TruckJobPointKind
{
	Loading,
	Unloading
}

[Title( "Truck job point marker" )]
[Category( "Map" )]
[Icon( "local_shipping" )]
public sealed class TruckJobPointMarker : Component
{
	private const string DefaultModelPath = "models/map/cylinder_wide.vmdl";
	private const string DefaultMaterialPath = "models/map/trucker.vmat";
	private const string DefaultSpritePath = "models/sprites/trucker.png";

	[Property, Sync( SyncFlags.FromHost ), Group( "Data" )] public TruckJobPointKind PointKind { get; set; } = TruckJobPointKind.Loading;
	[Property, Sync( SyncFlags.FromHost ), Group( "Data" )] public string PointId { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost ), Group( "Data" )] public string DisplayName { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost ), Group( "Data" )] public bool DebugOnly { get; set; }

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;
	[Property, Group( "Model" )] public string CylinderMaterialPath { get; set; } = DefaultMaterialPath;
	[Property, Group( "Model" )] public float ModelScale { get; set; } = 8f;

	[Property, Group( "Icon" )] public string SpritePath { get; set; } = DefaultSpritePath;
	[Property, Sync( SyncFlags.FromHost ), Group( "Icon" )] public bool EnableRuntimeMinimapIcon { get; set; }
	[Property, Group( "Icon" )] public float SpriteLocalZ { get; set; } = 170f;
	[Property, Group( "Icon" )] public float SpriteWorldSize { get; set; } = 180f;
	[Property, Group( "Icon" )] public float SpriteWorldHeight { get; set; } = 180f;
	[Property, Group( "Icon bob" )] public float IconBobAmplitude { get; set; } = 30f;
	[Property, Group( "Icon bob" )] public float IconBobSpeed { get; set; } = 1.2f;

	[Property, Group( "Spin" )] public float SpinSpeedDegPerSec { get; set; } = 20f;
	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;
	[Property, Group( "Zone" ), Title( "Radius (horizontal)" )] public float TriggerRadius { get; set; } = 175f;
	[Property, Group( "Zone" )] public float TriggerHalfHeight { get; set; } = 900f;
	[Property, Group( "Zone" ), Title( "Bounds poll (s)" )] public float BoundsPollSeconds { get; set; } = 0.1f;

	private GameObject _visual;
	private GameObject _iconObject;
	private ModelRenderer _modelRenderer;
	private SpriteRenderer _spriteRenderer;
	private MinimapIcon _minimapIcon;
	private float _yawDeg;
	private TimeSince _boundsPoll;
	private bool _cachedInZone;

	public bool IsLoadingPoint => PointKind == TruckJobPointKind.Loading;
	private bool IsSelectedNavigationTarget => TruckJobNavigationTarget.HasTarget
		&& TruckJobNavigationTarget.PointKind == PointKind
		&& TruckJobNavigationTarget.PointId == PointId;

	public static bool IsLocalPlayerTruckDriver()
	{
		if ( Application.IsDedicatedServer || Connection.Local is null )
			return false;

		var pd = PlayerData.For( Connection.Local );
		return pd is { IsValid: true } && pd.JobTitle == GameManager.TruckDriverJobTitle;
	}

	public static bool IsLocalPlayerInAnyLoadingZone( Scene scene )
	{
		if ( scene is null || !scene.IsValid() || scene.IsEditor || !Game.IsPlaying )
			return false;

		return scene.GetAllComponents<TruckJobPointMarker>()
			.Any( marker => marker is { IsValid: true, IsLoadingPoint: true } && marker.IsLocalPlayerInZone() );
	}

	public static TruckJobPointMarker GetLocalPlayerLoadingZone( Scene scene )
	{
		if ( scene is null || !scene.IsValid() || scene.IsEditor || !Game.IsPlaying )
			return null;

		return scene.GetAllComponents<TruckJobPointMarker>()
			.FirstOrDefault( marker => marker is { IsValid: true, IsLoadingPoint: true } && marker.IsLocalPlayerInZone() );
	}

	public bool IsLocalPlayerInZone()
	{
		if ( Scene.IsEditor || !Game.IsPlaying || !IsLocalPlayerTruckDriver() )
			return false;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) )
			return false;

		var root = vehicle.GameObject;
		var center = GameObject.WorldPosition;
		var pos = root.WorldPosition;
		var dx = pos.x - center.x;
		var dy = pos.y - center.y;
		var looseRadius = TriggerRadius + 520f;

		if ( dx * dx + dy * dy > looseRadius * looseRadius )
			return false;

		if ( _boundsPoll < BoundsPollSeconds )
			return _cachedInZone;

		_boundsPoll = 0;
		_cachedInZone = BoundsIntersectsVerticalCylinder( root.GetBounds(), center, TriggerRadius, TriggerHalfHeight );
		return _cachedInZone;
	}

	protected override void OnStart()
	{
		_visual = new GameObject( true, "truck_job_point_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;
		_visual.LocalScale = ModelScale;

		_modelRenderer = _visual.Components.Create<ModelRenderer>();
		_modelRenderer.Model = Model.Load( ModelPath );
		ApplyCylinderMaterial();
		CreateSprite();

		if ( EnableRuntimeMinimapIcon )
			EnsureMinimapIcon();
	}

	protected override void OnUpdate()
	{
		if ( !_visual.IsValid() || _modelRenderer is not { IsValid: true } )
			return;

		var show = Scene.IsEditor && !Game.IsPlaying;
		var cam = Scene.Camera;

		if ( !show && ShouldShowToLocalPlayer() && cam.IsValid() )
		{
			var maxSq = MaxRenderDistance * MaxRenderDistance;
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			show = distSq < maxSq;
		}

		_modelRenderer.Enabled = show;
		if ( _spriteRenderer is { IsValid: true } )
			_spriteRenderer.Enabled = show;

		if ( _minimapIcon.IsValid() )
			_minimapIcon.Enabled = ShouldShowToLocalPlayer();

		if ( !show )
			return;

		_yawDeg += SpinSpeedDegPerSec * Time.Delta;
		_visual.LocalRotation = Rotation.FromYaw( _yawDeg );
		_visual.LocalPosition = Vector3.Zero;

		if ( _iconObject.IsValid() )
		{
			var bobZ = MathF.Sin( (float)Time.Now * IconBobSpeed ) * IconBobAmplitude;
			_iconObject.LocalPosition = Vector3.Up * (SpriteLocalZ + bobZ);
		}
	}

	private static bool BoundsIntersectsVerticalCylinder( BBox bounds, Vector3 center, float radius, float halfHeight )
	{
		if ( bounds.Maxs.z < center.z - halfHeight || bounds.Mins.z > center.z + halfHeight )
			return false;

		var qx = Math.Clamp( center.x, bounds.Mins.x, bounds.Maxs.x );
		var qy = Math.Clamp( center.y, bounds.Mins.y, bounds.Maxs.y );
		var ex = center.x - qx;
		var ey = center.y - qy;
		return ex * ex + ey * ey <= radius * radius;
	}

	private void ApplyCylinderMaterial()
	{
		if ( string.IsNullOrWhiteSpace( CylinderMaterialPath ) )
			return;

		var path = CylinderMaterialPath.TrimStart( '/' );
		var material = Material.Load( path );
		if ( !material.IsValid )
		{
			Log.Warning( $"TruckJobPointMarker: could not load material '{path}'" );
			return;
		}

		if ( _modelRenderer.Model.IsValid() && _modelRenderer.Model.Materials.Any() )
			_modelRenderer.Materials.SetOverride( 0, material );
	}

	private void CreateSprite()
	{
		_iconObject = new GameObject( true, "truck_job_point_sprite" );
		_iconObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_iconObject.Parent = _visual;
		_iconObject.LocalPosition = Vector3.Up * SpriteLocalZ;
		_iconObject.LocalRotation = Rotation.Identity;
		_iconObject.LocalScale = 1f;

		var normalized = FileSystem.NormalizeFilename( SpritePath.TrimStart( '/' ) );
		var texture = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( !texture.IsValid || texture.IsError )
		{
			Log.Warning( $"TruckJobPointMarker: could not load texture '{SpritePath}'" );
			return;
		}

		_spriteRenderer = _iconObject.Components.Create<SpriteRenderer>();
		_spriteRenderer.Sprite = Sprite.FromTexture( texture );
		_spriteRenderer.Size = new Vector2( SpriteWorldSize, SpriteWorldHeight );
		_spriteRenderer.Lighting = false;
		_spriteRenderer.Shadows = false;
		_spriteRenderer.Additive = false;
		_spriteRenderer.Opaque = true;
		_spriteRenderer.AlphaCutoff = 0.45f;
		_spriteRenderer.DepthFeather = 0f;
		_spriteRenderer.Billboard = SpriteRenderer.BillboardMode.Always;
		_spriteRenderer.Color = Color.White;
	}

	private bool ShouldShowToLocalPlayer()
	{
		if ( DebugOnly )
			return true;

		if ( !IsLocalPlayerTruckDriver() )
			return false;

		if ( TruckJobSession.IsActive )
			return TruckJobSession.IsLocalUnloadingTarget( this );

		if ( TruckJobNavigationTarget.HasTarget )
			return IsSelectedNavigationTarget;

		return PointKind == TruckJobPointKind.Loading;
	}

	public bool ShouldShowMinimapIconToLocalPlayer()
	{
		return ShouldShowToLocalPlayer();
	}

	private void EnsureMinimapIcon()
	{
		_minimapIcon = Components.Get<MinimapIcon>( FindMode.EverythingInSelf );
		if ( !_minimapIcon.IsValid() )
			_minimapIcon = Components.Create<MinimapIcon>();

		_minimapIcon.IconPath = "/ui/minimap/trucker.png";
		_minimapIcon.IconScale = 1f;
		_minimapIcon.Enabled = false;

		if ( !DebugOnly && !Components.Get<TruckJobMinimapIcon>( FindMode.EverythingInSelf ).IsValid() )
			Components.Create<TruckJobMinimapIcon>();
	}
}
