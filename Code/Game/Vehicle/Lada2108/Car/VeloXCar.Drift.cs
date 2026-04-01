

using Sandbox;
using Sandbox.Audio;
using System;

namespace Lada2108;


public partial class Lada2108Chassis
{
	public const float MIN_DRIFT_ANGLE = 10f;
	public const float MIN_DRIFT_SPEED = 10f;
	public const float MAX_DRIFT_ANGLE = 110f;

	private static SoundFile _skidSound;
	private static bool _skidSoundLoadTried;

	private static SoundFile GetSkidSound()
	{
		if ( !_skidSoundLoadTried )
		{
			_skidSoundLoadTried = true;
			_skidSound = SoundFile.Load( "sounds/tire/skid.wav" );
		}
		return _skidSound;
	}

	private SoundHandle _skidHandle;
	private float targetPitch;
	private float targetVolume;
	public float GetDriftAngle()
	{
		if ( !IsOnGround )
			return 0;

		var velocity = Body.Velocity;
		var forward = WorldRotation.Forward;

		// Early exit if speed is too low
		if ( TotalSpeed < MIN_DRIFT_SPEED )
			return 0f;

		// Normalize the dot product calculation
		float dotProduct = velocity.Normal.Dot( forward );
		// Handle potential floating point precision issues
		float cosAngle = dotProduct;
		cosAngle = MathX.Clamp( cosAngle, -1f, 1f );

		// Calculate angle in degrees
		float angle = MathF.Abs( MathX.RadianToDegree( MathF.Acos( cosAngle ) ) );


		// Check if angle is within drift range
		if ( angle >= MIN_DRIFT_ANGLE && angle <= MAX_DRIFT_ANGLE )
			return angle;

		return 0f;
	}

	protected virtual void UpdateDrift( float dt )
	{
		if ( Wheels is null || Wheels.Count == 0 )
			return;

		var avgslip = 0f;
		foreach ( var item in Wheels )
			avgslip += item.NormalizedLongitudinalSlip + item.NormalizedLateralSlip;

		float mul = Math.Clamp( avgslip / Wheels.Count, 0, 2 );

		targetVolume = mul;
		targetPitch = 0.75f + 0.25f * mul;

		if ( mul > 0.1f && !_skidHandle.IsValid() )
		{
			var sf = GetSkidSound();
			if ( sf is not null && sf.IsLoaded )
			{
				_skidHandle = Sound.PlayFile( sf );
				if ( _skidHandle.IsValid() )
				{
					_skidHandle.Volume = 0.1f;
					_skidHandle.TargetMixer = Mixer.Default;
				}
			}
		}

		if ( !_skidHandle.IsValid() )
			return;
		_skidHandle.Pitch += (targetPitch - _skidHandle.Pitch) * dt * 5f;
		_skidHandle.Volume += (targetVolume - _skidHandle.Volume) * dt * 10f;
		_skidHandle.Position = WorldPosition;
	}
}
