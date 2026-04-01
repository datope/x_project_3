/// <summary>
/// Steam64 rules for this game + s&box networking.
/// </summary>
public static class SteamIdRules
{
	/// <summary>
	/// s&box bot placeholder (equivalent to STEAM_0:0:0 for the first bot) — not a real Steam account; must not be stored in player stats DB.
	/// </summary>
	public const long BotSteamIdSentinel = 90071996842377216L;

	public static bool IsUsableSteam64Id( long steamId ) =>
		steamId > 0 && steamId != BotSteamIdSentinel;
}
