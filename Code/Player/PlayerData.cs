using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Holds persistent player information like deaths, kills
/// </summary>
public sealed partial class PlayerData : Component
{
	[Sync] private string _playerId { get; set; }

	/// <summary>
	/// Unique Id per each player and bot, equal to owning Player connection Id if it's a real player.
	/// </summary>
	[Property]
	public Guid PlayerId
	{
		get => Guid.TryParse( _playerId, out var guid ) ? guid : Guid.Empty;
		set => _playerId = value.ToString();
	}

	[Property, Sync] public long SteamId { get; set; } = -1L;
	[Property, Sync] public string DisplayName { get; set; }

	[Sync] public int Kills { get; set; }
	[Sync] public int Deaths { get; set; }

	// SUI Ratings
	[Sync] public int RatingFriendly { get; set; }
	[Sync] public int RatingPro { get; set; }
	[Sync] public int RatingCreative { get; set; }
	[Sync] public int RatingHeart { get; set; }
	[Sync] public int RatingSmile { get; set; }
	[Sync] public int RatingMoon { get; set; }
	[Sync] public int RatingCircle { get; set; }
	[Sync] public int RatingUp { get; set; }
	[Sync] public int RatingSquare { get; set; }
	[Sync] public int RatingGmod9 { get; set; }
	[Sync] public int RatingOrange { get; set; }
	[Sync] public int RatingInfo { get; set; }
	[Sync] public int RatingPerson { get; set; }
	[Sync] public int RatingWarning { get; set; }
	[Sync] public int RatingGmod9Pink { get; set; }

	[Sync] public int RatingLove { get; set; }
	[Sync] public int RatingFunny { get; set; }
	[Sync] public int RatingCool { get; set; }
	[Sync] public int RatingShitty { get; set; }
	[Sync] public int RatingGay { get; set; }

	// Track who has already rated this player to enforce 1 vote per person per type
	// Store as "voterSteamId:ratingType"
	[Sync] public NetList<string> Voters { get; set; } = new();

	[Sync] public bool IsGodMode { get; set; }
	[Sync] public string Rank { get; set; } = "player";
	[Sync] public bool IsDisguisedAdmin { get; set; }
	[Sync] public bool IsMuted { get; set; }

	/// <summary> HUD / economy; host + sync from cloud (<see cref="PlayerStatsHttp"/>); default matches DB. </summary>
	[Sync( SyncFlags.FromHost )] public long Money { get; set; } = PlayerStatsHttp.DefaultStartingMoney;
	/// <summary> Shown next to JOB on HUD; empty → Racer. </summary>
	[Sync] public string JobTitle { get; set; } = "Racer";

	[Sync] public int LeaderboardPlaytimePlace { get; set; }
	[Sync] public int LeaderboardSpeedPlace { get; set; }
	[Sync] public int LeaderboardMoneyPlace { get; set; }
	/// <summary> Written on host with <see cref="UMaxSpeedTracker"/>; same owner/client overwrite issue as that property. </summary>
	[Sync( SyncFlags.FromHost )] public float MaxSpeedKmhRecord { get; set; }
	[Sync( SyncFlags.FromHost )] public string MaxSpeedVehicleIdRecord { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string ActiveVehicleId { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public int ActiveTuneStage { get; set; }

	public Connection Connection => Connection.Find( PlayerId );

	/// <summary>
	/// Is this player data me?
	/// </summary>
	public bool IsMe => PlayerId == Connection.Local.Id;

	/// <inheritdoc cref="Connection.Ping"/>
	public float Ping => Connection?.Ping ?? 0;

	/// <summary>
	/// Data for all players
	/// </summary>
	public static IEnumerable<PlayerData> All
	{
		get
		{
			var scene = Game.ActiveScene;
			if ( scene is null || !scene.IsValid )
				return Enumerable.Empty<PlayerData>();
			return scene.GetAll<PlayerData>();
		}
	}

	/// <summary>
	/// Get player data for a player
	/// </summary>
	/// <param name="connection"></param>
	/// <returns></returns>
	public static PlayerData For( Connection connection )
	{
		if ( connection == null ) return null;
		// Try matching by connection ID first, then fallback to SteamId for persistence across reconnects
		return All.FirstOrDefault( x => x.PlayerId == connection.Id || (x.SteamId > 0 && x.SteamId == (long)connection.SteamId) );
	}

	/// <summary>
	/// Get player data for a player's id
	/// </summary>
	/// <param name="playerId"></param>
	/// <returns></returns>
	public static PlayerData For( Guid playerId )
	{
		return All.FirstOrDefault( x => x.PlayerId == playerId );
	}

	public static PlayerData For( long steamId )
	{
		return All.FirstOrDefault( x => x.SteamId == steamId );
	}

	/// <summary> Owner client → host: server pawn velocity is often wrong; host merges into <see cref="UMaxSpeedTracker"/>. </summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void RpcSubmitSpeedSample( float speedKmh, string vehicleId )
	{
		if ( !Networking.IsHost )
			return;
		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;

		var mx = GameObject.Components.Get<UMaxSpeedTracker>();
		if ( !mx.IsValid )
			return;

		mx.ApplySpeedFromTrustedOwner( speedKmh, vehicleId );
	}

	[Rpc.Host]
	public void RpcSubmitTuneStatus( string vehicleId, int activeStage )
	{
		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;

		ActiveVehicleId = vehicleId ?? "";
		ActiveTuneStage = Math.Clamp( activeStage, 0, Sandbox.UI.VeloxNeoDriveTuneHud.MaxTuneStage );
	}

	[Rpc.Host]
	public void RpcRefreshMoneyFromCloud()
	{
		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;

		_ = RefreshMoneyFromCloudAsync();
	}

	[Rpc.Host]
	public void RpcSubmitSkillChainReward( string chainId, long money, long score, float multiplier, int eventsCount )
	{
		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;
		if ( money <= 0 || score <= 0 || eventsCount <= 0 )
			return;
		if ( string.IsNullOrWhiteSpace( chainId ) || !Guid.TryParse( chainId, out var parsedChainId ) || parsedChainId == Guid.Empty )
			return;

		EconomyService.AwardMoney(
			this,
			$"skillchain:{SteamId}:{parsedChainId:N}",
			money,
			"skill_chain",
			new Dictionary<string, object>
			{
				["score"] = score,
				["multiplier"] = Math.Round( multiplier, 2, MidpointRounding.AwayFromZero ),
				["eventsCount"] = eventsCount
			},
			showHudDelta: false );
	}

	[Rpc.Host]
	public void RpcSubmitCakePickupReward( int cakeId, int collectedCountAfterPickup )
	{
		if ( Rpc.Caller is null || (long)Rpc.Caller.SteamId != SteamId )
			return;

		CakePickupEconomy.ApplyHostRewards( this, cakeId, collectedCountAfterPickup );
	}

	private async Task RefreshMoneyFromCloudAsync()
	{
		var steamId = SteamId;
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( steamId );
		await GameTask.MainThread();

		if ( !IsValid || SteamId != steamId || !result.Success || result.Row is null )
			return;
		if ( EconomyService.HasPendingTransactions( steamId ) )
			return;

		Money = result.Row.Money;
	}

	public async Task LoadRatingsAsync()
	{
		if ( SteamId <= 0 ) return;

		try
		{
			var response = await Http.RequestStringAsync( $"https://f4menu-web-production.up.railway.app/api/ratings/{SteamId}" );
			if ( string.IsNullOrEmpty( response ) ) return;

			using var doc = JsonDocument.Parse( response );
			var root = doc.RootElement;

			if ( root.TryGetProperty( "love", out var love ) ) RatingLove = love.GetInt32();
			if ( root.TryGetProperty( "funny", out var funny ) ) RatingFunny = funny.GetInt32();
			if ( root.TryGetProperty( "cool", out var cool ) ) RatingCool = cool.GetInt32();
			if ( root.TryGetProperty( "shitty", out var shitty ) ) RatingShitty = shitty.GetInt32();
			if ( root.TryGetProperty( "gay", out var gay ) ) RatingGay = gay.GetInt32();

		if ( root.TryGetProperty( "voters", out var votersElement ) && votersElement.ValueKind == JsonValueKind.Array )
		{
			Voters.Clear();
			foreach ( var v in votersElement.EnumerateArray() )
			{
				if ( v.ValueKind == JsonValueKind.String )
				{
					Voters.Add( v.GetString() );
				}
				else if ( v.ValueKind == JsonValueKind.Number )
				{
					Voters.Add( v.GetInt64().ToString() );
				}
			}
		}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Failed to load ratings for {DisplayName}: {e.Message}" );
		}
	}

	/// <summary> Called from <see cref="ScoreboardHandler.RpcGiveRating"/> (Rpc.Caller valid there; pass voter explicitly). </summary>
	public void ApplyRatingToggle( string ratingType, long voterSteamId )
	{
		var voterId = voterSteamId;
		var voteKey = $"{voterId}:{ratingType}";
		bool alreadyVoted = Voters.Contains( voteKey );

		if ( alreadyVoted )
		{
			// Toggle OFF
			switch ( ratingType )
			{
				case "love": RatingLove = Math.Max( 0, RatingLove - 1 ); break;
				case "funny": RatingFunny = Math.Max( 0, RatingFunny - 1 ); break;
				case "cool": RatingCool = Math.Max( 0, RatingCool - 1 ); break;
				case "shitty": RatingShitty = Math.Max( 0, RatingShitty - 1 ); break;
				case "gay": RatingGay = Math.Max( 0, RatingGay - 1 ); break;
			}
			Voters.Remove( voteKey );
		}
		else
		{
			// Toggle ON
			switch ( ratingType )
			{
				case "love": RatingLove++; break;
				case "funny": RatingFunny++; break;
				case "cool": RatingCool++; break;
				case "shitty": RatingShitty++; break;
				case "gay": RatingGay++; break;
			}
			Voters.Add( voteKey );
		}

		if ( !Networking.IsHost )
			return;

		_ = SaveRatingToWebAsync( ratingType, voterId );
	}

	private async Task SaveRatingToWebAsync( string ratingType, long voterId )
	{
		try
		{
			var payload = JsonSerializer.Serialize( new { type = ratingType, voterId = voterId.ToString() } );
			await Http.RequestAsync( $"https://f4menu-web-production.up.railway.app/api/ratings/{SteamId}", "POST", new StringContent( payload, System.Text.Encoding.UTF8, "application/json" ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Failed to save rating for {DisplayName}: {e.Message}" );
		}
	}

	[Rpc.Broadcast]
	private void RpcAddStat( string identifier, int amount = 1 )
	{
		Sandbox.Services.Stats.Increment( identifier, amount );
	}

	/// <summary>
	/// Called on the host, calls a RPC on the player and adds a stat
	/// </summary>
	/// <param name="identifier"></param>
	/// <param name="amount"></param>
	public void AddStat( string identifier, int amount = 1 )
	{
		if ( Application.CheatsEnabled ) return;

		Assert.True( Networking.IsHost, "PlayerData.AddStat is host-only!" );

		using ( Rpc.FilterInclude( Connection ) )
		{
			RpcAddStat( identifier, amount );
		}
	}
}
