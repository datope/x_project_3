public sealed partial class PlayerData
{
	[Property, Change( nameof( OnExperienceChanged ) )]
	public float Experience { get; set; }

	// Level progression properties
	[Property] public float BaseXP { get; private set; } = 1000f;
	[Property] public float XPModifier { get; private set; } = 1.5f;
	[Property] public int MaxLevel { get; private set; } = 100;

	// Computed properties for UI
	public int Level => CalculateLevelFromXP( Experience );
	public bool IsMaxLevel => Level >= MaxLevel;

	// XP in current level (since last level up)
	public float XPInCurrentLevel
	{
		get
		{
			if ( IsMaxLevel ) return 0;
			return Experience - CalculateXPForLevel( Level );
		}
	}

	// XP needed for next level
	public float XPNeededForNextLevel
	{
		get
		{
			if ( IsMaxLevel ) return 0;
			return CalculateXPForLevel( Level + 1 ) - CalculateXPForLevel( Level );
		}
	}

	// Progress to next level (0 to 1)
	public float LevelProgress
	{
		get
		{
			if ( IsMaxLevel ) return 1f;
			if ( XPNeededForNextLevel <= 0 ) return 0f;
			return XPInCurrentLevel / XPNeededForNextLevel;
		}
	}

	// XP boost multiplier for payments (1% per level)
	public float XPBoostMultiplier => 1f + (Level * 0.01f);

	// Method to calculate total XP needed for a specific level
	public float CalculateXPForLevel( int targetLevel )
	{
		if ( targetLevel <= 1 ) return 0;

		float totalXP = 0;
		float xpNeeded = BaseXP;

		for ( int i = 1; i < targetLevel; i++ )
		{
			totalXP += xpNeeded;
			xpNeeded *= XPModifier;

			// Cap exponential growth at some point
			if ( i > 50 ) xpNeeded *= 1.1f; // Slower growth after level 50
		}

		return totalXP;
	}

	private int CalculateLevelFromXP( float xp )
	{
		int level = 1;
		float xpNeeded = BaseXP;
		float totalXPNeeded = 0;

		while ( level < MaxLevel )
		{
			totalXPNeeded += xpNeeded;

			if ( xp < totalXPNeeded )
				break;

			level++;
			xpNeeded *= XPModifier;

			// Match the growth cap from CalculateXPForLevel
			if ( level > 50 ) xpNeeded *= 1.1f;
		}

		return Math.Min( level, MaxLevel );
	}

	private void OnExperienceChanged( float old, float @new )
	{
		if ( IsProxy )
			return;

		// Check for level up
		int oldLevel = CalculateLevelFromXP( old );
		int newLevel = CalculateLevelFromXP( @new );

		if ( newLevel > oldLevel )
		{
			OnLevelUp( oldLevel, newLevel );
		}

		IPlayerEvent.Post( x => x.OnExperienceChanged( old, @new ) );
	}

	private void OnLevelUp( int oldLevel, int newLevel )
	{
		Log.Info( $"Player leveled up from {oldLevel} to {newLevel}!" );

		// Level up bonus
		float levelBonus = 100 * newLevel;
		WalletBalance += (ulong)levelBonus;

		// Optional: Special rewards at certain levels
		if ( newLevel % 10 == 0 ) // Every 10 levels
		{
			float milestoneBonus = 500 * (newLevel / 10);
			WalletBalance += (ulong)milestoneBonus;
			Log.Info( $"Milestone reward: ${milestoneBonus}!" );
		}

		IPlayerEvent.Post( x => x.OnLevelUp( oldLevel, newLevel ) );
	}

	public void AddExperience( float amount, string source = "" )
	{
		if ( amount <= 0 || IsProxy ) return;

		// Optional: Add multiplier for different sources
		float multiplier = 1f;
		if ( source == "speed" ) multiplier = 1.2f;
		if ( source == "skill" ) multiplier = 1.5f;

		Experience += amount * multiplier;
	}
}
