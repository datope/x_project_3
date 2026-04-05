using Sandbox;
using System;
using System.Collections.Generic;
using System.Threading;

namespace VeloX;


public partial class VeloXWheel
{

	private GameObject SmokeObject;
	public const float MIN_DRIFT_ANGLE = 10f;
	public const float MIN_DRIFT_SPEED = 30f;
	public const float MAX_DRIFT_ANGLE = 110f;
	private float smokeMul;
	private float timeMul;
	private ParticleSphereEmitter _cachedEmitter;
	private ParticleEffect _cachedEffect;
	protected override void OnStart()
	{
		base.OnStart();

		SmokeObject = GameObject.GetPrefab( "prefabs/particles/tire_smoke.prefab" )?.Clone( new CloneConfig() { Parent = GameObject, StartEnabled = true } );
		if ( !SmokeObject.IsValid() )
			return;
		SmokeObject.Flags = SmokeObject.Flags.WithFlag( GameObjectFlags.NotNetworked, true );

		_cachedEmitter = SmokeObject.Components.Get<ParticleSphereEmitter>( FindMode.EverythingInSelfAndDescendants );
		_cachedEmitter.Enabled = false;
		_cachedEffect = SmokeObject.Components.Get<ParticleEffect>( FindMode.EverythingInSelfAndDescendants );
		_cachedEffect.OnStep = OnStep;
		_cachedEffect.OnParticleCreated = OnParticleCreated;

		// Set particle properties once — they don't change per frame
		_cachedEffect.MaxParticles = 500;
		_cachedEffect.Damping = 0.9f;
		_cachedEffect.ApplyRotation = true;
		_cachedEffect.ApplyShape = true;
		_cachedEffect.Roll = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Seed,
			ConstantA = 0,
			ConstantB = 360,
		};
		_cachedEffect.Scale = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Life,
			ConstantA = 10,
			ConstantB = 100,
		};
		_cachedEffect.Force = true;
		_cachedEffect.ForceDirection = 0;
		_cachedEffect.SheetSequence = true;
		_cachedEffect.SequenceSpeed = 0.5f;
		_cachedEffect.SequenceTime = 1f;
		_cachedEffect.ApplyColor = true;
		_cachedEffect.Gradient = new()
		{
			Type = ParticleGradient.ValueType.Range,
			Evaluation = ParticleGradient.EvaluationType.Particle,
			ConstantA = Color.White,
			ConstantB = Color.Transparent,
		};
		_cachedEffect.StartVelocity = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Seed,
			ConstantA = 10,
			ConstantB = 70,
		};
	}

	private void OnStep( Particle particle, float dt )
	{

	}
	private void OnParticleCreated( Particle particle )
	{
		smokeMul = Math.Max( 0, GetSlip() - 3 );
		particle.Size = 0.7f + smokeMul * 0.3f;
	}
	public float GetSlip()
	{
		if ( !IsOnGround )
			return 0;
		var val = Math.Abs( LateralSlip ) + Math.Abs( LongitudinalSlip );
		timeMul = timeMul.LerpTo( val, 0.1f );

		//if ( timeMul > 2 )
		//	return val;
		return val * 5;
	}
	private void UpdateSmoke()
	{
		if ( SmokeObject is null || _cachedEmitter is null || _cachedEffect is null )
			return;

		SmokeObject.WorldPosition = ContactPosition + Vehicle.WorldRotation.Down * Radius.MeterToInch();
		smokeMul = Math.Max( 0, GetSlip() - 3 );

		bool density = smokeMul > 0;

		_cachedEmitter.Enabled = density;
		_cachedEmitter.Radius = 0f;
		_cachedEmitter.Velocity = 0;
		_cachedEmitter.Duration = 5;
		_cachedEmitter.Burst = 1;
		_cachedEmitter.Rate = smokeMul * 10f;
		_cachedEmitter.RateOverDistance = 0f;

		_cachedEffect.StartDelay = 0.025f + (1 - smokeMul) * 0.03f;
		_cachedEffect.InitialVelocity = hitForwardDirection * LongitudinalSlip * 10f;
	}
}
