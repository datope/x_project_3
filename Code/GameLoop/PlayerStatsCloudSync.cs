using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

/// <summary>
/// Host: every <see cref="SyncIntervalSeconds"/> POSTs online players to Railway <c>/api/player-stats</c> and refreshes <see cref="PlayerStatsHttp.LastSnapshot"/>.
/// </summary>
[Title( "Player Stats Cloud Sync" )]
[Category( "Game" )]
public sealed class PlayerStatsCloudSync : Component
{
	public const float SyncIntervalSeconds = 15f;

	[Property] public string ApiBaseUrl { get; set; } = PlayerStatsHttp.DefaultApiBaseUrl;

	/// <summary> Optional; match Railway <c>PLAYER_STATS_SECRET</c> when set (server allows POST without secret if env empty). </summary>
	[Property] public string SharedSecret { get; set; } = "";

	private TimeSince _sinceSync;
	private bool _didInitialSync;

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		PlayerStatsHttp.ApiBaseUrl = string.IsNullOrWhiteSpace( ApiBaseUrl ) ? PlayerStatsHttp.DefaultApiBaseUrl : ApiBaseUrl;
		PlayerStatsHttp.SharedSecret = SharedSecret ?? "";

		if ( !IsOfflineOrHost )
		{
			// Lazy load leaderboards for clients on connect
			_ = FetchInitialSnapshotAsync();
		}
	}

	private async Task FetchInitialSnapshotAsync()
	{
		try
		{
			var snap = await PlayerStatsHttp.GetSnapshotAsync();
			PlayerStatsHttp.ReplaceSnapshot( snap );
			var pd = Player.FindLocalPlayer()?.PlayerData;
			if ( pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			{
				snap.TryGetValue( pd.SteamId, out var localRow );
				OnboardingFlow.TryStartForCloudRow( localRow );
				CakeCollectionTracker.ApplyFromSnapshot( pd.SteamId );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsCloudSync: failed to fetch initial snapshot for client" );
		}
	}

	protected override void OnUpdate()
	{
		if ( !IsOfflineOrHost )
			return;

		if ( !_didInitialSync )
		{
			_didInitialSync = true;
			_sinceSync = 0;
			_ = RunSyncAsync();
			return;
		}

		if ( _sinceSync > SyncIntervalSeconds )
		{
			_sinceSync = 0;
			_ = RunSyncAsync();
		}
	}

	/// <summary> After a new max speed (or similar), push to Railway without waiting for the interval. Host only. </summary>
	public void RequestImmediateSync()
	{
		if ( !IsOfflineOrHost )
			return;
		_ = RunSyncAsync();
	}

	/// <summary> Find sync component in <paramref name="scene"/> (or <see cref="Game.ActiveScene"/>) and run one merge. </summary>
	public static void RequestImmediateSyncFromScene( Scene scene )
	{
		if ( !IsOfflineOrHost )
			return;
		var s = scene ?? Game.ActiveScene;
		if ( s is null || !s.IsValid() )
			return;
		foreach ( var c in s.GetAllComponents<PlayerStatsCloudSync>() )
		{
			if ( c.IsValid() )
				c.RequestImmediateSync();
		}
	}

	private async Task RunSyncAsync()
	{
		var batch = new Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData>();

		foreach ( var pd in PlayerData.All )
		{
			if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				continue;

			var ut = pd.Components.Get<UTimeTracker>();
			// Skip players whose cloud data hasn't finished loading — avoids overwriting their
			// saved playlist with the default that pd is initialised with.
			if ( ut.IsValid() && !ut.CloudDataLoaded )
				continue;

			var mx = pd.Components.Get<UMaxSpeedTracker>();
			var t = ut.IsValid() ? ut.TotalTime : 0d;
			var k = mx.IsValid() ? mx.MaxSpeedKmh : 0f;
			var maxSpeedVehicleId = mx.IsValid() ? mx.MaxSpeedVehicleId : "";
			if ( pd.MaxSpeedKmhRecord > k )
			{
				k = pd.MaxSpeedKmhRecord;
				maxSpeedVehicleId = pd.MaxSpeedVehicleIdRecord ?? "";
			}
			var onb = PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var prevRow ) && prevRow is not null
				? prevRow.OnboardingStep
				: 0;
			if ( Player.FindLocalPlayer()?.PlayerData == pd )
				onb = OnboardingFlow.CloudProgressStep;

			batch[pd.SteamId] = new PlayerStatsHttp.PlayerLocalStatsData
			{
				SteamId = pd.SteamId,
				TotalTime = t,
				MaxSpeedKmh = k,
				MaxSpeedVehicleId = maxSpeedVehicleId ?? "",
				Money = pd.Money,
				OnboardingStep = onb,
				SoundCloudPlaylistUrl = string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl )
					? SoundCloudPlaylistHelper.DefaultPlaylistUrl
					: pd.SoundCloudPlaylistUrl.Trim()
			};
		}

		try
		{
			var merged = await PlayerStatsHttp.PostMergeAsync( batch );
			PlayerStatsHttp.ReplaceSnapshot( merged );
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"PlayerStatsCloudSync: sync failed" );
		}

		// Refresh leaderboard AFTER sync (even on failure). Scene can be null if component was destroyed during async await.
		if ( Scene?.IsValid() == true )
		{
			foreach ( var s in Scene.GetAllComponents<PersistentLeaderboardState>() )
			{
				if ( s.IsValid() )
					s.RefreshFromCloud();
			}
		}
	}
}
