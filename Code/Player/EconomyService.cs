using Sandbox;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public static class EconomyService
{
	public const long OnboardingCompletionReward = 5000L;

	private static readonly Dictionary<long, long> PendingDeltaBySteamId = new();
	private static readonly Dictionary<long, SemaphoreSlim> TransactionLocksBySteamId = new();

	public static void AwardMoney( PlayerData playerData, string transactionId, long delta, string source, Dictionary<string, object> meta = null, bool showHudDelta = true )
	{
		if ( playerData is null || !playerData.IsValid() || !SteamIdRules.IsUsableSteam64Id( playerData.SteamId ) )
			return;
		if ( string.IsNullOrWhiteSpace( transactionId ) || delta == 0 || string.IsNullOrWhiteSpace( source ) )
			return;
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		playerData.Money += delta;
		if ( showHudDelta )
			NotifyMoneyChanged( playerData.Connection, delta );
		AddPendingDelta( playerData.SteamId, delta );
		_ = PushTransactionAsync( playerData.SteamId, transactionId, delta, source, meta );
	}

	private static void NotifyMoneyChanged( Connection target, long delta )
	{
		if ( delta == 0 )
			return;

		if ( !Networking.IsActive )
		{
			HudPainterExtensions.NotifyMoneyDelta( delta );
			return;
		}

		if ( target is null )
			return;

		using ( Rpc.FilterInclude( target ) )
		{
			NotifyMoneyAwardedClient( delta );
		}
	}

	[Rpc.Broadcast]
	private static void NotifyMoneyAwardedClient( long delta )
	{
		var pd = Player.FindLocalPlayer()?.PlayerData;
		if ( !Networking.IsHost && pd is { IsValid: true } )
			pd.Money = Math.Max( 0, pd.Money + delta );

		HudPainterExtensions.NotifyMoneyDelta( delta );
	}

	public static bool HasPendingTransactions( long steamId )
	{
		lock ( PendingDeltaBySteamId )
		{
			return PendingDeltaBySteamId.TryGetValue( steamId, out var pending ) && pending != 0;
		}
	}

	private static void AddPendingDelta( long steamId, long delta )
	{
		lock ( PendingDeltaBySteamId )
		{
			PendingDeltaBySteamId.TryGetValue( steamId, out var current );
			PendingDeltaBySteamId[steamId] = current + delta;
		}
	}

	private static long RemovePendingDelta( long steamId, long delta )
	{
		lock ( PendingDeltaBySteamId )
		{
			PendingDeltaBySteamId.TryGetValue( steamId, out var current );
			var next = current - delta;
			if ( next == 0 )
				PendingDeltaBySteamId.Remove( steamId );
			else
				PendingDeltaBySteamId[steamId] = next;
			return next;
		}
	}

	private static SemaphoreSlim GetTransactionLock( long steamId )
	{
		lock ( TransactionLocksBySteamId )
		{
			if ( !TransactionLocksBySteamId.TryGetValue( steamId, out var semaphore ) )
			{
				semaphore = new SemaphoreSlim( 1, 1 );
				TransactionLocksBySteamId[steamId] = semaphore;
			}

			return semaphore;
		}
	}

	private static async Task PushTransactionAsync( long steamId, string transactionId, long delta, string source, Dictionary<string, object> meta )
	{
		var semaphore = GetTransactionLock( steamId );
		await semaphore.WaitAsync();
		try
		{
			var result = await EconomyHttp.ApplyTransactionAsync( steamId, transactionId, delta, source, meta );
			var pending = RemovePendingDelta( steamId, delta );
			if ( result.Success && PlayerData.For( steamId ) is { IsValid: true } playerData )
			{
				playerData.Money = result.Balance + pending;
			}
		}
		finally
		{
			semaphore.Release();
		}
	}
}
