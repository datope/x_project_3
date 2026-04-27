using Sandbox;
using Sandbox.Rendering;

/// <summary>
/// Кнопка на карте: по Use (E) при наведении проигрывает sequence вперёд, затем сразу назад.
/// Визуал и коллайдер собираются в <see cref="OnStart"/> (как у других map-компонентов).
/// </summary>
[Title( "Lada spawner button" )]
[Category( "Map" )]
[Icon( "touch_app" )]
public sealed class LadaSpawnerButton : Component, Component.IPressable
{
	private const string DefaultModelPath = "models/map/button.vmdl";
	private const string DefaultSequenceName = "button";

	[Property, Group( "Model" )] public string ModelPath { get; set; } = DefaultModelPath;

	[Property, Group( "Animation" )] public string SequenceName { get; set; } = DefaultSequenceName;

	/// <summary> Множитель скорости проигрывания (1 = как длительность клипа). </summary>
	[Property, Group( "Animation" )] public float PlaybackSpeed { get; set; } = 1f;

	/// <summary> Если <see cref="SkinnedModelRenderer.Sequence.Duration"/> ещё 0, используется это значение (сек). </summary>
	[Property, Group( "Animation" )] public float DurationFallbackSeconds { get; set; } = 0.5f;

	[Property, Group( "Model" )] public float ModelScale { get; set; } = 0.3f;

	[Property, Group( "Lada spawn" )] public Vector3 LadaSpawnWorldPosition { get; set; } = new( -19357.6133f, 95856.9922f, 220f );

	[Property, Group( "Lada spawn" )] public Rotation LadaSpawnWorldRotation { get; set; } = Rotation.Identity;

	[Property, Group( "Lada spawn" )] public string PressSoundPath { get; set; } = "sounds/map/lada.wav";

	[Property, Group( "Lada icon" )] public string IconTexturePath { get; set; } = "models/sprites/lada.png";

	/// <summary> Локальная Z позиция спрайта у визуала кнопки (центр X/Y от bounds модели). </summary>
	[Property, Group( "Lada icon" )] public float IconLocalZ { get; set; } = 250f;

	[Property, Group( "Lada icon" )] public Vector2 IconWorldSize { get; set; } = new( 320f, 320f );

	void PlayPressSound()
	{
		if ( Application.IsHeadless )
			return;

		if ( string.IsNullOrWhiteSpace( PressSoundPath ) )
			return;

		var file = SoundFile.Load( PressSoundPath );
		if ( !file.IsValid() )
			return;

		var handle = Sound.PlayFile( file );
		if ( handle.IsValid() )
		{
			handle.Position = WorldPosition;
			handle.Volume = 0.2f;
		}
	}

	void SpawnLadaForMapButtonPresser( Connection conn )
	{
		if ( conn is null )
			return;

		var pos = LadaSpawnWorldPosition;
		pos.z += 50f;
		var rot = LadaSpawnWorldRotation * Rotation.FromYaw( 90f );

		GameManager.SpawnXCarLada2107AtWorldForHost( conn, 3, pos, rot, logSpawn: false );
	}

	enum AnimPhase
	{
		Idle,
		Forward,
		Backward
	}

	GameObject _visual;
	SkinnedModelRenderer _skin;
	BoxCollider _collider;

	AnimPhase _phase = AnimPhase.Idle;
	float _time;

	protected override void OnStart()
	{
		// Один масштаб на корне — и меш, и ModelCollider совпадают (раньше меш был на дочернем scale, коллайдер — полноразмерный).
		Transform.LocalScale = Vector3.One * ModelScale;

		_visual = new GameObject( true, "button_visual" );
		_visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_visual.Parent = GameObject;
		_visual.LocalPosition = Vector3.Zero;
		_visual.LocalRotation = Rotation.Identity;
		_visual.LocalScale = Vector3.One;

		_skin = _visual.Components.Create<SkinnedModelRenderer>();
		_skin.Model = Model.Load( ModelPath );
		_skin.UseAnimGraph = false;
		_skin.PlaybackRate = 0f;
		_skin.PlayAnimationsInEditorScene = true;
		_skin.Sequence.Name = SequenceName;
		_skin.Sequence.Looping = false;
		_skin.Sequence.Time = 0f;

		// Box по bounds надёжнее для skinned + Use-трейса, чем ModelCollider.
		foreach ( var mc in Components.GetAll<ModelCollider>( FindMode.EverythingInSelf ) )
			mc.Destroy();

		_collider = Components.Get<BoxCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<BoxCollider>();

		var b = _skin.Model.Bounds;
		_collider.Center = b.Center;
		_collider.Scale = b.Size;
		_collider.IsTrigger = false;
		_collider.Static = true;

		CreateLadaIconSprite( b );
	}

	void CreateLadaIconSprite( in BBox modelBounds )
	{
		if ( string.IsNullOrWhiteSpace( IconTexturePath ) )
			return;

		var normalized = FileSystem.NormalizeFilename( IconTexturePath.TrimStart( '/' ) );
		var texture = Texture.LoadFromFileSystem( normalized, FileSystem.Mounted );
		if ( !texture.IsValid || texture.IsError )
		{
			Log.Warning( $"LadaSpawnerButton: could not load texture '{IconTexturePath}'" );
			return;
		}

		var iconGo = new GameObject( true, "lada_icon_sprite" );
		iconGo.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		iconGo.Parent = _visual;
		iconGo.LocalPosition = new Vector3( modelBounds.Center.x, modelBounds.Center.y, IconLocalZ );
		iconGo.LocalRotation = Rotation.Identity;
		iconGo.LocalScale = Vector3.One;

		var sr = iconGo.Components.Create<SpriteRenderer>();
		sr.Sprite = Sprite.FromTexture( texture );
		sr.Size = IconWorldSize;
		sr.Lighting = false;
		sr.Shadows = false;
		sr.Additive = false;
		sr.Opaque = true;
		sr.AlphaCutoff = 0.45f;
		sr.DepthFeather = 0f;
		sr.Billboard = SpriteRenderer.BillboardMode.Always;
		sr.Color = Color.White;
	}

	protected override void OnUpdate()
	{
		if ( _phase == AnimPhase.Idle || !_skin.IsValid() )
			return;

		var duration = GetSequenceDuration();
		if ( duration <= 0 )
			return;

		var delta = Time.Delta * PlaybackSpeed;

		if ( _phase == AnimPhase.Forward )
		{
			_time += delta;
			if ( _time >= duration )
			{
				_time = duration;
				_phase = AnimPhase.Backward;
			}
		}
		else
		{
			_time -= delta;
			if ( _time <= 0 )
			{
				_time = 0;
				_phase = AnimPhase.Idle;
			}
		}

		_skin.Sequence.Time = _time;
	}

	float GetSequenceDuration()
	{
		var d = _skin.Sequence.Duration;
		if ( d > 0.001f )
			return d;
		return DurationFallbackSeconds > 0 ? DurationFallbackSeconds : 0.5f;
	}

	bool IPressable.CanPress( IPressable.Event e )
	{
		if ( _phase != AnimPhase.Idle )
			return false;

		// Луч часто бьёт в дочерний коллайдер тела; контроллер висит на корне игрока.
		if ( e.Source.Components.GetInAncestorsOrSelf<PlayerController>() is null )
			return false;

		return true;
	}

	bool IPressable.Pressing( IPressable.Event e ) => false;

	bool IPressable.Press( IPressable.Event e )
	{
		if ( _phase != AnimPhase.Idle )
			return true;

		if ( !Networking.IsActive )
		{
			var conn = e.Source.Components.GetInAncestorsOrSelf<PlayerController>()?.Network?.Owner;
			if ( conn is not null )
				SpawnLadaForMapButtonPresser( conn );

			OnboardingFlow.NotifyLadaSpawnerPressed();
			StartPingPongBroadcast();
			return true;
		}

		OnboardingFlow.NotifyLadaSpawnerPressed();
		HostCommitPress();
		return true;
	}

	void IPressable.Release( IPressable.Event e )
	{
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => default;

	[Rpc.Host]
	void HostCommitPress()
	{
		if ( !Networking.IsHost )
			return;

		if ( _phase != AnimPhase.Idle )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		SpawnLadaForMapButtonPresser( caller );
		StartPingPongBroadcast();
	}

	[Rpc.Broadcast]
	void StartPingPongBroadcast()
	{
		PlayPressSound();

		if ( !_skin.IsValid() )
			return;

		_skin.UseAnimGraph = false;
		_skin.PlaybackRate = 0f;
		_skin.Sequence.Name = SequenceName;
		_skin.Sequence.Looping = false;
		_phase = AnimPhase.Forward;
		_time = 0f;
		_skin.Sequence.Time = 0f;
	}
}
