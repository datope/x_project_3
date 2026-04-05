public enum PaymentSource
{
	Wallet,
	Bank
}



public sealed partial class PlayerData
{
	[Property, Change( nameof( OnWalletBalanceChanged ) )] public ulong WalletBalance { get; set; }
	[Property, Change( nameof( OnBankBalanceChanged ) )] public ulong BankBalance { get; set; }

	// anti cheat engine but not protect from internal cheats
	private ulong _wSalt;
	private ulong _wGuard;
	private bool _balanceGuardActive;

	internal void InitializeBalanceGuard()
	{
		_wSalt = (ulong)Game.Random.NextInt64();
		_wGuard = WalletBalance ^ _wSalt;
		_balanceGuardActive = true;
	}

	private void OnWalletBalanceChanged( ulong old, ulong @new )
	{
		if ( IsProxy )
			return;

		if ( _balanceGuardActive )
		{
			_wSalt = (ulong)Game.Random.NextInt64();
			_wGuard = @new ^ _wSalt;
		}

		IPlayerEvent.Post( x => x.OnWalletBalanceChanged( old, @new ) );
	}

	private void OnBankBalanceChanged( ulong old, ulong @new )
	{
		if ( IsProxy )
			return;

		IPlayerEvent.Post( x => x.OnBankBalanceChanged( old, @new ) );
	}

	private void ValidateBalances()
	{
		if ( IsProxy || !_balanceGuardActive )
			return;

		var expectedWallet = _wGuard ^ _wSalt;
		if ( WalletBalance != expectedWallet )
			WalletBalance = expectedWallet;

		_wSalt = (ulong)Game.Random.NextInt64();
		_wGuard = WalletBalance ^ _wSalt;
	}
}
