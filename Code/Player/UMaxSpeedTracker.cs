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
	private const float CloudPullRetrySeconds = 2f;
	private TimeSince _sinceCloudPullAttempt;
	private bool _cloudPullAttempted;
	private bool _cloudPullInFlight;
	private bool _cloudPullLoaded;

	protected override void OnStart()
	{
		if ( !IsOfflineOrHost )
			return;

		TryStartCloudPull();
	}

	protected override void OnUpdate()
	{
		if ( IsOfflineOrHost && !_cloudPullLoaded )
			TryStartCloudPull();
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
	}

	private void TryStartCloudPull()
	{
		if ( _cloudPullLoaded || _cloudPullInFlight )
			return;
		if ( _cloudPullAttempted && _sinceCloudPullAttempt < CloudPullRetrySeconds )
			return;

		var pd = Components.Get<PlayerData>();
		if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;

		_sinceCloudPullAttempt = 0;
		_cloudPullAttempted = true;
		_ = PullInitialFromCloudAsync( pd.SteamId );
	}

	private async Task PullInitialFromCloudAsync( long steamId )
	{
		_cloudPullInFlight = true;
		var loaded = false;
		try
		{
			var pd = Components.Get<PlayerData>();
			if ( pd is null || !pd.IsValid() || pd.SteamId != steamId )
			{
				_cloudPullInFlight = false;
				return;
			}

			var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( steamId );
			if ( !result.Success )
			{
				_cloudPullInFlight = false;
				return;
			}
			if ( !pd.IsValid() || pd.SteamId != steamId )
			{
				_cloudPullInFlight = false;
				return;
			}
			if ( result.Row is not null )
			{
				var row = result.Row;
				MaxSpeedKmh = Math.Max( MaxSpeedKmh, row.MaxSpeedKmh );
				MaxSpeedVehicleId = row.MaxSpeedVehicleId ?? "";
				if ( pd.IsValid() )
				{
					pd.MaxSpeedKmhRecord = MaxSpeedKmh;
					pd.MaxSpeedVehicleIdRecord = MaxSpeedVehicleId;
				}
			}

			loaded = true;
		}
		catch ( Exception e )
		{
			Log.Warning( $"UMaxSpeedTracker: cloud load failed: {e.Message}" );
		}

		_cloudPullInFlight = false;
		if ( loaded )
			_cloudPullLoaded = true;
	}
}
