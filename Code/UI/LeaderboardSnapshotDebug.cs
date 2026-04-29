using Sandbox;

namespace Sandbox.UI;

/// <summary>
/// Dev switch for proving that leaderboard UI no longer depends on the full player stats snapshot.
/// </summary>
public static class LeaderboardSnapshotDebug
{
	/// <summary>
	/// Dev build default: do not hide paged leaderboard API issues behind the local player row cache.
	/// </summary>
	public static bool DisableSnapshotFallback { get; private set; } = true;

	[ConCmd( "ssoff", Help = "Toggle leaderboard snapshot fallback. Usage: ssoff 1 disables fallback, ssoff 0 enables fallback. Developer only." )]
	public static void SnapshotFallbackOff( int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( Connection.Local ) )
		{
			Log.Warning( "ssoff: developer access required" );
			return;
		}

		DisableSnapshotFallback = state != 0;
		Log.Info( $"Snapshot fallback {(DisableSnapshotFallback ? "disabled" : "enabled")}." );
	}
}
