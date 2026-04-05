using Sandbox.Database.Dto;

namespace Sandbox;

public enum DailyMissionType
{
	None,
	WinRace,
	FinishRaces,
	DriftPoints,
	TaxiDelivery,
	PlayTime,
}

public static class DailyRewardManager
{
	public const int TotalDays = 28;
	public const int DaysPerWeek = 7;

	private static DateTime CurDate => DateTime.UtcNow.Date;

	[SkipHotload]
	public static readonly DayReward[] Rewards =
	[
		// ── Week 1 ──
		new( [new MoneyPrize( 5_000 )], new PlayTimeMission( 15 ) ),
		new( [new MoneyPrize( 10_000 )], new WinRaceMission() ),
		new( [new MoneyPrize( 15_000 )], new FinishRacesMission( 3 ) ),
		new( [new MoneyPrize( 20_000 )], new DriftPointsMission( 5_000 ) ),
		new( [new MoneyPrize( 30_000 )], new TaxiDeliveryMission() ),
		new( [new MoneyPrize( 50_000 )], new WinRaceMission() ),
		new( [new CarPrize( "cars/hyundai n74 vision/hyundai n74 vision.prefab", "Hyundai N74 Vision" )], new PlayTimeMission( 60 ), new FinishRacesMission( 5 ) ),

		// ── Week 2 ──
		new( [new MoneyPrize( 7_500 )], new PlayTimeMission( 20 ) ),
		new( [new MoneyPrize( 15_000 )], new WinRaceMission() ),
		new( [new MoneyPrize( 25_000 )], new FinishRacesMission( 4 ) ),
		new( [new MoneyPrize( 35_000 )], new DriftPointsMission( 10_000 ) ),
		new( [new MoneyPrize( 45_000 )], new TaxiDeliveryMission() ),
		new( [new MoneyPrize( 75_000 )], new WinRaceMission() ),
		new( [new CarPrize( "cars/porsche 911 carrera rs 1973/porsche 911 carrera rs 1973.prefab", "Porsche 911 Carrera RS" )], new PlayTimeMission( 90 ), new FinishRacesMission( 7 ) ),

		// ── Week 3 ──
		new( [new MoneyPrize( 10_000 )], new PlayTimeMission( 25 ) ),
		new( [new MoneyPrize( 20_000 )], new WinRaceMission() ),
		new( [new MoneyPrize( 35_000 )], new FinishRacesMission( 5 ) ),
		new( [new MoneyPrize( 50_000 )], new DriftPointsMission( 15_000 ) ),
		new( [new MoneyPrize( 60_000 )], new TaxiDeliveryMission() ),
		new( [new MoneyPrize( 100_000 )], new WinRaceMission() ),
		new( [new CarPrize( "cars/audi quattro sport 1983/audi quattro sport 1983.prefab", "Audi Quattro Sport 1983" )], new PlayTimeMission( 120 ), new FinishRacesMission( 10 ) ),

		// ── Week 4 ──
		new( [new MoneyPrize( 12_500 )], new PlayTimeMission( 30 ) ),
		new( [new MoneyPrize( 25_000 )], new WinRaceMission() ),
		new( [new MoneyPrize( 40_000 )], new FinishRacesMission( 6 ) ),
		new( [new MoneyPrize( 65_000 )], new DriftPointsMission( 20_000 ) ),
		new( [new MoneyPrize( 80_000 )], new TaxiDeliveryMission() ),
		new( [new MoneyPrize( 125_000 )], new WinRaceMission() ),
		new( [new CarPrize( "cars/bmw i8/bmw i8.prefab", "BMW i8" )], new PlayTimeMission( 150 ), new FinishRacesMission( 12 ) ),
	];

	/// <summary>
	/// Returns the current week index (0-based) based on the player's streak.
	/// </summary>
	public static int GetCurrentWeek( DailyRewardDto dto )
	{
		int next = GetNextDay( dto );
		if ( next > 0 )
			return (next - 1) / DaysPerWeek;

		int cur = GetCurrentDay( dto );
		if ( cur > 0 )
			return (cur - 1) / DaysPerWeek;

		return 0;
	}

	/// <summary>
	/// Returns the next day to claim (1–28), or 0 if already claimed today.
	/// </summary>
	public static int GetNextDay( DailyRewardDto dto )
	{
		if ( dto is null || string.IsNullOrEmpty( dto.LastClaimDate ) )
			return 1;

		if ( !DateTime.TryParse( dto.LastClaimDate, out var lastClaim ) )
			return 1;

		var diff = (CurDate - lastClaim.Date).Days;

		if ( diff == 0 )
			return 0; // already claimed today — nothing to claim
		if ( diff == 1 && dto.StreakDay < TotalDays )
			return dto.StreakDay + 1; // next day in streak
		if ( diff == 1 && dto.StreakDay >= TotalDays )
			return 1; // cycle restart
		return 1; // streak broken — restart
	}

	/// <summary>
	/// Returns the current streak day (1–7) or 0 if the streak expired.
	/// </summary>
	public static int GetCurrentDay( DailyRewardDto dto )
	{
		if ( dto is null || string.IsNullOrEmpty( dto.LastClaimDate ) )
			return 0;

		if ( !DateTime.TryParse( dto.LastClaimDate, out var lastClaim ) )
			return 0;

		var diff = (CurDate - lastClaim.Date).Days;

		if ( diff == 0 )
			return dto.StreakDay;
		if ( diff == 1 )
			return dto.StreakDay;
		return 0;
	}

	/// <summary>
	/// Is today's mission completed (or day is free)?
	/// </summary>
	public static bool IsMissionDone( DailyRewardDto dto )
	{
		int nextDay = GetNextDay( dto );
		if ( nextDay <= 0 ) return false;

		var reward = Rewards[nextDay - 1];
		if ( reward.IsFree )
			return true;

		// Check if mission was completed today
		var today = CurDate.ToString( "yyyy-MM-dd" );
		return dto.MissionCompleted && dto.MissionDate == today;
	}

	/// <summary>
	/// Returns true if the player can claim today's reward.
	/// </summary>
	public static bool CanClaim( DailyRewardDto dto )
	{
		int nextDay = GetNextDay( dto );
		if ( nextDay <= 0 )
			return false;

		return IsMissionDone( dto );
	}

	/// <summary>
	/// Mark today's mission as completed and save.
	/// Called by game systems (race finish, drift, taxi, etc.)
	/// </summary>
	public static void CompleteMission( PlayerData pData, DailyMissionType completedType )
	{
		if ( !pData.IsValid() )
			return;

		var dto = pData.DailyReward ??= new();
		int nextDay = GetNextDay( dto );
		if ( nextDay <= 0 )
			return;

		var reward = Rewards[nextDay - 1];
		if ( reward.IsFree )
			return; // no mission needed

		// Already completed today
		var today = CurDate.ToString( "yyyy-MM-dd" );
		if ( dto.MissionCompleted && dto.MissionDate == today )
			return;

		if ( !reward.HasMission( completedType ) )
			return;

		if ( !reward.IsMissionFulfilled() )
			return;

		dto.MissionCompleted = true;
		dto.MissionDate = today;
		pData.Save();

		Notification.Sound( "Daily Mission Complete!", "Claim your reward!", NotificationType.Success );
	}

	/// <summary>
	/// Claims the next daily reward. Returns the reward or null if not available.
	/// </summary>
	public static DayReward? Claim( PlayerData pData )
	{
		if ( !pData.IsValid() )
			return null;

		var dto = pData.DailyReward ??= new();

		if ( !CanClaim( dto ) )
			return null;

		int newDay = GetNextDay( dto );
		if ( newDay <= 0 )
			return null;

		var todayStr = CurDate.ToString( "yyyy-MM-dd" );

		var reward = Rewards[newDay - 1];

		// Give reward(s)
		reward.GrantAll( pData );

		if ( reward.IsCar )
			Notification.Sound( $"Daily Reward — Day {newDay}!", $"You received {reward.RewardDescription}!", NotificationType.Success, 8 );
		else
			Notification.Sound( $"Daily Reward — Day {newDay}!", $"You received {reward.RewardDescription}!", NotificationType.Success );

		dto.StreakDay = newDay;
		dto.LastClaimDate = todayStr;
		// Reset mission state for next day
		dto.MissionCompleted = false;
		dto.MissionDate = null;
		pData.Save();

		return reward;
	}

	/// <summary>
	/// Gets a car preview texture for the given day index (0-based).
	/// </summary>
	public static Texture GetCarPreview( int dayIndex )
	{
		return Rewards[dayIndex].Car?.GetPreview();
	}
}
