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

	/// <summary> True once <see cref="PullInitialFromCloudAsync"/> has finished (success or failure). </summary>
	public bool CloudDataLoaded { get; private set; }

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		if ( IsOfflineOrHost )
		{
			SessionTime = 0;
			_ = PullInitialFromCloudAsync();
		}
		else if ( !IsProxy )
		{
			// Clients use PlayerStatsCloudSync as the single snapshot fetcher.
			CloudDataLoaded = true;
		}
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
		try
		{
			var pd = Components.Get<PlayerData>();
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				return;

			var result = await PlayerStatsHttp.TryGetSnapshotAsync();
			if ( !result.Success )
				return;
			var snap = result.Snapshot;
			// Host/offline owns playtime; keep its initial cloud load independent from client refreshes.
			PlayerStatsHttp.ReplaceSnapshot( snap );
			if ( !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				return;

			var localPd = Player.FindLocalPlayer()?.PlayerData;
			if ( localPd is { IsValid: true } && localPd == pd )
			{
				snap.TryGetValue( pd.SteamId, out var localRow );
				OnboardingFlow.TryStartForCloudRow( localRow );
			}

			if ( snap.TryGetValue( pd.SteamId, out var row ) && row is not null )
			{
				if ( IsOfflineOrHost )
				{
					TotalTime = Math.Max( TotalTime, row.TotalTime );
					if ( !string.IsNullOrWhiteSpace( row.SoundCloudPlaylistUrl ) )
					{
						var norm = SoundCloudPlaylistHelper.NormalizePlaylistInput( row.SoundCloudPlaylistUrl );
						if ( !string.IsNullOrWhiteSpace( norm ) && pd.IsValid() )
							pd.SoundCloudPlaylistUrl = norm;
					}
				}
			}

			// Cakes: same as speedtraps — read collected ids from LastSnapshot (after ReplaceSnapshot above).
			if ( localPd is { IsValid: true } && localPd == pd )
				CakeCollectionTracker.ApplyFromSnapshot( pd.SteamId );
		}
		catch ( Exception e )
		{
			Log.Warning( $"UTimeTracker: cloud load failed: {e.Message}" );
		}
		finally
		{
			CloudDataLoaded = true;
		}
	}
}
