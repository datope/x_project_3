

using Sandbox;
using Sandbox.Audio;
using System;

namespace VeloxNeo;


public partial class VeloxNeoChassis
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
		if ( _skidHandle.IsValid() )
		{
			_skidHandle.Stop();
			_skidHandle = default;
		}
	}
}
