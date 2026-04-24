using System;
using System.Linq;
using Sandbox;
using Sandbox.Rendering;

/// <summary>
/// Визуал чекпойнта таймтриала: <c>cylinder_wide</c> + стрелка. Цилиндр без вращения; спрайт не билбордится (ориентация от <see cref="GameObject.WorldRotation" /> корня).
/// </summary>
[Title( "Time trial checkpoint marker" )]
[Category( "Map" )]
[Icon( "flag" )]
public sealed class TimeTrialCheckpointMarker : Component
{
	private const string DefaultModelPath = "models/map/cylinder_wide.vmdl";
	private const string DefaultArrowPng = "models/sprites/racearrow.png";

	[Property, Group( "Data" )] public string CheckpointId { get; set; } = "cp_1";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	[Property, Group( "Model" )] public string CylinderMaterialPath { get; set; } = "models/map/timetrial.vmat";

	[Property, Group( "Model" )] public float ModelScale { get; set; } = 8f;

	[Property, Group( "Icon" )] public string ArrowIconPath { get; set; } = DefaultArrowPng;

	[Property, Group( "Icon" )] public float SpriteLocalZ { get; set; } = 205f;

	[Property, Group( "Icon" )] public float SpriteWorldSize { get; set; } = 300f;

	[Property, Group( "Icon" )] public SpriteRenderer.BillboardMode BillboardMode { get; set; } = SpriteRenderer.BillboardMode.None;

	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	/// <summary> Финиш: <see cref="ModelCollider"/> по той же сетке, что и визуал (как спидтрап), без сферы 10 m. </summary>
	[Property, Group( "Trigger" )] public bool UseModelMeshTrigger { get; set; }

	private GameObject _visual;
	private GameObject _iconGo;
	private ModelRenderer _mr;
	private SpriteRenderer _spriteR;

	protected override void OnStart()
	{
		_visual = new GameObject( true, "timetrial_cp_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );
		_visual.LocalScale = ModelScale;
		_mr.Tint = Color.White.WithAlpha( 0.92f );

		ApplyCylinderMaterial();

		_iconGo = new GameObject( true, "timetrial_cp_arrow" );
		_iconGo.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_iconGo.Parent = _visual;
		_iconGo.LocalRotation = Rotation.Identity;
		_iconGo.LocalScale = 1f;

		var normalized = FileSystem.NormalizeFilename( ArrowIconPath.TrimStart( '/' ) );
		var tex = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( tex.IsValid && !tex.IsError )
		{
			_spriteR = _iconGo.Components.Create<SpriteRenderer>();
			_spriteR.Sprite = Sprite.FromTexture( tex );
			_spriteR.Size = SpriteWorldSize;
			_spriteR.Lighting = false;
			_spriteR.Shadows = false;
			_spriteR.Additive = false;
			_spriteR.Opaque = true;
			_spriteR.AlphaCutoff = 0.45f;
			_spriteR.DepthFeather = 0f;
			_spriteR.Color = Color.White;
			_spriteR.Billboard = BillboardMode;
		}
		else
		{
			Log.Warning( $"TimeTrialCheckpointMarker: could not load texture '{ArrowIconPath}'" );
		}

		if ( _iconGo.IsValid() )
			_iconGo.LocalPosition = Vector3.Up * SpriteLocalZ;

		if ( UseModelMeshTrigger && _mr is { IsValid: true, Model: { IsValid: true } } )
		{
			var col = _visual.Components.Get<BoxCollider>( FindMode.EverythingInSelf );
			if ( !col.IsValid() )
				col = _visual.Components.Create<BoxCollider>();
			
			// Подгоняем размер BoxCollider точно под размеры меша цилиндра
			col.Scale = _mr.Model.Bounds.Size;
			col.Center = _mr.Model.Bounds.Center;
			
			col.IsTrigger = true;
			_visual.Components.Create<TimeTrialFinishMeshTrigger>();
		}
	}

	protected override void OnUpdate()
	{
		if ( !_visual.IsValid() || _mr is not { IsValid: true } )
			return;

		var cam = Scene.Camera;
		var inEditorPreview = Scene.IsEditor && !Game.IsPlaying;
		var show = inEditorPreview;
		if ( !show && cam.IsValid() )
		{
			var maxSq = MaxRenderDistance * MaxRenderDistance;
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			show = distSq < maxSq;
		}

		_mr.Enabled = show;
		if ( _spriteR is { IsValid: true } )
			_spriteR.Enabled = show;

		if ( !show )
			return;

		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		if ( _iconGo.IsValid() )
			_iconGo.LocalPosition = Vector3.Up * SpriteLocalZ;
	}

	private void ApplyCylinderMaterial()
	{
		if ( string.IsNullOrWhiteSpace( CylinderMaterialPath ) )
			return;

		var path = CylinderMaterialPath.TrimStart( '/' );
		var mat = Material.Load( path );
		if ( !mat.IsValid )
		{
			Log.Warning( $"TimeTrialCheckpointMarker: could not load material '{path}'" );
			return;
		}

		if ( !_mr.Model.IsValid() || !_mr.Model.Materials.Any() )
			return;

		_mr.Materials.SetOverride( 0, mat );
	}
}
