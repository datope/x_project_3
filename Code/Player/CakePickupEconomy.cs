using Sandbox;
using System.Collections.Generic;

/// <summary>
/// Per-cake and completion payouts. Duplicate cake ids and the completion bonus are rejected server-side by
/// stable <c>transactionId</c> values (same pattern as skill chain / tune purchases).
/// </summary>
public static class CakePickupEconomy
{
	public const long PerCakeMoney = 1000L;
	public const long CompletionBonusMoney = 100_000L;

	/// <summary> Optimistic HUD money delta, then host apply or RPC (pickup runs only for the local player). </summary>
	public static void OnLocalPickup( PlayerData playerData, int cakeId, int collectedCountAfterPickup )
	{
		if ( playerData is null || !playerData.IsValid() || !SteamIdRules.IsUsableSteam64Id( playerData.SteamId ) )
			return;
		if ( cakeId < 1 || cakeId > CakeCollectionTracker.TotalCakes )
			return;

		collectedCountAfterPickup = Math.Clamp( collectedCountAfterPickup, 0, CakeCollectionTracker.TotalCakes );

		var delta = PerCakeMoney;
		if ( collectedCountAfterPickup == CakeCollectionTracker.TotalCakes )
			delta += CompletionBonusMoney;

		if ( !Application.IsDedicatedServer && delta > 0 )
			HudPainterExtensions.NotifyMoneyDelta( delta, playGainSound: false );

		if ( !Networking.IsActive || Networking.IsHost )
			ApplyHostRewards( playerData, cakeId, collectedCountAfterPickup );
		else
			playerData.RpcSubmitCakePickupReward( cakeId, collectedCountAfterPickup );
	}

	public static void ApplyHostRewards( PlayerData playerData, int cakeId, int collectedCountAfterPickup )
	{
		if ( playerData is null || !playerData.IsValid() || !SteamIdRules.IsUsableSteam64Id( playerData.SteamId ) )
			return;
		if ( cakeId < 1 || cakeId > CakeCollectionTracker.TotalCakes )
			return;

		collectedCountAfterPickup = Math.Clamp( collectedCountAfterPickup, 0, CakeCollectionTracker.TotalCakes );

		EconomyService.AwardMoney(
			playerData,
			$"cake_pickup:{playerData.SteamId}:{cakeId}",
			PerCakeMoney,
			"cake_pickup",
			new Dictionary<string, object> { ["cakeId"] = cakeId },
			showHudDelta: false );

		if ( collectedCountAfterPickup == CakeCollectionTracker.TotalCakes )
		{
			EconomyService.AwardMoney(
				playerData,
				$"cake_completion_bonus:{playerData.SteamId}",
				CompletionBonusMoney,
				"cake_completion_bonus",
				meta: null,
				showHudDelta: false );
		}
	}
}
