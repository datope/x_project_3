using Sandbox;
using System;

namespace Lada2108;


public partial class Lada2108Wheel : Component
{
	private RealTimeUntil expandSoundCD;
	private RealTimeUntil contractSoundCD;
	private void DoSuspensionSounds( Lada2108Base vehicle, float change )
	{
		if ( change > 0.1f && expandSoundCD )
		{
			expandSoundCD = 0.3f;
			var ev = vehicle.SuspensionUpSound;
			if ( ev is not null && ev.IsValid() )
			{
				var sound = Sound.Play( ev, WorldPosition );
				if ( sound.IsValid() )
					sound.Volume = Math.Clamp( Math.Abs( change ) * 5f, 0, 0.5f );
			}
		}

		if ( change < -0.1f && contractSoundCD )
		{
			contractSoundCD = 0.3f;
			change = MathF.Abs( change );
			var ev = change > 0.3f ? vehicle.SuspensionHeavySound : vehicle.SuspensionDownSound;
			if ( ev is not null && ev.IsValid() )
			{
				var sound = Sound.Play( ev, WorldPosition );
				if ( sound.IsValid() )
					sound.Volume = Math.Clamp( change * 5f, 0, 1 );
			}
		}
	}
}
