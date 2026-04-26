using System;
using System.Linq;
using Sandbox.Rendering;
using VeloxNeo;
using VeloxNeo.Driving;
/// <summary>
/// Визуал старта таймтриала: <c>cylinder_wide</c> + PNG-таймер по центре. Без тюн-шопа и инпута.
/// </summary>
[Title( "Time trial start marker" )]
[Category( "Map" )]
[Icon( "timer" )]
public sealed class TimeTrialStartMarker : Component
{
	private const string DefaultModelPath = "models/map/cylinder_wide.vmdl";
	private const string DefaultTimerPng = "models/sprites/timer.png";

	[Property, Group( "Data" )] public string TimeTrialId { get; set; } = "tt_1";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	[Property, Group( "Model" )] public string CylinderMaterialPath { get; set; } = "models/map/timetrial.vmat";

	[Property, Group( "Model" )] public float ModelScale { get; set; } = 8f;

	[Property, Group( "Icon" )] public string TimerIconPath { get; set; } = DefaultTimerPng;

	/// <summary> Локальная высота спрайта по Z (относительно визуала цилиндра). </summary>
	[Property, Group( "Icon" )] public float SpriteLocalZ { get; set; } = 205f;

	/// <summary> Размер спрайта в мировых юнитах (квадрат; больше — крупнее). </summary>
	[Property, Group( "Icon" )] public float SpriteWorldSize { get; set; } = 300f;

	/// <summary> Покачивание таймера вверх-вниз, как у <see cref="TuneshopFloatingWrench"/>. </summary>
	[Property, Group( "Icon bob" )] public float IconBobAmplitude { get; set; } = 40f;

	[Property, Group( "Icon bob" )] public float IconBobSpeed { get; set; } = 1.2f;

	[Property, Group( "Spin" )] public float SpinSpeedDegPerSec { get; set; } = 20f;

	[Property, Group( "Color pulse" )] public float HueCyclesPerSec { get; set; } = 0.08f;

	[Property, Group( "Color pulse" )] public float TintSaturation { get; set; } = 0.55f;

	[Property, Group( "Color pulse" )] public float TintValue { get; set; } = 1f;

	[Property, Group( "Color pulse" )] public float TintAlpha { get; set; } = 0.82f;

	[Property, Group( "Culling" )] public float MaxRenderDistance { get; set; } = 11800f;

	[Property, Group( "Zone" ), Title( "Radius (horizontal)" )]
	public float TriggerRadius { get; set; } = 420f;

	[Property, Group( "Zone" )] public float TriggerHalfHeight { get; set; } = 900f;

	[Property, Group( "Zone" ), Title( "Bounds poll (s)" )]
	public float BoundsPollSeconds { get; set; } = 0.1f;

	private GameObject _visual;
	private GameObject _iconGo;
	private ModelRenderer _mr;
	private SpriteRenderer _spriteR;
	private float _yawDeg;

	private TimeSince _boundsPoll;
	private bool _cachedInZone;

	/// <summary> Локальный игрок в машине, AABB пересекает цилиндр старта (для T и хинта). </summary>
	public bool IsLocalPlayerInZone()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return false;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var vehicle ) )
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

	/// <summary> Выравнивает X/Y корня по центру зоны (якорь маркера), Z оставляет как у игрока; поворот — по якорю; обнуляет скорости. Вызывать до countdown lock. </summary>
	public static bool TrySnapVehicleToStartCenter( Scene scene, string timeTrialId, VeloxNeoVehicle vehicle )
	{
		if ( scene is not { IsValid: true } || !Game.IsPlaying || !vehicle.IsValid() || string.IsNullOrEmpty( timeTrialId ) )
			return false;

		var marker = scene.GetAllComponents<TimeTrialStartMarker>()
			.FirstOrDefault( m => m is { IsValid: true } && m.TimeTrialId == timeTrialId );
		if ( marker is not { IsValid: true } )
			return false;

		var root = vehicle.GameObject.Root;
		if ( !root.IsValid() )
			return false;

		var anchor = marker.GameObject;
		var keepZ = root.WorldPosition.z;
		root.WorldPosition = anchor.WorldPosition.WithZ( keepZ );
		root.WorldRotation = anchor.WorldRotation;

		var chassis = root.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is { IsValid: true } && chassis.Body.IsValid() )
		{
			chassis.Body.Velocity = Vector3.Zero;
			chassis.Body.AngularVelocity = Vector3.Zero;
		}

		return true;
	}

	protected override void OnStart()
	{
		_visual = new GameObject( true, "timetrial_marker_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;

		_mr = _visual.Components.Create<ModelRenderer>();
		_mr.Model = Model.Load( ModelPath );
		_visual.LocalScale = ModelScale;

		ApplyCylinderMaterial();

		_iconGo = new GameObject( true, "timetrial_timer_sprite" );
		_iconGo.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_iconGo.Parent = _visual;
		_iconGo.LocalPosition = Vector3.Zero;
		_iconGo.LocalRotation = Rotation.Identity;
		_iconGo.LocalScale = 1f;

		var normalized = FileSystem.NormalizeFilename( TimerIconPath.TrimStart( '/' ) );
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
		}
		else
		{
			Log.Warning( $"TimeTrialStartMarker: could not load texture '{TimerIconPath}'" );
		}
	}

	protected override void OnUpdate()
	{
		if ( !_visual.IsValid() || _mr is not { IsValid: true } )
			return;

		// Скрываем визуал старта у локального гоняющегося игрока (таймтриал активен).
		var hideForActiveTrial = Game.IsPlaying
			&& !Scene.IsEditor
			&& ( (TimeTrial1Session.IsActive && TimeTrialId == TimeTrial1Data.TrialId)
			     || (TimeTrial2Session.IsActive && TimeTrialId == TimeTrial2Data.TrialId)
			     || (TimeTrial3Session.IsActive && TimeTrialId == TimeTrial3Data.TrialId)
			     || (DragSession.IsActive && TimeTrialId == DragData.DragId) );

		var cam = Scene.Camera;
		var inEditorPreview = Scene.IsEditor && !Game.IsPlaying;
		var show = inEditorPreview;
		if ( !show && !hideForActiveTrial && cam.IsValid() )
		{
			var maxSq = MaxRenderDistance * MaxRenderDistance;
			var distSq = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared;
			show = distSq < maxSq;
		}
		if ( hideForActiveTrial )
			show = false;

		_mr.Enabled = show;
		if ( _spriteR is { IsValid: true } )
			_spriteR.Enabled = show;

		if ( !show )
			return;

		_yawDeg += SpinSpeedDegPerSec * Time.Delta;
		_visual.LocalRotation = Rotation.FromYaw( _yawDeg );
		_visual.LocalPosition = Vector3.Zero;

		if ( _iconGo.IsValid() )
		{
			var bobZ = MathF.Sin( (float)Time.Now * IconBobSpeed ) * IconBobAmplitude;
			_iconGo.LocalPosition = Vector3.Up * ( SpriteLocalZ + bobZ );
		}

		var hue = (float)(Time.Now * HueCyclesPerSec * 360.0);
		hue %= 360f;
		if ( hue < 0 )
			hue += 360f;

		var hsv = new ColorHsv( hue, TintSaturation, TintValue, TintAlpha );
		_mr.Tint = hsv.ToColor();
	}

	private void ApplyCylinderMaterial()
	{
		if ( string.IsNullOrWhiteSpace( CylinderMaterialPath ) )
			return;

		var path = CylinderMaterialPath.TrimStart( '/' );
		var mat = Material.Load( path );
		if ( !mat.IsValid )
		{
			Log.Warning( $"TimeTrialStartMarker: could not load material '{path}'" );
			return;
		}

		if ( !_mr.Model.IsValid() || !_mr.Model.Materials.Any() )
			return;

		_mr.Materials.SetOverride( 0, mat );
	}
}
