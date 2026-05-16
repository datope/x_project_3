using System;
using System.Collections.Generic;
using VeloxNeo.Driving;

namespace VeloxNeo;

public abstract partial class VeloxNeoBase : Component, Component.ICollisionListener
{

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionHeavySound { get; protected set; } = new SoundEvent( "sounds/suspension/compress_heavy.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionDownSound { get; protected set; } = new SoundEvent( "sounds/suspension/pneumatic_down.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionUpSound { get; protected set; } = new SoundEvent( "sounds/suspension/pneumatic_up.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string SoftCollisionPath { get; protected set; } = "xcars/2107new/sounds/wavs/crash_light.wav";

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string HardCollisionPath { get; protected set; } = "xcars/2107new/sounds/wavs/crash_high.wav";

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string MidCollisionPath { get; protected set; } = "xcars/2107new/sounds/wavs/crash_mid.wav";

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string VehicleScrapePath { get; protected set; } = "xcars/2107new/sounds/wavs/metal_scrape.wav";

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string TireSkidPath { get; protected set; } = "xcars/2107new/sounds/wavs/tire_skid.wav";

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string EngineStartPath { get; protected set; } = "xcars/2107new/sounds/wavs/engine_start.wav";

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent GearShiftSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "xcars/2107new/sounds/shift.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public string HornSoundPath { get; protected set; } = "xcars/2107new/sounds/horn.vsnd";

	/// <summary> Конец сегмента петли клаксона (сек). ≤0 — дефолт Лады (см. <see cref="HornLoopDefaultEnd"/> ). </summary>
	[Property, Feature( "Effects" ), Group( "Sound" )]
	public float HornLoopEndOverrideSeconds { get; protected set; } = 0f;

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string TormojenieSoundPath { get; protected set; } = "xcars/2107new/sounds/wavs/tormojenie_dvig.wav";

	/// <summary> Конец петли «торможения двигателем» (сек). ≤0 — дефолт (см. <see cref="TormojenieLoopDefaultEnd"/> ). Для камазовских холостых подставить длину того же WAV. </summary>
	[Property, Feature( "Effects" ), Group( "Sound" )]
	public float TormojenieLoopEndOverrideSeconds { get; protected set; } = 0f;

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "wav" )]
	public string ReverseSoundPath { get; protected set; } = "xcars/2107new/sounds/wavs/reverse.wav";

	/// <summary> Конец интро реверса (сек.), начало замкнутой петли. ≤0 — <see cref="ReverseLoopIntroDefault"/> (Лада). </summary>
	[Property, Feature( "Effects" ), Group( "Sound" )]
	public float ReverseLoopStartOverrideSeconds { get; protected set; } = 0f;

	/// <summary> Конец сегмента петли реверса для кроссфейда (сек.). ≤0 — <see cref="ReverseLoopCycleEndDefault"/> (Лада). </summary>
	[Property, Feature( "Effects" ), Group( "Sound" )]
	public float ReverseLoopEndOverrideSeconds { get; protected set; } = 0f;

	[Property, Feature( "Effects" ), Group( "Particle" )]
	public GameObject MetalImpactEffect { get; protected set; } = GameObject.GetPrefab( "effects/metal_impact.prefab" );

	private const float ReverseLoopIntroDefault = 2.5f;
	private const float ReverseLoopCycleEndDefault = 5.0f;
	private const float HornLoopDefaultEnd = 1.697f;
	private const float TormojenieLoopDefaultEnd = 3.000f;
	private const float TireSkidLoopEnd = 2.000f;
	private const float TireSkidMinSpeedKmh = 10.0f;
	private const float LoopPrewarmSeconds = 0.06f;
	private const float LoopCrossfadeSeconds = 0.008f;
	private const float VehicleSoundVolume = 0.4f;
	private const float ReverseSoundVolume = 0.25f;
	private const float ShiftSoundVolume = 0.15f;
	private const float LightCrashMinSpeed = 250f;
	private const float MidCrashMinSpeed = 500f;
	private const float HardCrashMinSpeed = 750f;
	private const float ScrapeMinSpeed = 150f;
	private const float ScrapeDotThreshold = 0.1f;
	private const float LightCrashCooldownSeconds = 3.0f;
	private const float HardCrashCooldownSeconds = 3.0f;
	private const float ScrapeCooldownSeconds = 3.0f;

	/// <summary> Пороги урона пешеходу от |NormalSpeed|: 3000+ = 100, 2000–3000 = 50, 1000–2000 линейно 10–40. </summary>
	private static float GetPlayerVehicleCrushDamage( float normalSpeed )
	{
		if ( normalSpeed < 1000f )
			return 0f;
		if ( normalSpeed >= 3000f )
			return 100f;
		if ( normalSpeed >= 2000f )
			return 50f;
		return MathX.Remap( normalSpeed, 1000f, 2000f, 10f, 40f, true );
	}

	private sealed class LoopingSoundState
	{
		public string LoadedPath { get; set; }
		public ulong LoadedCrc { get; set; }
		public SoundFile File { get; set; }
		public SoundHandle Current { get; set; }
		public SoundHandle Next { get; set; }
		public bool IntroPlayed { get; set; }
		public bool LoggedDurationFailure { get; set; }

		public void StopAll( bool resetIntro = true )
		{
			if ( Current.IsValid() ) Current.Stop();
			if ( Next.IsValid() ) Next.Stop();
			Current = default;
			Next = default;
			if ( resetIntro ) IntroPlayed = false;
		}
	}

	private sealed class OneShotSoundState
	{
		public ulong LoadedCrc { get; set; }
		public SoundFile File { get; set; }
	}

	private bool _lastIgnition;
	private int _lastGear;
	private bool _hornActive;
	private SoundHandle _ignitionHandle;
	private float _ignitionStopTime;
	private readonly LoopingSoundState _hornLoop = new();
	private readonly LoopingSoundState _tormojenieLoop = new();
	private readonly LoopingSoundState _reverseLoop = new();
	private readonly LoopingSoundState _tireSkidLoop = new();
	private readonly Dictionary<string, OneShotSoundState> _oneShotFiles = new( StringComparer.OrdinalIgnoreCase );
	private float _decelFade;
	private float _reverseFade;
	private RealTimeUntil _lightCrashCooldown;
	private RealTimeUntil _hardCrashCooldown;
	private RealTimeUntil _scrapeCooldown;

	[Rpc.Broadcast]
	private void StartHorn()
	{
		if ( Application.IsHeadless ) return;
		_hornActive = true;
		XCarSoundDebug.Info( $"{GameObject.Name}: horn start" );
	}

	[Rpc.Broadcast]
	private void StopHorn()
	{
		if ( Application.IsHeadless ) return;
		_hornActive = false;
		_hornLoop.StopAll();
		XCarSoundDebug.Info( $"{GameObject.Name}: horn stop" );
	}

	private void UpdateHornInput()
	{
		if ( Sandbox.Input.Pressed( "VehicleHorn" ) )
			StartHorn();
		else if ( Sandbox.Input.Released( "VehicleHorn" ) )
			StopHorn();
	}

	private void EnsureLoopFile( LoopingSoundState state, string path, bool preferCompiled = false )
	{
		if ( string.IsNullOrEmpty( path ) )
			return;

		ulong sourceCrc = XCarSoundDebug.GetMountedFileCrc( path );
		bool pathChanged = !string.Equals( state.LoadedPath, path, StringComparison.OrdinalIgnoreCase );
		bool fileChanged = sourceCrc != 0 && sourceCrc != state.LoadedCrc;
		if ( !pathChanged && !fileChanged && state.File is not null && state.File.IsValid() )
			return;

		state.StopAll();

		string resolvedPath = path;
		state.File = preferCompiled
			? XCarSoundDebug.LoadPreferredFile( path, out resolvedPath )
			: SoundFile.Load( path );
		state.LoadedPath = path;
		state.LoadedCrc = sourceCrc;
		state.LoggedDurationFailure = false;

		if ( state.File is null || !state.File.IsValid() )
			XCarSoundDebug.Warn( $"{GameObject.Name}: failed to load loop '{path}'" );
		else
			XCarSoundDebug.Info( $"{GameObject.Name}: loaded loop '{resolvedPath}'" );
	}

	private static SoundHandle PlayLoopHandle( LoopingSoundState state, float startTime = 0f )
	{
		if ( state.File is null || !state.File.IsValid() )
			return default;

		var handle = Sound.PlayFile( state.File );
		if ( handle.IsValid() && startTime > 0f )
			handle.Time = startTime;

		return handle;
	}

	private SoundFile EnsureOneShotFile( string path, bool preferCompiled = false )
	{
		if ( string.IsNullOrWhiteSpace( path ) )
			return default;

		if ( !_oneShotFiles.TryGetValue( path, out var state ) )
		{
			state = new OneShotSoundState();
			_oneShotFiles[path] = state;
		}

		ulong sourceCrc = XCarSoundDebug.GetMountedFileCrc( path );
		bool fileChanged = sourceCrc != 0 && sourceCrc != state.LoadedCrc;
		if ( !fileChanged && state.File is not null && state.File.IsValid() )
			return state.File;

		string resolvedPath = path;
		state.File = preferCompiled
			? XCarSoundDebug.LoadPreferredFile( path, out resolvedPath )
			: SoundFile.Load( path );
		state.LoadedCrc = sourceCrc;

		if ( state.File is null || !state.File.IsValid() )
			XCarSoundDebug.Warn( $"{GameObject.Name}: failed to load one-shot '{path}'" );
		else
			XCarSoundDebug.Info( $"{GameObject.Name}: loaded one-shot '{resolvedPath}'" );

		return state.File;
	}

	private void UpdateLoopHandle( SoundHandle handle, float volume, float pitch, bool followParent = false )
	{
		if ( !handle.IsValid() )
			return;

		if ( followParent )
		{
			handle.Parent = GameObject;
			handle.FollowParent = true;
		}

		handle.Volume = volume;
		handle.Pitch = pitch;
		handle.Position = WorldPosition;
	}

	private void UpdateOverlapLoop( LoopingSoundState state, string path, float volume, float pitch = 1f, float loopStartTime = 0f, float loopEndTime = 0f, bool followParent = false, bool preferCompiled = false )
	{
		if ( volume < 0.01f )
		{
			state.StopAll();
			return;
		}

		EnsureLoopFile( state, path, preferCompiled );
		if ( state.File is null || !state.File.IsValid() )
			return;

		float nextStartTime = state.IntroPlayed ? loopStartTime : 0f;

		if ( !state.Current.IsValid() )
		{
			state.Current = PlayLoopHandle( state, nextStartTime );
			if ( state.Current.IsValid() )
				XCarSoundDebug.Info( $"{GameObject.Name}: started loop '{path}' at {nextStartTime:0.000}s" );
		}

		if ( !state.Current.IsValid() )
			return;

		if ( loopStartTime > 0f && !state.IntroPlayed && state.Current.Time >= loopStartTime )
		{
			state.IntroPlayed = true;
			nextStartTime = loopStartTime;
		}

		float resolvedLoopEnd = loopEndTime;
		bool hasKnownLoopEnd = loopEndTime > 0f;
		if ( !hasKnownLoopEnd )
		{
			hasKnownLoopEnd = XCarSoundDebug.TryGetDuration(
				state.File,
				out resolvedLoopEnd,
				$"{GameObject.Name}:{path}",
				!state.LoggedDurationFailure
			);
			state.LoggedDurationFailure = !hasKnownLoopEnd;
		}
		else
		{
			state.LoggedDurationFailure = false;
		}

		float currentGain = 1f;
		float nextGain = 0f;

		if ( hasKnownLoopEnd && !state.Next.IsValid() )
		{
			float preloadStartTime = Math.Max( nextStartTime, resolvedLoopEnd - LoopPrewarmSeconds );
			if ( state.Current.Time >= preloadStartTime )
			{
				state.Next = PlayLoopHandle( state, nextStartTime );
				UpdateLoopHandle( state.Next, 0f, pitch, followParent );
				if ( state.Next.IsValid() )
					XCarSoundDebug.Info( $"{GameObject.Name}: prewarmed loop '{path}' at {state.Current.Time:0.000}/{resolvedLoopEnd:0.000}s" );
			}
		}

		if ( state.Next.IsValid() && hasKnownLoopEnd )
		{
			float crossfadeStartTime = Math.Max( nextStartTime, resolvedLoopEnd - LoopCrossfadeSeconds );
			if ( state.Current.Time >= crossfadeStartTime )
			{
				float crossfadeProgress = Math.Clamp(
					(state.Current.Time - crossfadeStartTime) / LoopCrossfadeSeconds,
					0f,
					1f
				);
				currentGain = 1f - crossfadeProgress;
				nextGain = crossfadeProgress;
			}
		}

		UpdateLoopHandle( state.Current, volume * currentGain, pitch, followParent );
		UpdateLoopHandle( state.Next, volume * nextGain, pitch, followParent );

		if ( state.Next.IsValid() && nextGain >= 0.999f )
		{
			if ( state.Current.IsValid() ) state.Current.Stop();
			state.Current = state.Next;
			state.Next = default;
			if ( loopStartTime > 0f ) state.IntroPlayed = true;
			XCarSoundDebug.Info( $"{GameObject.Name}: loop handoff '{path}' completed" );
		}
	}

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless )
			return;

		// Клаксон — только у владельца и если он за рулем
		if ( !IsProxy && IsDriver )
			UpdateHornInput();

		float hornMult = 1f;
		if ( this is VeloxNeoChassis chSound && chSound.VehicleSoundTune is not null )
			hornMult = Math.Clamp( chSound.VehicleSoundTune.HornVolumeMult, 0f, 5f );
		float hornLoopEnd = HornLoopEndOverrideSeconds > 0f ? HornLoopEndOverrideSeconds : HornLoopDefaultEnd;
		UpdateOverlapLoop( _hornLoop, HornSoundPath, _hornActive ? hornMult : 0f, 1f, 0f, hornLoopEnd, true, true );

		// Запуск двигателя
		if ( EngineIgnition && !_lastIgnition )
		{
			var ignSf = EnsureOneShotFile( EngineStartPath );
			if ( ignSf.IsValid() ) _ignitionHandle = Sound.PlayFile( ignSf );
			_ignitionStopTime = Time.Now + 1.0f;
			XCarSoundDebug.Info( $"{GameObject.Name}: ignition sound start '{EngineStartPath}'" );
			if ( _ignitionHandle.IsValid() )
			{
				_ignitionHandle.Position = WorldPosition;
				_ignitionHandle.Volume = VehicleSoundVolume;
			}
		}
		_lastIgnition = EngineIgnition;

		if ( _ignitionHandle.IsValid() && Time.Now >= _ignitionStopTime )
			_ignitionHandle.Stop();

		// Переключение передачи
		if ( Transmission.IsValid() && Transmission.Gear != _lastGear )
		{
			if ( _lastGear != 0 && GearShiftSound is not null && GearShiftSound.IsValid() )
			{
				var shiftSound = Sound.Play( GearShiftSound, WorldPosition );
				if ( shiftSound.IsValid() ) shiftSound.Volume = ShiftSoundVolume;
				XCarSoundDebug.Info( $"{GameObject.Name}: gear shift sound gear={Transmission.Gear}" );
			}
			_lastGear = Transmission.Gear;
		}

		// Торможение двигателем
		bool engineRunning = Engine.IsValid() && Engine.IsRunning;
		bool isDecel = engineRunning
			&& Throttle < 0.05f
			&& TotalSpeed > 200f
			&& Transmission.IsValid() && Transmission.Gear > 0;

		_decelFade = isDecel ? 1f : 0f;

		float decelPitch = Engine.IsValid() ? 0.9f + Engine.RPMPercent * 0.2f : 1f;
		float tormojenieLoopEnd = TormojenieLoopEndOverrideSeconds > 0f ? TormojenieLoopEndOverrideSeconds : TormojenieLoopDefaultEnd;
		UpdateOverlapLoop( _tormojenieLoop, TormojenieSoundPath, _decelFade * VehicleSoundVolume, decelPitch, 0f, tormojenieLoopEnd );

		// Задняя передача
		bool isReverse = engineRunning && Transmission.IsValid() && Transmission.Gear < 0;
		_reverseFade = isReverse ? 1f : 0f;
		float revLoopStart = ReverseLoopStartOverrideSeconds > 0f ? ReverseLoopStartOverrideSeconds : ReverseLoopIntroDefault;
		float revLoopEnd = ReverseLoopEndOverrideSeconds > 0f ? ReverseLoopEndOverrideSeconds : ReverseLoopCycleEndDefault;
		UpdateOverlapLoop( _reverseLoop, ReverseSoundPath, _reverseFade * ReverseSoundVolume, 1f, revLoopStart, revLoopEnd );

		float speedKmh = TotalSpeed.InchToMeter() * 3.6f;
		float totalSlip = 0f;
		float maxSlip = 0f;
		int groundedWheels = 0;
		if ( Wheels is not null )
		{
			foreach ( var wheel in Wheels )
			{
				if ( wheel is null || !wheel.IsValid() || !wheel.IsOnGround )
					continue;

				groundedWheels++;
				totalSlip += wheel.NormalizedSlip;
				maxSlip = Math.Max( maxSlip, wheel.NormalizedSlip );
			}
		}

		float averageSlip = groundedWheels > 0 ? totalSlip / groundedWheels : 0f;
		float combinedSlip = Math.Max( averageSlip, maxSlip * 0.85f );
		bool shouldTireSkid = groundedWheels > 0 && speedKmh >= TireSkidMinSpeedKmh && combinedSlip > 0.6f;
		float tireSkidSpeedFactor = Math.Clamp( (speedKmh - TireSkidMinSpeedKmh) / 45f, 0f, 1f );
		float tireSkidSteerFactor = Math.Clamp( Math.Abs( SteeringAngle ), 0f, 1f );
		float tireSkidBrakeFactor = Math.Max( Handbrake, Brakes );
		float tireSkidSlipFactor = Math.Clamp( (combinedSlip - 0.6f) / 0.55f, 0f, 1f );
		float tireSkidVolume = shouldTireSkid
			? (0.04f + tireSkidSlipFactor * 0.26f + tireSkidSpeedFactor * 0.12f + tireSkidBrakeFactor * 0.06f + tireSkidSteerFactor * 0.04f) * VehicleSoundVolume * 0.8f
			: 0f;
		float tireSkidPitch = 0.9f + tireSkidSpeedFactor * 0.18f;
		UpdateOverlapLoop( _tireSkidLoop, TireSkidPath, tireSkidVolume, tireSkidPitch, 0f, TireSkidLoopEnd, false, false );

		// Глушим engine stream: reverse — полностью, decel — на 80%
		if ( Engine.IsValid() )
			Engine.ExternalVolumeMult = (1f - _reverseFade) * (1f - _decelFade * 0.8f);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		_hornLoop.StopAll();
		_tormojenieLoop.StopAll();
		_reverseLoop.StopAll();
		_tireSkidLoop.StopAll();
		_oneShotFiles.Clear();
		_hornActive = false;
	}

	private Vector3 GetCollisionReferencePosition()
	{
		return Body.IsValid()
			? WorldTransform.PointToWorld( InitMassCenter )
			: WorldPosition;
	}

	private static float GetScrapeAlignmentDot( Vector3 vehicleCenter, Vector3 impactPosition, Vector3 relativeSpeed, Vector3 fallbackDirection )
	{
		Vector3 impactDirection = (impactPosition - vehicleCenter).WithZ( 0f );
		if ( impactDirection.Length < 0.001f )
			impactDirection = fallbackDirection.WithZ( 0f );

		Vector3 incomingDirection = (-relativeSpeed).WithZ( 0f );
		if ( incomingDirection.Length < 0.001f )
			incomingDirection = fallbackDirection.WithZ( 0f );

		if ( impactDirection.Length < 0.001f || incomingDirection.Length < 0.001f )
			return 1f;

		return impactDirection.Normal.Dot( incomingDirection.Normal );
	}

	private void PlayCrashSound( string path, Vector3 position, float volume, float cooldownSeconds, ref RealTimeUntil cooldown, string kind, float speed )
	{
		if ( Application.IsHeadless )
			return;

		if ( !cooldown )
		{
			XCarSoundDebug.Info( $"{GameObject.Name}: {kind} cooldown speed={speed:0}" );
			return;
		}

		var soundFile = EnsureOneShotFile( path );
		var resolvedPath = path;
		if ( soundFile is null || !soundFile.IsValid() )
		{
			XCarSoundDebug.Warn( $"{GameObject.Name}: {kind} failed to load '{path}'" );
			return;
		}

		float pitch = Game.Random.Float( 0.96f, 1.04f );
		var handle = Sound.PlayFile( soundFile );
		if ( !handle.IsValid() )
		{
			XCarSoundDebug.Warn( $"{GameObject.Name}: {kind} failed to play '{resolvedPath}'" );
			return;
		}

		handle.Position = position;
		handle.Volume = volume;
		handle.Pitch = pitch;
		cooldown = cooldownSeconds;
		XCarSoundDebug.Info( $"{GameObject.Name}: {kind} played speed={speed:0} volume={volume:0.00} path='{resolvedPath}'" );
	}

	void ICollisionListener.OnCollisionStart( Collision collision )
	{
		var speed = MathF.Abs( collision.Contact.NormalSpeed );
		var otherGo = collision.Other.GameObject;
		var otherPhysicsBody = collision.Other.Body;
		var vehicle = GameObject.Root.Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndDescendants );

		Player hitPlayer = null;
		if ( otherGo.IsValid() )
			hitPlayer = otherGo.Root.Components.Get<Player>( FindMode.EverythingInSelfAndDescendants );

		static Player PlayerFromController( PlayerController controller )
		{
			if ( !controller.IsValid() )
				return null;
			return controller.GameObject.Components.Get<Player>( FindMode.EverythingInSelfAndAncestors );
		}

		static bool IsOtherPlayersVehicle( VeloxNeoVehicle vehicle, Player player )
		{
			if ( !vehicle.IsValid() || !player.IsValid() )
				return false;

			var playerOwner = player.Network.Owner;
			if ( playerOwner is null )
				return false;

			var vehicleOwner = vehicle.GameObject.Network.Owner;
			if ( vehicleOwner is null )
				vehicleOwner = Ownable.FindInSelfOrAncestors( vehicle.GameObject )?.Owner;

			return vehicleOwner is not null && vehicleOwner != playerOwner;
		}

		static bool ShouldIgnoreVehicleCrashForPlayer( VeloxNeoVehicle vehicle, Player player )
		{
			return player.IsValid()
				&& (player.IgnoreOtherPlayerVehicleCrashes || player.IgnoreOtherPlayerVehicleSeatCrashes)
				&& IsOtherPlayersVehicle( vehicle, player );
		}

		if ( ShouldIgnoreVehicleCrashForPlayer( vehicle, hitPlayer ) )
			return;

		if ( speed >= MidCrashMinSpeed && this is VeloxNeoChassis chassis )
			Sandbox.UI.SkillChainHud.NotifyLocalVehicleCrash( chassis, speed );

		if ( vehicle.IsValid() )
		{
			if ( ShouldIgnoreVehicleCrashForPlayer( vehicle, PlayerFromController( vehicle.Driver ) ) )
				return;

			foreach ( var pass in vehicle.Passengers )
			{
				if ( ShouldIgnoreVehicleCrashForPlayer( vehicle, PlayerFromController( pass ) ) )
					return;
			}
		}

		if ( vehicle is VeloxNeoCar taxiCar )
			taxiCar.NotifyTaxiPassengerImpact( speed );

		// Только клиент (симулирующий машину) считает и отправляет урон на сервер.
		if ( !IsProxy )
		{
			var crushDmg = GetPlayerVehicleCrushDamage( speed );
			if ( crushDmg > 0f )
			{
				var contact = collision.Contact.Point;
				var origin = WorldPosition;

				void ApplyCrush( Player target )
				{
					if ( !target.IsValid() )
						return;
					target.TakeCollisionDamage( crushDmg, contact, origin );
				}

				// Пешеход / другой игрок снаружи (не пассажир этой машины)
				if ( otherGo.IsValid() && hitPlayer.IsValid() )
				{
					var isOurOccupant = vehicle.IsValid()
						&& ( vehicle.Driver == hitPlayer.Controller
							|| ( vehicle.Passengers is { } p && p.Contains( hitPlayer.Controller ) ) );
					if ( !isOurOccupant )
						ApplyCrush( hitPlayer );
				}

				// Водитель и пассажиры (в т.ч. удар в стену: other без Player, но |NormalSpeed| большой)
				if ( vehicle.IsValid() )
				{
					ApplyCrush( PlayerFromController( vehicle.Driver ) );
					foreach ( var pass in vehicle.Passengers )
						ApplyCrush( PlayerFromController( pass ) );
				}
			}
		}

		if ( XcPhyDebug )
		{
			var otherProxy = otherGo.IsValid() && otherGo.Network.IsProxy;
			
			Log.Info( $"====== XCPHYDEBUG: COLLISION ======" );
			Log.Info( $"[ME] Name: {GameObject.Name}, IsProxy: {IsProxy}, Mass: {Body.PhysicsBody.Mass}, Friction: {Collider.Friction}, CCD: {Body.EnhancedCcd}" );
			Log.Info( $"[ME] Velocity: {Body.Velocity}, AngularVel: {Body.AngularVelocity}" );
			
			if ( otherPhysicsBody.IsValid() )
			{
				var otherCollider = collision.Other.Shape.Collider as Collider;
				Log.Info( $"[OTHER] Name: {(otherGo.IsValid() ? otherGo.Name : "Map/World")}, IsProxy: {otherProxy}, Mass: {otherPhysicsBody.Mass}, Friction: {(otherCollider != null ? otherCollider.Friction.ToString() : "N/A")}" );
				Log.Info( $"[OTHER] Velocity: {otherPhysicsBody.Velocity}, AngularVel: {otherPhysicsBody.AngularVelocity}" );
			}
			else
			{
				Log.Info( $"[OTHER] Name: {(otherGo.IsValid() ? otherGo.Name : "Map/World")}, No RigidBody (Static object?)" );
			}
			
			Log.Info( $"[IMPACT] NormalSpeed: {collision.Contact.NormalSpeed:0.00}, Speed: {collision.Contact.Speed}" );
			Log.Info( $"===================================" );
		}

		if ( !IsProxy && otherGo.IsValid() && otherGo.Network.IsProxy && otherPhysicsBody.IsValid() )
		{
			if ( Body.IsValid() && Body.PhysicsBody.IsValid() )
			{
				if ( speed > 20f ) // Минимальная скорость сближения (~2 км/ч)
				{
					// Normal всегда указывает от Other к нам. Инвертируем, чтобы получить вектор удара от нас к Other.
					var impulseNormal = -collision.Contact.Normal;

					// Считаем силу удара, беря скорость машин и проецируя её на вектор нормали удара
					var myVelDot = Body.Velocity.Dot( impulseNormal );
					var otherVelDot = otherPhysicsBody.Velocity.Dot( impulseNormal );

					// Если другая машина почти стоит (ее общая скорость меньше ~5 км/ч),
					// или мы в сторону удара двигались быстрее, чем она
					if ( otherPhysicsBody.Velocity.LengthSquared < 1000f || myVelDot > otherVelDot )
					{
						var flatNormal = impulseNormal.WithZ( 0 );
						if ( flatNormal.LengthSquared > 0.01f )
							impulseNormal = flatNormal.Normal;

						// Увеличил множитель, так как неподвижные машины тяжелее сдвинуть
						var impulse = impulseNormal * speed * Body.PhysicsBody.Mass * 0.8f;

						if ( XcPhyDebug )
						{
							Log.Info( $"====== XCPHYDEBUG: RAMMING ======" );
							Log.Info( $"[RAM] I am aggressor! MyVelDot: {myVelDot:0.0}, TheirVelDot: {otherVelDot:0.0}, TheirSpeed: {otherPhysicsBody.Velocity.Length:0.0}" );
							Log.Info( $"[RAM] Pushing them. Normal: {impulseNormal}, Speed: {speed:0.00}, Impulse: {impulse}" );
						}

						var otherRb = otherGo.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndAncestors );
						if ( otherRb.IsValid() )
						{
							ApplyCollisionImpulse( otherRb, collision.Contact.Point, impulse );
						}
					}
				}
			}
		}

		if ( Application.IsHeadless )
			return;

		if ( speed < LightCrashMinSpeed )
			return;

		var impactPosition = collision.Contact.Point;
		var vehicleCenter = GetCollisionReferencePosition();
		var fallbackDirection = (impactPosition - vehicleCenter).Normal;
		var relativeSpeed = collision.Contact.Speed;
		var contactDot = GetScrapeAlignmentDot( vehicleCenter, impactPosition, relativeSpeed, fallbackDirection );
		var isScrape = speed >= ScrapeMinSpeed && contactDot < ScrapeDotThreshold;
		bool isHardHit = speed >= HardCrashMinSpeed;
		bool isMidHit = speed >= MidCrashMinSpeed;

		string selectedPath;
		string selectedKind;
		float selectedVolume;
		float selectedCooldown;
		bool useHardHaptics = false;

		if ( isHardHit )
		{
			selectedPath = HardCollisionPath;
			selectedKind = "crash_high";
			// На пороге силы удара = 1× громкости; в 2 раза сильнее порога = 2×, в 10 = 10× (база как раньше на нижней границе remapping).
			var hardHitStrengthRatio = speed / HardCrashMinSpeed;
			const float hardCrashBaseVolume = 0.80f;
			selectedVolume = hardHitStrengthRatio * hardCrashBaseVolume * VehicleSoundVolume;
			selectedCooldown = HardCrashCooldownSeconds;
			useHardHaptics = true;
		}
		else if ( isScrape )
		{
			selectedPath = VehicleScrapePath;
			selectedKind = "scrape";
			selectedVolume = MathX.Remap( speed, LightCrashMinSpeed, HardCrashMinSpeed, 0.22f, 0.40f, true ) * VehicleSoundVolume;
			selectedCooldown = ScrapeCooldownSeconds;
		}
		else if ( isMidHit )
		{
			selectedPath = MidCollisionPath;
			selectedKind = "crash_mid";
			selectedVolume = MathX.Remap( speed, MidCrashMinSpeed, HardCrashMinSpeed, 0.6f, 0.75f, true ) * VehicleSoundVolume;
			selectedCooldown = ScrapeCooldownSeconds;
		}
		else
		{
			selectedPath = SoftCollisionPath;
			selectedKind = "crash_light";
			selectedVolume = MathX.Remap( speed, LightCrashMinSpeed, MidCrashMinSpeed, 0.3f, 0.5f, true ) * VehicleSoundVolume;
			selectedCooldown = LightCrashCooldownSeconds;
		}

		XCarSoundDebug.Info( $"{GameObject.Name}: collision speed={speed:0} dot={contactDot:0.00} selected={selectedKind} scrape={isScrape}" );

		if ( useHardHaptics )
		{
			PlayCrashSound( selectedPath, impactPosition, selectedVolume, selectedCooldown, ref _hardCrashCooldown, selectedKind, speed );
			TriggerHaptics( HapticEffect.HardImpact );
		}
		else if ( selectedKind == "crash_mid" )
		{
			PlayCrashSound( selectedPath, impactPosition, selectedVolume, selectedCooldown, ref _scrapeCooldown, selectedKind, speed );
			TriggerHaptics( HapticEffect.SoftImpact );
		}
		else
		{
			PlayCrashSound( selectedPath, impactPosition, selectedVolume, selectedCooldown, ref _lightCrashCooldown, selectedKind, speed );
		}
	}
}
