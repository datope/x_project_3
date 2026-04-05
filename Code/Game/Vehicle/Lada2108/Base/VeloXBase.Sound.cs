using System;

namespace Lada2108;

public abstract partial class Lada2108Base : Component, Component.ICollisionListener
{

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionHeavySound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/suspension/compress_heavy.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionDownSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/suspension/pneumatic_down.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SuspensionUpSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/suspension/pneumatic_up.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent SoftCollisionSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/collisions/car_light.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent HardCollisionSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/collisions/car_heavy.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent VehicleScrapeSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "sounds/collisions/metal_scrape.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent EngineStartSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "xcars/2107new/sounds/zazhiganie.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" )]
	public SoundEvent GearShiftSound { get; protected set; } = ResourceLibrary.Get<SoundEvent>( "xcars/2107new/sounds/shift.sound" );

	[Property, Feature( "Effects" ), Group( "Sound" ), ResourceType( "mp3" )]
	public string HornSoundPath { get; protected set; } = "xcars/2107new/sounds/horn.mp3";

	[Property, Feature( "Effects" ), Group( "Particle" )]
	public GameObject MetalImpactEffect { get; protected set; } = GameObject.GetPrefab( "effects/metal_impact.prefab" );

	private bool _lastIgnition;
	private int _lastGear;
	private SoundHandle _hornHandle;

	[Rpc.Broadcast]
	private void StartHorn()
	{
		if ( Application.IsHeadless ) return;

		if ( !_hornHandle.IsValid() )
		{
			var sf = SoundFile.Load( HornSoundPath );
			if ( sf.IsValid() )
				_hornHandle = Sound.PlayFile( sf );
		}

		if ( _hornHandle.IsValid() )
		{
			_hornHandle.Parent = GameObject;
			_hornHandle.FollowParent = true;
			_hornHandle.Position = WorldPosition;
		}
	}

	[Rpc.Broadcast]
	private void StopHorn()
	{
		if ( Application.IsHeadless ) return;
		if ( _hornHandle.IsValid() ) _hornHandle.Stop();
	}

	private void UpdateHorn()
	{
		// Sandbox.Input.Keyboard — прямая проверка клавиши без регистрации action
		if ( Sandbox.Input.Keyboard.Pressed( "f" ) )
			StartHorn();
		else if ( _hornHandle.IsValid() && Sandbox.Input.Keyboard.Released( "f" ) )
			StopHorn();
	}

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless )
			return;

		// Клаксон — только у владельца машины (как meteorlab IsOwner)
		if ( !IsProxy )
		{
			UpdateHorn();
		}

		// Запуск двигателя
		if ( EngineIgnition && !_lastIgnition )
		{
			if ( EngineStartSound is not null && EngineStartSound.IsValid() )
				Sound.Play( EngineStartSound, WorldPosition );
		}
		_lastIgnition = EngineIgnition;

		// Переключение передачи
		if ( Transmission.IsValid() && Transmission.Gear != _lastGear )
		{
			if ( _lastGear != 0 && GearShiftSound is not null && GearShiftSound.IsValid() )
				Sound.Play( GearShiftSound, WorldPosition );
			_lastGear = Transmission.Gear;
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if ( _hornHandle.IsValid() ) _hornHandle.Stop();
	}

	void ICollisionListener.OnCollisionStart( Collision collision )
	{

		var speed = MathF.Abs( collision.Contact.NormalSpeed );
		var surfaceNormal = collision.Contact.Normal;
		if ( speed < 100 )
			return;

		var isHardHit = speed > 300;
		var volume = Math.Clamp( speed / 400f, 0, 1 );
		if ( SoftCollisionSound is not null && SoftCollisionSound.IsValid() )
		{
			var sound = Sound.Play( SoftCollisionSound, WorldPosition );
			if ( sound.IsValid() )
				sound.Volume = volume;
		}

		if ( isHardHit )
		{
			if ( HardCollisionSound is not null && HardCollisionSound.IsValid() )
			{
				var hardSound = Sound.Play( HardCollisionSound, WorldPosition );
				if ( hardSound.IsValid() )
					hardSound.Volume = volume;
			}
			TriggerHaptics( HapticEffect.HardImpact );
		}
		else if ( surfaceNormal.Dot( -collision.Contact.Speed.Normal ) < 0.5f )
		{
			if ( VehicleScrapeSound is not null && VehicleScrapeSound.IsValid() )
			{
				var scrapSound = Sound.Play( VehicleScrapeSound, WorldPosition );
				if ( scrapSound.IsValid() )
					scrapSound.Volume = 0.4f;
			}
			TriggerHaptics( HapticEffect.SoftImpact );
		}
	}
}
