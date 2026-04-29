using Sandbox;
using VeloxNeo;

/// <summary>
/// Collectible cake placed in the world. Floats, spins, and disappears on pickup (per-player, client-local).
/// </summary>
[Title( "Cake Collectible" )]
[Category( "Map" )]
[Icon( "cake" )]
public sealed class CakeCollectible : Component, Component.ITriggerListener
{
	private const string DefaultModelPath = "models/map/cake.vmdl";
	private const string DefaultSoundPath = "sounds/map/cake_pickup.sound";

	[Property, Group( "Data" )] public int CakeId { get; set; } = 1;

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;
	[Property, Group( "Model" )] public float ModelScale { get; set; } = 0.003f;

	[Property, Group( "Spin" )] public float SpinSpeedDegPerSec { get; set; } = 60f;

	[Property, Group( "Bob" )] public float BobAmplitude { get; set; } = 30f;
	[Property, Group( "Bob" )] public float BobSpeed { get; set; } = 1.5f;

	/// <summary> ~300 metres in s&amp;box inches. </summary>
	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	[Property, Group( "Trigger" )] public float TriggerRadius { get; set; } = 80f;

	[Property, Group( "Sound" )] public string SoundPath { get; set; } = DefaultSoundPath;

	private GameObject _visual;
	private ModelRenderer _mr;
	private SphereCollider _trigger;
	private float _yawDeg;
	private bool _collected;

	protected override void OnStart()
	{
		_visual = new GameObject( true, "cake_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;
		_visual.LocalScale = ModelScale;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );

		_trigger = Components.Create<SphereCollider>();
		_trigger.Radius = TriggerRadius;
		_trigger.IsTrigger = true;

		if ( CakeCollectionTracker.IsCollected( CakeId ) )
			HideLocally();
	}

	protected override void OnUpdate()
	{
		if ( _collected || !_visual.IsValid() )
			return;

		var cam = Scene.Camera;
		if ( cam.IsValid() )
		{
			var maxSq = MaxRenderDistance * MaxRenderDistance;
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			_mr.Enabled = distSq < maxSq;
		}

		if ( !_mr.Enabled )
			return;

		_yawDeg += SpinSpeedDegPerSec * Time.Delta;
		_visual.LocalRotation = Rotation.FromYaw( _yawDeg );
		_visual.LocalPosition = Vector3.Up * (MathF.Sin( (float)Time.Now * BobSpeed ) * BobAmplitude);
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( _collected || Scene.IsEditor || !Game.IsPlaying )
			return;

		var root = other.GameObject?.Root;
		if ( !root.IsValid() )
			return;

		var isLocalVehicle = root.Components
			.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants ) is { IsValid: true } chassis
			&& !chassis.IsProxy;

		var isLocalPlayerOnFoot = root.Components
			.Get<Player>( FindMode.EverythingInSelfAndDescendants ) is { IsValid: true } player
			&& player.IsLocalPlayer;

		if ( !isLocalVehicle && !isLocalPlayerOnFoot )
			return;

		_collected = true;
		CakeCollectionTracker.Collect( CakeId, SoundPath );
		HideLocally();
	}

	public void HideLocally()
	{
		_collected = true;

		if ( _visual.IsValid() )
			_visual.Enabled = false;

		if ( _trigger.IsValid() )
			_trigger.Enabled = false;
	}

	public void ShowLocally()
	{
		_collected = false;

		if ( _visual.IsValid() )
			_visual.Enabled = true;

		if ( _trigger.IsValid() )
			_trigger.Enabled = true;
	}

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Parse( "#ff69b4" ).Value;
		Gizmo.Draw.LineSphere( Vector3.Zero, TriggerRadius );
	}
}
