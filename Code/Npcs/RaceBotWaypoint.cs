using Sandbox;

namespace Sandbox.Npcs;

/// <summary>
/// Waypoint for race bot navigation.
/// </summary>
[Title( "Race Bot Waypoint" )]
[Category( "NPCs" )]
[Icon( "flag" )]
public sealed class RaceBotWaypoint : Component
{
	[Property, Sync( SyncFlags.FromHost )] public int Index { get; set; }
	[Property] public float TargetSpeed { get; set; } = 40f; // km/h default
	[Property] public float BrakeDistance { get; set; } = 300f; // inches before turn
	[Sync( SyncFlags.FromHost )] public bool WasPassed { get; set; }
	
	// Visual debug
	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Yellow;
		Gizmo.Draw.SolidSphere( Vector3.Zero, 20f );
		
		Gizmo.Draw.Color = Color.White;
		Gizmo.Draw.Text( $"WP {Index}", WorldTransform, "Poppins", 16 );
	}
}
