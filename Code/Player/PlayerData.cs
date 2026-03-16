/// <summary>
/// Holds persistent player information like deaths, kills
/// </summary>
public sealed partial class PlayerData : Component
{
	/// <summary>
	/// Unique Id per each player and bot, equal to owning Player connection Id if it's a real player.
	/// </summary>
	[Property] public Guid PlayerId { get; set; }
	[Property] public long SteamId { get; set; } = -1L;
	[Property] public string DisplayName { get; set; }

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

	[Sync] public bool IsGodMode { get; set; }
	[Sync] public string Rank { get; set; } = "player";
	[Sync] public bool IsMuted { get; set; }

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
	public static IEnumerable<PlayerData> All => Game.ActiveScene.GetAll<PlayerData>();

	/// <summary>
	/// Get player data for a player
	/// </summary>
	/// <param name="connection"></param>
	/// <returns></returns>
	public static PlayerData For( Connection connection ) => connection == null ? default : For( connection.Id );

	/// <summary>
	/// Get player data for a player's id
	/// </summary>
	/// <param name="playerId"></param>
	/// <returns></returns>
	public static PlayerData For( Guid playerId )
	{
		return All.FirstOrDefault( x => x.PlayerId == playerId );
	}

	[Rpc.Broadcast]
	public void GiveRating( string ratingType )
	{
		// In a real production scenario, we should track who gave the rating
		// to prevent spam. For now, we'll just increment it.
		switch ( ratingType )
		{
			case "friendly": RatingFriendly++; break;
			case "pro": RatingPro++; break;
			case "creative": RatingCreative++; break;
			case "heart": RatingHeart++; break;
			case "smile": RatingSmile++; break;
			case "moon": RatingMoon++; break;
			case "circle": RatingCircle++; break;
			case "up": RatingUp++; break;
			case "square": RatingSquare++; break;
			case "gmod9": RatingGmod9++; break;
			case "orange": RatingOrange++; break;
			case "info": RatingInfo++; break;
			case "person": RatingPerson++; break;
			case "warning": RatingWarning++; break;
			case "gmod9pink": RatingGmod9Pink++; break;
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
