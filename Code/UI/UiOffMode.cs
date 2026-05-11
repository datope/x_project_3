using System.Linq;
using Sandbox;

/// <summary>
/// Client-only: hides <see cref="ScreenPanel"/> trees and painter HUD that respects <see cref="Player.WantsHideHud"/> (health/speed column, taxi world pin, etc.).
/// </summary>
public static class UiOffMode
{
	public static bool Hidden { get; private set; }

	[ConCmd( "uioff", Help = "Hide all screen UI: uioff 1 (hide), uioff 0 (show)." )]
	public static void UiOff( int state = 1 )
	{
		if ( Application.IsDedicatedServer )
			return;

		Hidden = state != 0;
		ApplyOpacity();
	}

	/// <summary> Re-applies opacity so ScreenPanels spawned later stay hidden. </summary>
	public static void Maintain()
	{
		if ( !Hidden || Application.IsDedicatedServer || !Game.IsPlaying )
			return;

		ApplyOpacity();
	}

	private static void ApplyOpacity()
	{
		var opacity = Hidden ? 0f : 1f;

		foreach ( var scene in Sandbox.Scene.All.Where( s => s is { IsValid: true } ) )
		{
			foreach ( var sp in scene.GetAllComponents<ScreenPanel>() )
			{
				if ( sp.IsValid() )
					sp.Opacity = opacity;
			}
		}
	}
}
