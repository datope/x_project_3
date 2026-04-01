using Sandbox;
using System;

namespace SimDrive;


public partial class DriveWheel
{
	private RealTimeUntil expandSoundCD;
	private RealTimeUntil contractSoundCD;
	private void DoSuspensionSounds( DriveChassisBase vehicle, float change )
	{
		if ( change > 0.1f && expandSoundCD )
		{
			expandSoundCD = 0.3f;
			var sound = Sound.Play( vehicle.SuspensionUpSound, WorldPosition );
			sound.Volume = Math.Clamp( Math.Abs( change ) * 5f, 0, 0.5f );
		}

		if ( change < -0.1f && contractSoundCD )
		{
			contractSoundCD = 0.3f;
			change = MathF.Abs( change );
			var sound = Sound.Play( change > 0.3f ? vehicle.SuspensionHeavySound : vehicle.SuspensionDownSound, WorldPosition );
			sound.Volume = Math.Clamp( change * 5f, 0, 1 );
		}
	}
}
