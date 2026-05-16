using Sandbox;
using Sandbox.CameraNoise;
using Sandbox.Rendering;
using Sandbox.UI;
using Sandbox.UI.Inventory;
using VeloxNeo.Driving;

/// <summary>
/// Holds player information like health
/// </summary>
public sealed partial class Player : Component, Component.IDamageable, PlayerController.IEvents, IPlayerEvent
{
	public static Player FindLocalPlayer() => Game.ActiveScene.GetAllComponents<Player>().Where( x => x.IsLocalPlayer ).FirstOrDefault();

	/// <summary> Локальный игрок сидит в любом <see cref="BaseChair"/> (в т.ч. машина). </summary>
	public static bool IsLocalPlayerInSeat()
	{
		var player = FindLocalPlayer();
		if ( player?.Controller is not { } pc || !pc.IsValid() )
			return false;
		return player.Scene.GetAll<BaseChair>().Any( x => x.IsOccupied && x.GetOccupant() == pc );
	}

	/// <summary> Сидит в любом <see cref="BaseChair"/> (машина, стул и т.д.). </summary>
	private bool IsOccupyingAnySeat()
	{
		if ( !Controller.IsValid() || Scene is null )
			return false;
		return Scene.GetAll<BaseChair>().Any( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == Controller );
	}

	private bool IsInsideSpawnSafeZone()
	{
		if ( Scene is null )
			return false;

		var safeZoneRadiusSqr = SpawnSafeZoneRadius * SpawnSafeZoneRadius;

		foreach ( var spawnPoint in Scene.GetAllComponents<SpawnPoint>() )
		{
			if ( !spawnPoint.IsValid() )
				continue;

			if ( (WorldPosition - spawnPoint.WorldPosition).LengthSquared <= safeZoneRadiusSqr )
				return true;
		}

		return false;
	}

	public static T FindLocalWeapon<T>() where T : BaseCarryable => FindLocalPlayer()?.GetComponentInChildren<T>( true );
	public static T FindLocalToolMode<T>() where T : ToolMode => FindLocalPlayer()?.GetComponentInChildren<T>( true );

	[RequireComponent] public PlayerController Controller { get; set; }
	[Property] public GameObject Body { get; set; }
	[Property, Range( 0, 100 ), Sync( SyncFlags.FromHost )] public float Health { get; set; } = 100;
	[Property, Range( 0, 100 ), Sync( SyncFlags.FromHost )] public float MaxHealth { get; set; } = 100;

	[Property, Range( 0, 100 ), Sync( SyncFlags.FromHost )] public float Armour { get; set; } = 0;
	[Property, Range( 0, 100 ), Sync( SyncFlags.FromHost )] public float MaxArmour { get; set; } = 100;

	[Sync( SyncFlags.FromHost )] public PlayerData PlayerData { get; set; }
	[Sync( SyncFlags.FromHost )] public bool IgnoreOtherPlayerVehicleCrashes { get; set; }
	[Sync( SyncFlags.FromHost )] public bool CarSeatDebugEnabled { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public bool IgnoreOtherPlayerVehicleSeatCrashes { get; set; }

	/// <summary> Developer-only: вкладки showspawnall + инструмент Resizer в туолгане; выставляется хостом по <see cref="RequestShowSpawnAllUnlocked"/>. </summary>
	[Sync( SyncFlags.FromHost )] public bool ShowSpawnAllUnlocked { get; set; }

	const float VehicleCrushHealIntervalSeconds = 6f;
	const float SpawnSafeZoneRadius = 393.7f; // 10 meters in s&box/source units.

	/// <summary> Только на хосте: HP, потерянные от <see cref="DamageTags.Crush"/> (удар VeloxNeo), которые ещё должны вернуться. </summary>
	float _vehicleCrushHealDebt;
	TimeSince _vehicleCrushSinceHealTick;

	[Header( "Icons" )]
	[Property] public Texture HealthIcon { get; set; }
	[Property] public Texture ArmourIcon { get; set; }


	public Transform EyeTransform
	{
		get
		{
			Assert.True( Controller.IsValid(), $"Player {DisplayName}'s PlayerController is invalid (IsValid: {this.IsValid()}, IsLocalPlayer: {IsLocalPlayer}, IsHost: {Networking.IsHost}, IsActive: {PlayerData?.Connection?.IsActive})" );
			return Controller.EyeTransform;
		}
	}
	public bool IsLocalPlayer => !IsProxy;
	public Guid PlayerId => PlayerData?.PlayerId ?? default;
	public long SteamId => PlayerData?.SteamId ?? 0;
	public string DisplayName => PlayerData?.DisplayName ?? "";

	/// <summary>
	/// True if the player wants the HUD not to draw right now
	/// </summary>
	public bool WantsHideHud
	{
		get
		{
			if ( IsLocalPlayer && UiOffMode.Hidden )
				return true;

			var weapon = GetComponent<PlayerInventory>()?.ActiveWeapon;
			if ( weapon.IsValid() && weapon.WantsHideHud )
				return true;

			if ( Scene.GetAllComponents<Sandbox.UI.Minimap>().Any( x => x.IsValid() && x.IsExpanded ) )
				return true;

			return false;
		}
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost )
			return;
		if ( _vehicleCrushHealDebt <= 0f )
			return;
		if ( Health >= MaxHealth )
		{
			_vehicleCrushHealDebt = 0f;
			return;
		}
		if ( PlayerData.IsGodMode )
			return;
		if ( _vehicleCrushSinceHealTick < VehicleCrushHealIntervalSeconds )
			return;

		var room = MaxHealth - Health;
		if ( room <= 0f )
			return;

		var chunk = Math.Min( 1f, Math.Min( _vehicleCrushHealDebt, room ) );
		Health += chunk;
		_vehicleCrushHealDebt -= chunk;
		_vehicleCrushSinceHealTick = 0;
	}

	protected override void OnStart()
	{
		// Состояние TuneHud переживает перезаход; без сброса HUD тюна остаётся «включённым» без машины/сессии.
		if ( IsLocalPlayer )
		{
			VeloxNeoDriveTuneHud.TuneHud = 0;
			VeloxNeoDriveTuneHud.TuneHudTab = 0;
			TuneshopTuneSession.End();

			if ( TimeTrials.IsAnyActive )
				CancelTimeTrialInScene();
		}

		var targets = Scene.GetAllComponents<DeathCameraTarget>()
			.Where( x => x.Connection == Network.Owner );

		// We don't care about spectating corpses once we spawn
		foreach ( var t in targets )
		{
			t.GameObject.Destroy();
		}
	}

	protected override void OnDestroy()
	{
		if ( IsLocalPlayer && Game.IsPlaying && TimeTrials.IsAnyActive )
			CancelTimeTrialInScene();

		if ( Game.IsClosing )
			return;

		// Нужно и на клиенте: иначе при смерти пешки (в т.ч. в тачке) вместе с ней гаснет PlayerData
		// с UTimeTracker / HUD, Session сбрасывается в 0, «всё пропадает» до устойчивого sync.
		if ( PlayerData.IsValid() && PlayerData.GameObject.IsValid() )
			PlayerData.GameObject.SetParent( null );
	}

	/// <summary>
	/// Try to inherit transforms from the player onto its new ragdoll
	/// </summary>
	/// <param name="ragdoll"></param>
	private void CopyBoneScalesToRagdoll( GameObject ragdoll )
	{
		// we are only interested in the bones of the player, not anything that may be attached to it.
		var playerRenderer = Body.GetComponent<SkinnedModelRenderer>();
		var bones = playerRenderer.Model.Bones;

		var ragdollRenderer = ragdoll.GetComponent<SkinnedModelRenderer>();
		ragdollRenderer.CreateBoneObjects = true;

		var ragdollObjects = ragdoll.GetAllObjects( true ).ToLookup( x => x.Name );

		foreach ( var bone in bones.AllBones )
		{
			var boneName = bone.Name;

			if ( !ragdollObjects.Contains( boneName ) )
				continue;

			var boneObject = playerRenderer.GetBoneObject( boneName );
			if ( !boneObject.IsValid() )
			{
				continue;
			}

			var boneOnRagdoll = ragdollObjects[boneName].FirstOrDefault();

			if ( boneOnRagdoll.IsValid() && boneObject.WorldScale != Vector3.One )
			{
				boneOnRagdoll.Flags = boneOnRagdoll.Flags.WithFlag( GameObjectFlags.ProceduralBone, true );
				boneOnRagdoll.WorldScale = boneObject.WorldScale;

				var z = boneOnRagdoll.Parent;
				z.Flags = z.Flags.WithFlag( GameObjectFlags.ProceduralBone, true );
				z.WorldScale = boneObject.WorldScale;
			}
		}
	}

	/// <summary>
	/// Creates a ragdoll but it isn't enabled
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	void CreateRagdoll()
	{
		if ( Application.IsDedicatedServer ) return;

		var ragdoll = Controller.CreateRagdoll();
		if ( !ragdoll.IsValid() ) return;

		CopyBoneScalesToRagdoll( ragdoll );

		var corpse = ragdoll.AddComponent<DeathCameraTarget>();
		corpse.Connection = Network.Owner;
		corpse.Created = DateTime.Now;
	}

	void CreateRagdollAndGhost()
	{
		var go = new GameObject( false, "Observer" );
		go.Components.Create<PlayerObserver>();
		go.NetworkSpawn( Network.Owner );
	}

	/// <summary>
	/// Broadcasts death to other players
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	void NotifyDeath( IPlayerEvent.DiedParams args )
	{
		IPlayerEvent.PostToGameObject( GameObject, x => x.OnDied( args ) );

		if ( args.Attacker == GameObject )
		{
			IPlayerEvent.PostToGameObject( GameObject, x => x.OnSuicide() );
		}
	}

	static SoundHandle _flatlineSound;

	[Rpc.Owner( NetFlags.HostOnly )]
	private void Flatline()
	{
		_flatlineSound?.Stop();
		_flatlineSound = Sound.Play( "audio/sounds/flatline.sound" );
	}

	void IPlayerEvent.OnSpawned()
	{
		if ( !IsLocalPlayer )
			return;

		_flatlineSound?.Stop();
		_flatlineSound = default;
	}

	private void Ghost()
	{
		CreateRagdollAndGhost();
	}

	/// <summary>
	/// Called on the host when a player dies
	/// </summary>
	void Kill( in DamageInfo d )
	{
		_vehicleCrushHealDebt = 0f;

		// Отцепляем PlayerData ДО уничтожения пешки, иначе движок может уничтожить
		// дочерний объект раньше, чем сработает OnDestroy, и UTimeTracker пересоздастся.
		if ( PlayerData.IsValid() && PlayerData.GameObject.IsValid() )
			PlayerData.GameObject.SetParent( null );

		//
		// Play the flatline sound on the dying player's client (host invokes Owner RPC)
		//
		Flatline();

		//
		// Let everyone know about the death
		//

		NotifyDeath( new IPlayerEvent.DiedParams() { Attacker = d.Attacker } );

		var inventory = GetComponent<PlayerInventory>();
		if ( inventory.IsValid() )
		{
			inventory.SwitchWeapon( null );
		}

		if ( d.Tags.HasAny( DamageTags.Crush, DamageTags.Explosion, DamageTags.GibAlways ) )
		{
			Gib( d.Position, d.Origin );
		}
		else
		{
			CreateRagdoll();
		}

		//
		// Ghost and say goodbye to the player
		//
		Ghost();
		GameObject.Destroy();
	}

	[Rpc.Owner]
	public void EquipBestWeapon()
	{
		var inventory = GetComponent<PlayerInventory>();

		if ( inventory.IsValid() )
			inventory.SwitchWeapon( inventory.GetBestWeapon() );
	}

	[Rpc.Host]
	public void RequestShowSpawnAllUnlocked( bool value )
	{
		if ( Network.Owner != Rpc.Caller )
			return;
		if ( !XAdmin.IsDeveloper( Rpc.Caller ) )
			return;

		ShowSpawnAllUnlocked = value;
	}

	void PlayerController.IEvents.PreInput()
	{
		OnControl();
	}

	void OnControl()
	{
		Scene.Get<Inventory>()?.HandleInputOpen();

		if ( Input.Pressed( "die" ) )
		{
			KillSelf();
			return;
		}

		if ( Input.Pressed( "noclip" ) && XAdmin.IsDeveloper( Connection.Local ) )
		{
			if ( GetComponent<NoclipMoveMode>( true ) is { } noclip )
			{
				noclip.Enabled = !noclip.Enabled;
			}
		}

		if ( IsSurfaceSitInputPressed() )
		{
			RequestSurfaceSit();
			Input.Clear( "use" );
			return;
		}

		if ( Input.Pressed( "undo" ) )
		{
			ConsoleSystem.Run( "undo" );
		}

		var currentSeat = Scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == Controller );
		var inSeat = currentSeat.IsValid();

		if ( inSeat != _wasInSeat )
		{
			var inventory = GetComponent<PlayerInventory>();
			if ( inSeat )
			{
				inventory?.SwitchWeapon( null );
				_lastOccupiedSeat = currentSeat;
			}
			else
			{
				inventory?.SwitchWeapon( inventory.GetBestWeapon() );
				_lastOccupiedSeat = null;
			}
			_wasInSeat = inSeat;
		}

		if ( !inSeat )
		{
			GetComponent<PlayerInventory>()?.OnControl();
			Scene.Get<Inventory>()?.HandleInput();
		}

		if ( Scene.Camera.RenderExcludeTags.Contains( "ui" ) )
			return;

		if ( !WantsHideHud )
		{
			var hud = Scene.Camera.Hud;
			// Здоровье теперь в самом низу (над отступом)
			var hudX = 300f * Hud.Scale;
			var healthY = Screen.Size.y - 32f * Hud.Scale;

			if ( !TuneshopTuneSession.IsActive )
				DrawVitals( hud, new Vector2( hudX, healthY ) );

			// Скорость / деньги / работа: нижний край JOB на одной линии с нижним краем HEALTH
			DrawSpeed( hud, healthY );
		}
	}

	[ConCmd( "sbdm.dev.sethp", ConVarFlags.Cheat )]
	private static void Dev_SetHp( int hp )
	{
		if ( !XAdmin.IsDeveloper( Connection.Local ) ) return;

		FindLocalPlayer().Health = hp;
	}

	private SoundHandle _dmgSound;

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	private void NotifyOnDamage( IPlayerEvent.DamageParams args )
	{
		IPlayerEvent.PostToGameObject( GameObject, x => x.OnDamage( args ) );

		Effects.Current.SpawnBlood( args.Position, (args.Origin - args.Position).Normal, args.Damage );

		if ( IsLocalPlayer )
		{
			_dmgSound?.Stop();

			if ( args.Tags.Contains( DamageTags.Shock ) )
			{
				_dmgSound = Sound.Play( "damage_taken_shock" );
			}
			else
			{
				_dmgSound = Sound.Play( "damage_taken_shot" );
			}
		}
	}

	[Rpc.Host]
	public void TakeCollisionDamage( float damage, Vector3 position, Vector3 origin )
	{
		var dmg = new DamageInfo( damage, GameObject, null )
		{
			Position = position,
			Origin = origin
		};
		dmg.Tags.Add( DamageTags.Crush );
		OnDamage( dmg );
	}

	public void OnDamage( in DamageInfo dmg )
	{
		if ( Health < 1 ) return;
		if ( PlayerData.IsGodMode ) return;
		if ( IsInsideSpawnSafeZone() ) return;

		//
		// Ignore impact damage from the world, for now
		//
		if ( dmg.Tags.Contains( "impact" ) )
		{
			// Was this fall damage? If so, we can bail out here
			if ( Controller.Velocity.Dot( Vector3.Down ) > 10 )
				return;

			// We were hit by some flying object, or flew into a wall, 
			// so lets take that damage.
		}


		var damage = dmg.Damage;
		if ( dmg.Tags.Contains( DamageTags.Headshot ) )
			damage *= 2;

		if ( Armour > 0 )
		{
			float remainingDamage = damage - Armour;
			Armour = Math.Max( 0, Armour - damage );
			damage = Math.Max( 0, remainingDamage );
		}

		Health -= damage;

		if ( Networking.IsHost && dmg.Tags.Contains( DamageTags.Crush ) && damage > 0f )
		{
			var debtWasEmpty = _vehicleCrushHealDebt <= 0f;
			_vehicleCrushHealDebt += damage;
			if ( debtWasEmpty )
				_vehicleCrushSinceHealTick = 0;
		}

		NotifyOnDamage( new IPlayerEvent.DamageParams()
		{
			Damage = damage,
			Attacker = dmg.Attacker,
			Weapon = dmg.Weapon,
			Tags = dmg.Tags,
			Position = dmg.Position,
			Origin = dmg.Origin,
		} );

		// We didn't die
		if ( Health >= 1 ) return;

		// В сидушке: та же смерть, что и у kill (без Gib/Crush) — в тачке от дави выглядит нормальнее
		var deathDmg = IsOccupyingAnySeat()
			? new DamageInfo( 5000, GameObject, null ) { Position = dmg.Position, Origin = dmg.Origin }
			: dmg;

		GameManager.Current.OnDeath( this, deathDmg );

		Health = 0;
		Kill( deathDmg );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void Gib( Vector3 hitPos, Vector3 origin )
	{
		var gibList = new List<PlayerGib>( GetComponentsInChildren<PlayerGib>( true ) );

		DeathCameraTarget target = null;
		foreach ( var g in gibList )
		{
			// Death camera target is the first gib
			if ( !target.IsValid() )
			{
				target = g.AddComponent<DeathCameraTarget>();
				target.Connection = Network.Owner;
				target.Created = DateTime.Now;
			}

			g.Gib( origin, hitPos, noShrink: true );
		}

		Effects.Current.SpawnBlood( WorldPosition, Vector3.Up, 500.0f );
	}

	/// <summary> Тюн-шоп с орбитой использует обычный FOV; в машине на дороге — нет. </summary>
	private static bool ShouldPreserveVeloxDrivingFieldOfView( PlayerController pc )
	{
		if ( pc is not { IsValid: true } || pc.IsProxy || pc.Scene is null )
			return false;
		if ( TuneshopTuneSession.IsActive )
			return false;

		foreach ( var chair in pc.Scene.GetAll<BaseChair>() )
		{
			if ( !chair.IsOccupied || chair.GetOccupant() != pc )
				continue;
			if ( chair is VeloxNeoVehicle.Seat seat && seat.IsDriver && seat.Vehicle.IsValid() )
				return true;
		}

		return false;
	}

	void PlayerController.IEvents.OnEyeAngles( ref Angles ang )
	{
		var player = Components.Get<Player>();
		var angles = ang;
		IPlayerEvent.Post( x => x.OnCameraMove( ref angles ) );
		ang = angles;
	}

	void PlayerController.IEvents.PostCameraSetup( CameraComponent camera )
	{
		camera.EnablePostProcessing = GamePreferences.PostProcessing;

		// Set up initial field of view from preferences
		camera.FovAxis = CameraComponent.Axis.Vertical;
		// VeloxNeo sets driving FOV in Seat.CalculateEyeTransform → CameraSetup; don't stomp it here.
		if ( !ShouldPreserveVeloxDrivingFieldOfView( Controller ) )
			camera.FieldOfView = Screen.CreateVerticalFieldOfView( Preferences.FieldOfView, 9.0f / 16.0f );

		IPlayerEvent.Post( x => x.OnCameraSetup( camera ) );

		ApplyMovementCameraEffects( camera );

		IPlayerEvent.Post( x => x.OnCameraPostSetup( camera ) );
	}

	float roll;
	private void ApplyMovementCameraEffects( CameraComponent camera )
	{
		if ( Controller.ThirdPerson ) return;
		if ( !GamePreferences.ViewBobbing ) return;

		var scaler = Controller.WishVelocity.Length.Remap( 0, Controller.RunSpeed, 0, 1 );

		// side movement
		var r = Controller.WishVelocity.Dot( EyeTransform.Left ) / -250.0f;
		roll = MathX.Lerp( roll, r, Time.Delta * 10.0f, true );

		// camera.WorldRotation *= new Angles( 0, 0, roll );
	}

	void PlayerController.IEvents.OnLanded( float distance, Vector3 impactVelocity )
	{
		IPlayerEvent.PostToGameObject( GameObject, x => x.OnLand( distance, impactVelocity ) );

		var player = Components.Get<Player>();
		if ( !player.IsValid() ) return;

		if ( Controller.ThirdPerson || !player.IsLocalPlayer ) return;

		new Punch( new Vector3( 0.3f * Math.Min( distance, 100f ), Random.Shared.Float( -1, 1 ), Random.Shared.Float( -1, 1 ) ), 1.0f, 1.5f, 0.7f );
	}

	bool noPickupNotices = false;
	public IDisposable NoNoticeScope()
	{
		noPickupNotices = true;
		return new Sandbox.Utility.DisposeAction( () => noPickupNotices = false );
	}

	public void ShowNotice( string message )
	{
		if ( noPickupNotices ) return;
		NotifyNotice( message );
	}

	[Rpc.Owner]
	public void NotifyNotice( string message )
	{
		if ( !IsLocalPlayer ) return;

		Log.Info( $"you picked up {message}" );
		//Scene.RunEvent<Sandbox.UI.Notices>( x => x.Display( message ) );
	}

	[Rpc.Owner]
	public void ShowVehicleSeatSpeedNotice( bool entering )
	{
		if ( !IsLocalPlayer )
			return;

		Sandbox.UI.Notices.AddNotice( "⚠️", Color.Orange, entering
			? "Slow down the vehicle before getting into another player's car."
			: "Slow down the vehicle before getting out of another player's car.", 5f );
	}

	void PlayerController.IEvents.OnJumped()
	{
		IPlayerEvent.PostToGameObject( GameObject, x => x.OnJump() );

		var player = Components.Get<Player>();

		if ( Controller.ThirdPerson || !player.IsLocalPlayer ) return;

		new Punch( new Vector3( -20, 0, 0 ), 0.5f, 2.0f, 1.0f );
	}

	public void DrawVitals( HudPainter hud, Vector2 bottomleft )
	{
		hud.DrawHealth( Health.CeilToInt(), bottomleft );
	}

	private Vector3 _lastSeatPos;
	private bool _hasSeatPos;
	private float _visualThrottle;
	private float _visualBrake;
	private bool _wasInSeat;
	private BaseChair _lastOccupiedSeat;

	/// <summary> Последняя геометрия столбца SPEED из <see cref="DrawSpeed"/> — для отступа нотисов (те же GAS/BRAKE/GEAR).</summary>
	internal Vector2 LastSpeedHudBottomRightAnchor { get; private set; }

	internal float? LastSpeedHudThrottle { get; private set; }

	internal float? LastSpeedHudBrake { get; private set; }

	internal float LastSpeedHudGearRpmGap { get; private set; }

	internal bool LastSpeedHudLayoutValid { get; private set; }

	public void DrawSpeed( HudPainter hud, float jobRowBottomY )
	{
		float speedKmh = 0f;
		float? throttle = null;
		float? brake = null;
		string vehicleGear = null;
		int vehicleRpm = 0;

		var chair = Scene.GetAll<VeloxNeoVehicle.Seat>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == Controller );

		if ( chair.IsValid() )
		{
			var currentPos = chair.SeatPosition.IsValid() ? chair.SeatPosition.WorldPosition : chair.GameObject.WorldPosition;
			if ( !_hasSeatPos )
			{
				_lastSeatPos = currentPos;
				_hasSeatPos = true;
			}
			var dist = (currentPos - _lastSeatPos).Length;
			_lastSeatPos = currentPos;
			
			// Если телепортнулись, не считаем
			if ( dist < 4000f )
			{
				speedKmh = MathX.InchToMeter( dist / Time.Delta ) * 3.6f;
			}

			var showPedals = chair is VeloxNeoVehicle.Seat seat
			                 && seat.Vehicle.IsValid()
			                 && seat.Vehicle.IsDriverSeat( seat );

			if ( showPedals )
			{
				// Считываем ввод только у водителя (имена из Input.config + старые алиасы).
				var isForward = Input.Down( "Forward" ) || Input.Down( "forward" ) || Input.Down( "moveforward" );
				var isBackward = Input.Down( "Backward" ) || Input.Down( "backward" ) || Input.Down( "back" ) || Input.Down( "moveback" );

				var rawThrottle = Math.Max( isForward ? 1f : 0f, Input.GetAnalog( InputAnalog.RightTrigger ) );
				var rawBrake = Math.Max( isBackward ? 1f : 0f, Input.GetAnalog( InputAnalog.LeftTrigger ) );

				_visualThrottle = _visualThrottle.Approach( rawThrottle, Time.Delta * 5f );
				_visualBrake = _visualBrake.Approach( rawBrake, Time.Delta * 5f );

				throttle = _visualThrottle;
				brake = _visualBrake;
			}
			else
			{
				_visualThrottle = 0;
				_visualBrake = 0;
			}

			// Ищем VeloxNeoBase вверх по Parent (шасси) для передачи и RPM
			for ( var go = chair.GameObject; go.IsValid(); go = go.Parent )
			{
				if ( go.Components.TryGet<VeloxNeo.VeloxNeoBase>( out var ladaCh ) && ladaCh.IsValid() )
				{
					if ( ladaCh.Engine is { IsValid: true } le && ladaCh.Transmission is { IsValid: true } lt )
					{
						vehicleGear = lt.GearName;
						vehicleRpm = (int)le.OutputRPM;
					}
					break;
				}
			}
		}
		else
		{
			_hasSeatPos = false;
			_visualThrottle = 0;
			_visualBrake = 0;
			speedKmh = MathX.InchToMeter( Controller.Velocity.Length ) * 3.6f;
		}

		float scale = Hud.Scale;
		float anchorY = HudPainterExtensions.GetRightHudColumnAnchorYForJobBottomAligned( jobRowBottomY, throttle, brake );
		var bottomright = new Vector2( Screen.Size.x - 32f * scale, anchorY );

		// Если знаем передачу/RPM — сдвигаем SPEED вверх на высоту строки GEAR/RPM
		float gearRpmRowH = vehicleGear != null ? (40f * scale + 4f * scale) : 0f;

		var tuneShopOpen = TuneshopTuneSession.IsActive;
		if ( !tuneShopOpen )
			hud.DrawSpeed( speedKmh.FloorToInt(), bottomright, throttle, brake, gearRpmRowH );

		var money = PlayerData?.Money ?? 0;
		var job = PlayerData?.JobTitle ?? "";
		hud.DrawMoneyAndProfession( money, job, bottomright );

		// Передача и RPM — между SPEED и GAS
		if ( vehicleGear != null && !tuneShopOpen )
		{
			float gapHud = 4f * scale;
			float panelHalfH = 40f * scale;
			var speedBottom = HudPainterExtensions.GetSpeedMainPanelBottomRight( bottomright, throttle, brake, gearRpmRowH );
			hud.DrawGearAndRpm( vehicleGear, vehicleRpm, new Vector2( bottomright.x, speedBottom.y + gapHud + panelHalfH ) );
		}

		LastSpeedHudBottomRightAnchor = bottomright;
		LastSpeedHudThrottle = throttle;
		LastSpeedHudBrake = brake;
		LastSpeedHudGearRpmGap = gearRpmRowH;
		LastSpeedHudLayoutValid = true;
	}

	public T GetWeapon<T>() where T : BaseCarryable
	{
		return GetComponent<PlayerInventory>().GetWeapon<T>();
	}

	public void SwitchWeapon<T>() where T : BaseCarryable
	{
		var weapon = GetWeapon<T>();
		if ( weapon == null ) return;

		GetComponent<PlayerInventory>().SwitchWeapon( weapon );
	}


	public override void OnParentDestroy()
	{
		// When parent is destroyed, unparent the player to avoid destroying it
		GameObject.SetParent( null, true );
	}
}
