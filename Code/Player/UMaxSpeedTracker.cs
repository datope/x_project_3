using Sandbox;
using System;
using System.Threading.Tasks;

/// <summary>
/// Persists each player's highest recorded speed (km/h) by SteamId — snapshot via Railway (<see cref="PlayerStatsCloudSync"/>).
/// </summary>
[Title( "UMax Speed Tracker" )]
[Category( "Player" )]
public sealed class UMaxSpeedTracker : Component
{
	[Property, Sync]
	public float MaxSpeedKmh { get; set; }

	public PlayerData PlayerData => Components.Get<PlayerData>();

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		if ( !IsOfflineOrHost )
			return;

		_ = PullInitialFromCloudAsync();
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsOfflineOrHost )
			return;
	}

	/// <summary> Called from movement recorder on host / offline. </summary>
	public void RecordSpeed( float speedKmh )
	{
		if ( !IsOfflineOrHost )
			return;

		if ( speedKmh > PlayerStatsHttp.MaxLegitSpeedKmh )
			return;

		if ( speedKmh <= MaxSpeedKmh )
			return;

		MaxSpeedKmh = speedKmh;
		if ( PlayerData.IsValid() )
			PlayerData.MaxSpeedKmhRecord = MaxSpeedKmh;
	}

	private async Task PullInitialFromCloudAsync()
	{
		if ( !PlayerData.IsValid() || PlayerData.SteamId <= 0 )
			return;

		try
		{
			var snap = await PlayerStatsHttp.GetSnapshotAsync();
			if ( snap.TryGetValue( PlayerData.SteamId, out var row ) && row is not null )
			{
				var k = row.MaxSpeedKmh > PlayerStatsHttp.MaxLegitSpeedKmh ? 0f : row.MaxSpeedKmh;
				MaxSpeedKmh = Math.Max( MaxSpeedKmh, k );
				if ( PlayerData.IsValid() )
					PlayerData.MaxSpeedKmhRecord = MaxSpeedKmh;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"UMaxSpeedTracker: cloud load failed: {e.Message}" );
		}
	}
}
