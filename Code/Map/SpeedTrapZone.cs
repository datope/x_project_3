using Sandbox;
using Sandbox.Audio;
using Sandbox.UI;
using VeloxNeo;

/// <summary>
/// Триггер замера скорости: при проезде локального игрока показывает <see cref="SpeedTrapHud" />.
/// Работает через физический trigger collider.
/// </summary>
[Title( "Speed trap zone" )]
[Category( "Map" )]
[Icon( "speed" )]
public sealed class SpeedTrapZone : Component, Component.ITriggerListener
{
	[Property, Group( "Trigger" )] public float MinSecondsBetweenHits { get; set; } = 0.75f;

	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	private const string DefaultModelPath = "models/map/speedtrap.vmdl";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	/// <summary> Machine-readable id used for cloud PB key (e.g. "trap_1"). </summary>
	[Property, Group( "Trigger" )] public string SpeedTrapId { get; set; } = "trap_1";

	/// <summary> Human-readable label shown in the HUD header (e.g. "Speed Trap #1"). </summary>
	[Property, Group( "Display" )] public string TrapDisplayName { get; set; } = "Speed Trap #1";

	/// <summary> Proximity radius (metres) for leaderboard hint. </summary>
	[Property, Group( "Leaderboard" )] public float LeaderboardProximityMeters { get; set; } = 15f;

	private ModelCollider _collider;
	private GameObject _visual;
	private ModelRenderer _mr;
	private float _lastFireTime = -1e9f;

	protected override void OnStart()
	{
		_visual = new GameObject( true, "speedtrap_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );

		_collider = Components.Get<ModelCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<ModelCollider>();

		_collider.Model = _mr.Model;

		// Keep as trigger so vehicles pass through the gate visually.
		_collider.IsTrigger = true;
	}

	protected override void OnUpdate()
	{
		if ( _mr is not { IsValid: true } )
			return;

		if ( Scene.IsEditor && !Game.IsPlaying )
		{
			_mr.Enabled = true;
			return;
		}

		var cam = Scene.Camera;
		if ( !cam.IsValid() )
			return;

		var maxSq = MaxRenderDistance * MaxRenderDistance;
		var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
		_mr.Enabled = distSq < maxSq;
	}

	/// <summary> True when the local player is within <see cref="LeaderboardProximityMeters"/> of this zone. </summary>
	public bool IsLocalPlayerNearby()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return false;

		var pl = Player.FindLocalPlayer();
		if ( pl?.Controller is not { IsValid: true } pc )
			return false;

		var distInch = (pc.WorldPosition - WorldPosition).Length;
		return MathX.InchToMeter( distInch ) <= LeaderboardProximityMeters;
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( !Networking.IsHost )
			return;

		if ( !Game.IsPlaying )
			return;

		var vehicleRoot = other.GameObject?.Root;
		var chassis = vehicleRoot?.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is not { IsValid: true } )
			return;

		var t = (float)Time.Now;
		if ( t - _lastFireTime < MinSecondsBetweenHits )
			return;
		_lastFireTime = t;

		var kmh = chassis.TotalSpeed.InchToMeter() * 3.6f;

		chassis.TriggerSpeedtrap( SpeedTrapId, TrapDisplayName, kmh );
	}
}
