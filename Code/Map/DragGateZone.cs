using Sandbox;
using Sandbox.Rendering;
using VeloxNeo;

/// <summary> Local drag checkpoint gate: speedtrap frame visuals + trigger collider, with optional finish sprite. </summary>
[Title( "Drag gate zone" )]
[Category( "Map" )]
[Icon( "sports_score" )]
public sealed class DragGateZone : Component, Component.ITriggerListener
{
	private const string DefaultModelPath = "models/map/drag_gate.vmdl";
	private const string DefaultFinishSpritePath = "models/sprites/finish.png";

	[Property, Group( "Data" )] public int GateIndex { get; set; }
	[Property, Group( "Data" )] public string GateLabel { get; set; } = "1/8 mile";
	[Property, Group( "Data" )] public bool IsFinishGate { get; set; }

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;
	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	[Property, Group( "Finish Sprite" )] public string FinishSpritePath { get; set; } = DefaultFinishSpritePath;
	[Property, Group( "Finish Sprite" )] public float FinishSpriteLocalZ { get; set; } = 100f;
	[Property, Group( "Finish Sprite" )] public Vector2 FinishSpriteWorldSize { get; set; } = new( 40f, 100f );

	private GameObject _visual;
	private GameObject _finishSpriteObject;
	private ModelRenderer _modelRenderer;
	private SpriteRenderer _finishSpriteRenderer;
	private ModelCollider _collider;
	private float _lastEnterTime = -1e9f;

	private const float MinSecondsBetweenFires = 0.2f;

	protected override void OnStart()
	{
		_visual = new GameObject( true, "drag_gate_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_modelRenderer = _visual.Components.Create<ModelRenderer>();
		_modelRenderer.Model = Model.Load( ModelPath );

		_collider = Components.Get<ModelCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<ModelCollider>();

		_collider.Model = _modelRenderer.Model;
		_collider.IsTrigger = true;

		if ( IsFinishGate )
			CreateFinishSprite();
	}

	protected override void OnUpdate()
	{
		if ( _modelRenderer is not { IsValid: true } )
			return;

		var show = Scene.IsEditor && !Game.IsPlaying;
		var cam = Scene.Camera;
		if ( !show && cam.IsValid() )
		{
			var maxSq = MaxRenderDistance * MaxRenderDistance;
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			show = distSq < maxSq;
		}

		_modelRenderer.Enabled = show;
		if ( _finishSpriteRenderer is { IsValid: true } )
			_finishSpriteRenderer.Enabled = show;
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( Scene.IsEditor || !Game.IsPlaying || !DragSession.IsActive )
			return;

		var root = other.GameObject?.Root;
		if ( !root.IsValid() )
			return;

		var chassis = root.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is not { IsValid: true } )
			return;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var localVehicle ) || !localVehicle.IsValid() )
			return;

		if ( chassis.GameObject.Root != localVehicle.GameObject.Root )
			return;

		var t = (float)Time.Now;
		if ( t - _lastEnterTime < MinSecondsBetweenFires )
			return;

		_lastEnterTime = t;

		var scene = GameObject?.Scene;
		if ( scene is not { IsValid: true } )
			return;

		if ( DragSession.OnGateTrigger( scene, GateIndex ) && GameObject.IsValid() )
			GameObject.Destroy();
	}

	private void CreateFinishSprite()
	{
		_finishSpriteObject = new GameObject( true, "drag_finish_sprite" );
		_finishSpriteObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_finishSpriteObject.Parent = _visual;
		_finishSpriteObject.LocalPosition = Vector3.Up * FinishSpriteLocalZ;
		_finishSpriteObject.LocalRotation = Rotation.Identity;
		_finishSpriteObject.LocalScale = 1f;

		var normalized = FileSystem.NormalizeFilename( FinishSpritePath.TrimStart( '/' ) );
		var texture = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( !texture.IsValid || texture.IsError )
		{
			Log.Warning( $"DragGateZone: could not load texture '{FinishSpritePath}'" );
			return;
		}

		_finishSpriteRenderer = _finishSpriteObject.Components.Create<SpriteRenderer>();
		_finishSpriteRenderer.Sprite = Sprite.FromTexture( texture );
		_finishSpriteRenderer.Size = FinishSpriteWorldSize;
		_finishSpriteRenderer.Lighting = false;
		_finishSpriteRenderer.Shadows = false;
		_finishSpriteRenderer.Additive = false;
		_finishSpriteRenderer.Opaque = true;
		_finishSpriteRenderer.AlphaCutoff = 0.45f;
		_finishSpriteRenderer.DepthFeather = 0f;
		_finishSpriteRenderer.Billboard = SpriteRenderer.BillboardMode.Always;
		_finishSpriteRenderer.Color = Color.White;
	}
}
