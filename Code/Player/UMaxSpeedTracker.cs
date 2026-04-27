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
	/// <summary> Host measures speed (<see cref="PlayerMaxSpeedRecord"/>); must not be overwritten by owner client (default Sync). </summary>
	[Property, Sync( SyncFlags.FromHost )]
	public float MaxSpeedKmh { get; set; }

	[Property, Sync( SyncFlags.FromHost )]
	public string MaxSpeedVehicleId { get; set; } = "";

	public PlayerData PlayerData => Components.Get<PlayerData>();

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		if ( !IsOfflineOrHost )
			return;

		_ = PullInitialFromCloudAsync();
	}

	/// <summary> Called from movement recorder on host / offline. </summary>
	public void RecordSpeed( float speedKmh, string vehicleId )
	{
		if ( !IsOfflineOrHost )
			return;

		ApplySpeedFromTrustedOwner( speedKmh, vehicleId );
	}

	/// <summary> Host-only: applied after Rpc validation from owner client (server sim often has wrong velocity). </summary>
	internal void ApplySpeedFromTrustedOwner( float speedKmh, string vehicleId )
	{
		if ( speedKmh <= MaxSpeedKmh )
			return;

		MaxSpeedKmh = speedKmh;
		MaxSpeedVehicleId = (vehicleId ?? "").Trim();
		if ( PlayerData.IsValid() )
		{
			PlayerData.MaxSpeedKmhRecord = MaxSpeedKmh;
			PlayerData.MaxSpeedVehicleIdRecord = MaxSpeedVehicleId;
		}

		PlayerStatsCloudSync.RequestImmediateSyncFromScene( GameObject.Scene );
	}

	private async Task PullInitialFromCloudAsync()
	{
		try
		{
			var pd = Components.Get<PlayerData>();
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				return;

			var snap = await PlayerStatsHttp.GetSnapshotAsync();
			if ( snap is null )
				return;
			if ( !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				return;
			if ( snap.TryGetValue( pd.SteamId, out var row ) && row is not null )
			{
				MaxSpeedKmh = Math.Max( MaxSpeedKmh, row.MaxSpeedKmh );
				MaxSpeedVehicleId = row.MaxSpeedVehicleId ?? "";
				if ( pd.IsValid() )
				{
					pd.MaxSpeedKmhRecord = MaxSpeedKmh;
					pd.MaxSpeedVehicleIdRecord = MaxSpeedVehicleId;
				}
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"UMaxSpeedTracker: cloud load failed: {e.Message}" );
		}
	}
}
