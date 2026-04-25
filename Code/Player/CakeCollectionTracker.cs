using Sandbox;
using Sandbox.UI;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>
/// Static local-player cake collection state. Loaded from cloud on join, updated on pickup.
/// </summary>
public static class CakeCollectionTracker
{
	public const int TotalCakes = 33;

	private static readonly HashSet<int> _collected = new();

	public static int CollectedCount => _collected.Count;

	public static bool IsCollected( int id ) => _collected.Contains( id );

	/// <summary> Called by <see cref="UTimeTracker"/> after cloud load for the local player. </summary>
	public static void LoadFromCloud( IEnumerable<int> ids )
	{
		_collected.Clear();
		if ( ids is not null )
		{
			foreach ( var id in ids )
				_collected.Add( id );
		}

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
		WriteToPlayerData();

		var scene = Game.ActiveScene;
		if ( scene?.IsValid() == true )
			PlayerStatsCloudSync.RequestImmediateSyncFromScene( scene );
	}

	public static List<int> GetCollectedList() => _collected.OrderBy( x => x ).ToList();

	private static void WriteToPlayerData()
	{
		var player = Player.FindLocalPlayer();
		var pd = player?.PlayerData;
		if ( pd is { IsValid: true } )
			pd.CollectedCakesJson = JsonSerializer.Serialize( GetCollectedList() );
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
