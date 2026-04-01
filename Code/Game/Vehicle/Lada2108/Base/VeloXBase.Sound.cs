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

	[Property, Feature( "Effects" ), Group( "Particle" )]
	public GameObject MetalImpactEffect { get; protected set; } = GameObject.GetPrefab( "effects/metal_impact.prefab" );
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
