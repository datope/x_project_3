using Sandbox;
using Sandbox.UI;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Local-player cake state: same data source as speedtraps — <see cref="PlayerStatsHttp.LastSnapshot"/>,
/// persistence via <see cref="PlayerVehicleCloudSync.PushCollectedCakesAsync"/> (not host batch sync).
/// </summary>
public static class CakeCollectionTracker
{
	public const int TotalCakes = 33;

	private static readonly HashSet<int> _collected = new();
	private static bool _cakeCollectorAchievementSent;

	public static int CollectedCount => _collected.Count;

	public static bool IsCollected( int id ) => _collected.Contains( id );

	/// <summary> After GET merge snapshot (same as reading speedtrap PB from <see cref="PlayerStatsHttp.LastSnapshot"/>). </summary>
	public static void ApplyFromSnapshot( long steamId )
	{
		_collected.Clear();
		if ( SteamIdRules.IsUsableSteam64Id( steamId )
		     && PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row )
		     && row?.CollectedCakes is { Count: > 0 } list )
		{
			foreach ( var id in list )
				_collected.Add( id );
		}

		TryUnlockCakeCollectorAchievement();
		RefreshCakeVisibility();
	}

	/// <summary> Called by <see cref="CakeCollectible"/> on trigger. </summary>
	public static void Collect( int id, string soundPath = "sounds/map/cake_pickup.sound" )
	{
		if ( _collected.Contains( id ) )
			return;

		_collected.Add( id );

		Sound.Play( soundPath );
		CakePickupHud.NotifyCollected( CollectedCount, TotalCakes );
		TryUnlockCakeCollectorAchievement();

		var pd = Player.FindLocalPlayer()?.PlayerData;
		if ( pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			_ = PlayerVehicleCloudSync.PushCollectedCakesAsync( pd.SteamId, GetCollectedList() );
	}

	public static List<int> GetCollectedList() => _collected.OrderBy( x => x ).ToList();

	private static void TryUnlockCakeCollectorAchievement()
	{
		if ( _cakeCollectorAchievementSent || _collected.Count < TotalCakes )
			return;

		_cakeCollectorAchievementSent = true;
		Sandbox.Services.Achievements.Unlock( "cake_collector" );
	}

	private static void RefreshCakeVisibility()
	{
		var scene = Game.ActiveScene;
		if ( scene?.IsValid() != true )
			return;

		foreach ( var cake in scene.GetAllComponents<CakeCollectible>() )
		{
			if ( cake.IsValid() && IsCollected( cake.CakeId ) )
				cake.GameObject.Enabled = false;
		}
	}
}
