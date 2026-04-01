using System;
using Sandbox;

namespace SimDrive;


public partial class DriveWheel
{

	[Property] private GameObject SmokeObject { get; set; }
	public const float MIN_DRIFT_ANGLE = 10f;
	public const float MIN_DRIFT_SPEED = 30f;
	public const float MAX_DRIFT_ANGLE = 110f;
	private float smokeMul;
	private float timeMul;
	protected override void OnStart()
	{
		base.OnStart();

		if ( CompoundWheelCollider && GameObject.IsValid() && Components.Get<SphereCollider>( FindMode.EnabledInSelfAndDescendants ) is null )
		{
			var sphere = Components.Create<SphereCollider>();
			sphere.Center = Vector3.Zero;
			sphere.Radius = Radius.MeterToInch();
		}

		if ( SmokeObject is null || !SmokeObject.IsValid() )
			return;

		var emitter = SmokeObject.Components.Get<ParticleSphereEmitter>( FindMode.EverythingInSelfAndDescendants );
		if ( emitter is not null )
			emitter.Enabled = false;
		var effect = SmokeObject.Components.Get<ParticleEffect>( FindMode.EverythingInSelfAndDescendants );
		if ( effect is not null )
		{
			effect.OnStep = OnStep;
			effect.OnParticleCreated = OnParticleCreated;
		}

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
		if ( SmokeObject is null || !SmokeObject.IsValid() || Vehicle is null || !Vehicle.IsValid() )
			return;

		SmokeObject.WorldPosition = ContactPosition + Vehicle.WorldRotation.Down * Radius.MeterToInch();
		smokeMul = Math.Max( 0, GetSlip() - 3 );

		bool density = false;

		if ( smokeMul > 0 )
			density = true;
		var emitter = SmokeObject.Components.Get<ParticleSphereEmitter>( FindMode.EverythingInSelfAndDescendants );
		emitter.Enabled = density;
		emitter.Radius = 0f;
		emitter.Velocity = 0;
		emitter.Duration = 5;
		emitter.Burst = 1;
		emitter.Rate = smokeMul * 10f;
		emitter.RateOverDistance = 0f;

		var effect = SmokeObject.Components.Get<ParticleEffect>( FindMode.EverythingInSelfAndDescendants );

		effect.MaxParticles = 500;
		effect.Damping = 0.9f;
		effect.ApplyRotation = true;
		effect.ApplyShape = true;

		effect.Roll = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Seed,
			ConstantA = 0,
			ConstantB = 360,
		};

		effect.Scale = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Life,
			ConstantA = 10,
			ConstantB = 100,
		};
		effect.StartDelay = 0.025f + (1 - smokeMul) * 0.03f;

		effect.ApplyColor = true;
		effect.Gradient = new()
		{
			Type = ParticleGradient.ValueType.Range,
			Evaluation = ParticleGradient.EvaluationType.Particle,
			ConstantA = Color.White,
			ConstantB = Color.Transparent,
		};
		effect.StartVelocity = new()
		{
			Type = ParticleFloat.ValueType.Range,
			Evaluation = ParticleFloat.EvaluationType.Seed,
			ConstantA = 10,
			ConstantB = 70,
		};
		effect.Force = true;
		effect.InitialVelocity = hitForwardDirection * LongitudinalSlip * 10f;
		effect.ForceDirection = 0;
		effect.SheetSequence = true;
		effect.SequenceSpeed = 0.5f;
		effect.SequenceTime = 1f;


	}
}
