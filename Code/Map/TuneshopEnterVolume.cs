using System.Linq;
using Lada2108.Driving;
using Sandbox.UI;

/// <summary>
/// Маркер тюнинг-зоны: видимый цилиндр, зона пересечения с AABB машины (частичный заезд).
/// В зоне: хинт; действие <c>TuneshopTune</c> (по умолчанию T) — открыть/закрыть режим тюн-шопа.
/// </summary>
[Title( "Tuneshop enter volume" )]
[Category( "Map" )]
[Icon( "garage" )]
public sealed class TuneshopEnterVolume : Component
{
	private const string DefaultModelPath = "models/map/cylinder_wide.vmdl";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	/// <summary>Отдельный .vmat с мягкой маской прозрачности (без смены .vmdl).</summary>
	[Property, Group( "Model" )] public string MaterialOverridePath { get; set; } = "materials/map/tuneshop_marker_soft.vmat";

	[Property, Group( "Model" )] public float ModelScale { get; set; } = 8f;

	[Property, Group( "Zone" ), Title( "Radius (horizontal)" )]
	public float TriggerRadius { get; set; } = 420f;

	[Property, Group( "Zone" )] public float TriggerHalfHeight { get; set; } = 320f;

	[Property, Group( "Zone" ), Title( "Bounds poll (s)" )]
	public float BoundsPollSeconds { get; set; } = 0.1f;

	[Property, Group( "Spin" )] public float SpinSpeedDegPerSec { get; set; } = 20f;

	[Property, Group( "Bob" )] public float BobAmplitude { get; set; } = 48f;

	[Property, Group( "Bob" )] public float BobSpeed { get; set; } = 1.1f;

	[Property, Group( "Color pulse" )] public float HueCyclesPerSec { get; set; } = 0.08f;

	[Property, Group( "Color pulse" )] public float TintSaturation { get; set; } = 0.55f;

	[Property, Group( "Color pulse" )] public float TintValue { get; set; } = 1f;

	[Property, Group( "Color pulse" )] public float TintAlpha { get; set; } = 0.82f;

	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	private GameObject _visual;
	private ModelRenderer _mr;
	private Material _materialOverrideCopy;
	private float _yawDeg;

	private TimeSince _boundsPoll;
	private bool _cachedInZone;

	/// <summary>HUD: локальный игрок на Ладе, AABB машины пересекает цилиндр зоны.</summary>
	public bool IsLocalPlayerInZone()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return false;

		if ( !TryGetLocalLadaVehicle( out var vehicle ) )
			return false;

		var root = vehicle.GameObject;
		var c = GameObject.WorldPosition;

		var p = root.WorldPosition;
		var dx = p.x - c.x;
		var dy = p.y - c.y;
		var loose = TriggerRadius + 520f;
		if ( dx * dx + dy * dy > loose * loose )
			return false;

		if ( _boundsPoll < BoundsPollSeconds )
			return _cachedInZone;

		_boundsPoll = 0;
		var b = root.GetBounds();
		_cachedInZone = BoundsIntersectsVerticalCylinder( b, c, TriggerRadius, TriggerHalfHeight );
		return _cachedInZone;
	}

	private static bool BoundsIntersectsVerticalCylinder( BBox b, Vector3 cylCenter, float radius, float halfHeight )
	{
		if ( b.Maxs.z < cylCenter.z - halfHeight || b.Mins.z > cylCenter.z + halfHeight )
			return false;

		var qx = Math.Clamp( cylCenter.x, b.Mins.x, b.Maxs.x );
		var qy = Math.Clamp( cylCenter.y, b.Mins.y, b.Maxs.y );
		var ex = cylCenter.x - qx;
		var ey = cylCenter.y - qy;
		return ex * ex + ey * ey <= radius * radius;
	}

	protected override void OnStart()
	{
		_visual = new GameObject( true, "tuneshop_marker_visual" );
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );
		_visual.LocalScale = ModelScale;

		if ( !string.IsNullOrWhiteSpace( MaterialOverridePath ) )
		{
			var src = Material.Load( MaterialOverridePath );
			if ( src is { IsValid: true } )
			{
				_materialOverrideCopy = src.CreateCopy();
				_mr.Materials.SetOverride( 0, _materialOverrideCopy );
			}
			else
				Log.Warning( $"TuneshopEnterVolume: material not found: {MaterialOverridePath}" );
		}
	}

	protected override void OnDestroy()
	{
		_materialOverrideCopy = null;
		base.OnDestroy();
	}

	protected override void OnUpdate()
	{
		UpdateVisuals();

		if ( Scene.IsEditor || !Game.IsPlaying )
			return;

		if ( TuneshopTuneSession.IsActive && Input.Pressed( "TuneshopTune" ) && !OtherUiBlocksTuneShortcut() )
		{
			Lada2108DriveTuneHud.TuneHud = 0;
			return;
		}

		if ( !IsLocalPlayerInZone() )
			return;

		if ( TuneshopTuneSession.IsActive )
			return;

		if ( Lada2108DriveTuneHud.TuneHud != 0 )
			return;

		if ( OtherUiBlocksTuneShortcut() )
			return;

		if ( !Input.Pressed( "TuneshopTune" ) )
			return;

		if ( !TryGetLocalLadaVehicle( out var v ) )
			return;

		TuneshopTuneSession.OrbitRadius = TriggerRadius + 180f;
		TuneshopTuneSession.OrbitCameraHeight = Math.Max( 96f, TriggerHalfHeight * 0.25f );
		TuneshopTuneSession.Begin( v );
	}

	private void UpdateVisuals()
	{
		if ( !_visual.IsValid() )
			return;

		var cam = Scene.Camera;
		if ( cam.IsValid() )
		{
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			_mr.Enabled = distSq < MaxRenderDistance * MaxRenderDistance;
		}

		if ( !_mr.Enabled )
			return;

		_yawDeg += SpinSpeedDegPerSec * Time.Delta;
		_visual.LocalRotation = Rotation.FromYaw( _yawDeg );
		_visual.LocalPosition = Vector3.Up * (MathF.Sin( (float)Time.Now * BobSpeed ) * BobAmplitude);

		var hue = (float)(Time.Now * HueCyclesPerSec * 360.0);
		hue %= 360f;
		if ( hue < 0 )
			hue += 360f;

		var hsv = new ColorHsv( hue, TintSaturation, TintValue, TintAlpha );
		_mr.Tint = hsv.ToColor();
	}

	private static bool TryGetLocalLadaVehicle( out Lada2108Vehicle vehicle )
	{
		vehicle = null;

		var player = Player.FindLocalPlayer();
		if ( !player.IsValid() )
			return false;

		var pc = player.Controller;
		if ( !pc.IsValid() )
			return false;

		var chair = player.Scene.GetAll<BaseChair>()
			.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		if ( chair is null || !chair.IsValid() )
			return false;

		var root = chair.GameObject.Root;
		if ( !root.Components.TryGet<Lada2108Vehicle>( out var v ) || !v.IsValid() )
			return false;

		vehicle = v;
		return true;
	}

	private static bool OtherUiBlocksTuneShortcut()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return true;

		if ( scene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;

		if ( scene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;

		return false;
	}

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Cyan.WithAlpha( 0.35f );
		var h = TriggerHalfHeight;
		Gizmo.Draw.LineCylinder( Vector3.Up * h, -Vector3.Up * h, TriggerRadius, TriggerRadius, 32 );
	}
}
