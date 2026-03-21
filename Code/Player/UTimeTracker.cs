using Sandbox;
using System;
using System.Threading.Tasks;

[Title( "UTime Tracker" )]
[Category( "Player" )]
public sealed class UTimeTracker : Component
{
	[Property, Sync]
	public float TotalTime { get; set; }

	[Property, Sync]
	public float SessionTime { get; set; }

	public PlayerData PlayerData => Components.Get<PlayerData>();

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		if ( !IsOfflineOrHost )
			return;

		SessionTime = 0;
		_ = PullInitialFromCloudAsync();
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsOfflineOrHost )
			return;

		TotalTime += Time.Delta;
		SessionTime += Time.Delta;
	}

	protected override void OnDestroy()
	{
		// Финальное значение уходит следующим POST от PlayerStatsCloudSync (или при выходе хост успевает тик).
	}

	private async Task PullInitialFromCloudAsync()
	{
		if ( !PlayerData.IsValid() || PlayerData.SteamId <= 0 )
			return;

		try
		{
			var snap = await PlayerStatsHttp.GetSnapshotAsync();
			if ( snap.TryGetValue( PlayerData.SteamId, out var row ) && row is not null )
				TotalTime = Math.Max( TotalTime, row.TotalTime );
		}
		catch ( Exception e )
		{
			Log.Warning( $"UTimeTracker: cloud load failed: {e.Message}" );
		}
	}
}
