using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

/// <summary>
/// Host: every <see cref="SyncIntervalSeconds"/> POSTs online players to Railway <c>/api/player-stats</c>.
/// </summary>
[Title( "Player Stats Cloud Sync" )]
[Category( "Game" )]
public sealed class PlayerStatsCloudSync : Component
{
	public const float SyncIntervalSeconds = 15f;
	public const float ImmediateSyncCooldownSeconds = 15f;
	public const float ClientRefreshIntervalSeconds = 30f;
	public const float HostMoneyRefreshIntervalSeconds = 30f;
	public const float ClientLeaderboardRefreshCooldownSeconds = 10f;

	[Property] public string ApiBaseUrl { get; set; } = PlayerStatsHttp.DefaultApiBaseUrl;

	/// <summary> Optional; match Railway <c>PLAYER_STATS_SECRET</c> when set (server allows POST without secret if env empty). </summary>
	[Property] public string SharedSecret { get; set; } = "";

	private TimeSince _sinceSync;
	private TimeSince _sinceClientRefresh;
	private TimeSince _sinceHostMoneyRefresh;
	private bool _didInitialSync;
	private bool _didInitialClientRefresh;
	private bool _clientRefreshInFlight;
	private bool _hostMoneyRefreshInFlight;
	private bool _syncInFlight;
	private bool _didApplyOnboardingFromCloud;

	private static bool IsOfflineOrHost => !Networking.IsActive || Networking.IsHost;

	protected override void OnStart()
	{
		PlayerStatsHttp.ApiBaseUrl = string.IsNullOrWhiteSpace( ApiBaseUrl ) ? PlayerStatsHttp.DefaultApiBaseUrl : ApiBaseUrl;
		PlayerStatsHttp.SharedSecret = SharedSecret ?? "";
	}

	private async Task<bool> RunClientRefreshAsync( string reason )
	{
		if ( _clientRefreshInFlight )
			return false;

		_clientRefreshInFlight = true;
		var success = false;
		try
		{
			var pd = FindLocalPlayerData();
			if ( pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			{
				var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( pd.SteamId );
				if ( result.Success )
				{
					ApplyCloudRowToLocalPlayer( pd, result.Row );
					// Onboarding: one hydration from cloud per component lifetime; later refreshes must not
					// re-apply row.OnboardingStep or restart hints (avoids desync with local progress).
					if ( !_didApplyOnboardingFromCloud )
					{
						OnboardingFlow.TryStartForCloudRow( result.Row );
						_didApplyOnboardingFromCloud = true;
					}

					CakeCollectionTracker.ApplyFromSnapshot( pd.SteamId );
					success = true;
				}
			}
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"PlayerStatsCloudSync: client refresh failed ({reason})" );
		}

		_clientRefreshInFlight = false;
		return success;
	}

	private static void ApplyCloudRowToLocalPlayer( PlayerData pd, PlayerStatsHttp.PlayerLocalStatsData row )
	{
		if ( pd is null || !pd.IsValid() || row is null )
			return;

		if ( !EconomyService.HasPendingTransactions( pd.SteamId ) )
			pd.Money = row.Money;

		var ut = pd.Components.Get<UTimeTracker>();
		if ( ut.IsValid() )
			ut.TotalTime = Math.Max( ut.TotalTime, row.TotalTime );

		var mx = pd.Components.Get<UMaxSpeedTracker>();
		if ( mx.IsValid() )
		{
			mx.MaxSpeedKmh = Math.Max( mx.MaxSpeedKmh, row.MaxSpeedKmh );
			mx.MaxSpeedVehicleId = row.MaxSpeedVehicleId ?? "";
			pd.MaxSpeedKmhRecord = mx.MaxSpeedKmh;
			pd.MaxSpeedVehicleIdRecord = mx.MaxSpeedVehicleId;
		}

		if ( !string.IsNullOrWhiteSpace( row.SoundCloudPlaylistUrl ) )
		{
			var norm = SoundCloudPlaylistHelper.NormalizePlaylistInput( row.SoundCloudPlaylistUrl );
			if ( !string.IsNullOrWhiteSpace( norm ) )
				pd.SoundCloudPlaylistUrl = norm;
		}
	}

	private static PlayerData FindLocalPlayerData()
	{
		var fromPlayer = Player.FindLocalPlayer()?.PlayerData;
		if ( fromPlayer is { IsValid: true } )
			return fromPlayer;

		return PlayerData.All.FirstOrDefault( pd => pd is { IsValid: true } && pd.IsMe );
	}

	protected override void OnUpdate()
	{
		if ( !IsOfflineOrHost )
		{
			UpdateClientRefresh();
			return;
		}

		if ( !_didInitialSync )
		{
			_didInitialSync = true;
			_sinceSync = 0;
			_sinceHostMoneyRefresh = 0;
			_ = RunSyncAsync();
			_ = RunHostMoneyRefreshAsync( "initial" );
			return;
		}

		if ( _sinceHostMoneyRefresh > HostMoneyRefreshIntervalSeconds )
		{
			_sinceHostMoneyRefresh = 0;
			_ = RunHostMoneyRefreshAsync( "periodic" );
		}

		if ( _sinceSync > SyncIntervalSeconds )
		{
			_sinceSync = 0;
			_ = RunSyncAsync();
		}
	}

	private async Task RunHostMoneyRefreshAsync( string reason )
	{
		if ( _hostMoneyRefreshInFlight )
			return;

		_hostMoneyRefreshInFlight = true;
		try
		{
			foreach ( var pd in PlayerData.All.ToArray() )
			{
				if ( pd is not { IsValid: true } || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
					continue;
				if ( EconomyService.HasPendingTransactions( pd.SteamId ) )
					continue;

				var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( pd.SteamId );
				if ( result.Success && result.Row is not null && pd.IsValid() && !EconomyService.HasPendingTransactions( pd.SteamId ) )
					pd.Money = result.Row.Money;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"PlayerStatsCloudSync: host money refresh failed ({reason})" );
		}

		_hostMoneyRefreshInFlight = false;
	}

	private void UpdateClientRefresh()
	{
		if ( !_didInitialClientRefresh )
		{
			var pd = FindLocalPlayerData();
			if ( pd is not { IsValid: true } || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				return;

			_didInitialClientRefresh = true;
			_sinceClientRefresh = 0;
			_ = RunClientRefreshAsync( "initial" );
			return;
		}

		if ( _sinceClientRefresh > ClientRefreshIntervalSeconds )
		{
			_sinceClientRefresh = 0;
			_ = RunClientRefreshAsync( "periodic" );
			return;
		}

		if ( IsAnyLeaderboardOpen() && _sinceClientRefresh > ClientLeaderboardRefreshCooldownSeconds )
		{
			_sinceClientRefresh = 0;
			_ = RunClientRefreshAsync( "leaderboard" );
		}
	}

	private static bool IsAnyLeaderboardOpen() =>
		Sandbox.UI.TimeTrialLeaderboardHud.IsLeaderboardOpen
		|| Sandbox.UI.DragLeaderboardHud.IsLeaderboardOpen
		|| Sandbox.UI.SpeedTrapLeaderboardHud.IsLeaderboardOpen;

	/// <summary> After a new max speed (or similar), push to Railway without waiting for the interval. Host only. </summary>
	public void RequestImmediateSync()
	{
		if ( !IsOfflineOrHost )
			return;
		if ( _syncInFlight || _sinceSync < ImmediateSyncCooldownSeconds )
			return;

		_sinceSync = 0;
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
		if ( _syncInFlight )
			return;

		_syncInFlight = true;
		try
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
					OnboardingStep = onb,
					SoundCloudPlaylistUrl = string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl )
						? SoundCloudPlaylistHelper.DefaultPlaylistUrl
						: pd.SoundCloudPlaylistUrl.Trim()
				};
			}

			await PlayerStatsHttp.PostMergeAsync( batch );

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
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsCloudSync: sync canceled" );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsCloudSync: sync failed" );
		}
		finally
		{
			_syncInFlight = false;
		}
	}
}
