namespace Sandbox;

internal interface IPlayerEvent : ISceneEvent<IPlayerEvent>
{
	void OnDataLoaded() { }


	#region Money

	void OnWalletBalanceChanged( ulong oldValue, ulong newValue ) { }
	void OnBankBalanceChanged( ulong oldValue, ulong newValue ) {  }

	#endregion


	#region XP
	void OnExperienceChanged( float oldValue, float newValue ) { }
	void OnLevelUp( int oldLevel, int newLevel );

	#endregion
}
