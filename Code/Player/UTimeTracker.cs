using Sandbox;
using System;
using System.Threading.Tasks;

[Title( "UTime Tracker" )]
[Category( "Player" )]
public sealed class UTimeTracker : Component
{
	[Property, Sync]
	public double TotalTime { get; set; }

	[Property, Sync]
	public double SessionTime { get; set; }

	public PlayerData PlayerData => Components.Get<PlayerData>();

	/// <summary> True once the initial cloud row has been applied or confirmed missing. </summary>
	public bool CloudDataLoaded { get; private set; }

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;
	private const float CloudPullRetrySeconds = 2f;
	private TimeSince _sinceCloudPullAttempt;
	private bool _cloudPullInFlight;
	private bool _cloudPullAttempted;

	protected override void OnStart()
	{
		if ( IsOfflineOrHost )
		{
			SessionTime = 0;
			TryStartCloudPull();
		}
		else if ( !IsProxy )
		{
			// Clients use PlayerStatsCloudSync as the single snapshot fetcher.
			CloudDataLoaded = true;
		}
	}

	protected override void OnUpdate()
	{
		if ( IsOfflineOrHost && !CloudDataLoaded )
			TryStartCloudPull();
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

	private void TryStartCloudPull()
	{
		if ( CloudDataLoaded || _cloudPullInFlight )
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

			var localPd = Player.FindLocalPlayer()?.PlayerData;
			if ( localPd is { IsValid: true } && localPd == pd )
			{
				OnboardingFlow.TryStartForCloudRow( result.Row );
			}

			if ( result.Row is { } row )
			{
				if ( IsOfflineOrHost )
				{
					if ( pd.IsValid() && !EconomyService.HasPendingTransactions( pd.SteamId ) )
						pd.Money = row.Money;

					TotalTime = Math.Max( TotalTime, row.TotalTime );
					if ( !string.IsNullOrWhiteSpace( row.SoundCloudPlaylistUrl ) )
					{
						var norm = SoundCloudPlaylistHelper.NormalizePlaylistInput( row.SoundCloudPlaylistUrl );
						if ( !string.IsNullOrWhiteSpace( norm ) && pd.IsValid() )
							pd.SoundCloudPlaylistUrl = norm;
					}
				}
			}

			// Cakes use the local per-player cache updated by TryGetPlayerStatsAsync above.
			if ( localPd is { IsValid: true } && localPd == pd )
				CakeCollectionTracker.ApplyFromSnapshot( pd.SteamId );

			loaded = true;
		}
		catch ( Exception e )
		{
			Log.Warning( $"UTimeTracker: cloud load failed: {e.Message}" );
		}

		_cloudPullInFlight = false;
		if ( loaded )
			CloudDataLoaded = true;
	}
}
