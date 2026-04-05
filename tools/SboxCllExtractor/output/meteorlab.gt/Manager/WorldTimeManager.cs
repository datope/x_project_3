using System;

namespace Sandbox;

public class WorldTimeManager : GameObjectSystem
{
	public const double FullDayDurationMinutes = 25.0;
	public const double SeasonDurationMinutes = 576.0;
	public WorldTimeManager( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishFixedUpdate, 1, Update, "Update" );
	}

	[ConVar( "time_offset", ConVarFlags.Cheat )]
	private static double TimeOffset { get; set; } = 0;

	[ConVar( "time_scale", ConVarFlags.Cheat )]
	public static float TimeScale { get; private set; } = 1;


	public static Season CurrentSeason { get; private set; } = Season.Summer;
	public static TimeOfDay CurrentTimeOfDay { get; private set; } = TimeOfDay.Day;
	public static string CurrentGameTime { get; private set; } = "00:00";

	private const double HalfDayDurationMinutes = 12.5;
	private static readonly DateTime GlobalEpochUtc = new( 1970, 1, 1, 0, 0, 0, DateTimeKind.Utc );
	public static double MinutesSinceEpoch { get; private set; }
	private static void Update()
	{
		var nowUtc = DateTime.UtcNow;
		MinutesSinceEpoch = (nowUtc - GlobalEpochUtc).TotalMinutes + TimeOffset;
		MinutesSinceEpoch *= TimeScale;
		// Update season
		var seasonIndex = (int)Math.Floor( MinutesSinceEpoch / SeasonDurationMinutes ) % 4;
		if ( seasonIndex < 0 ) seasonIndex += 4;
		CurrentSeason = seasonIndex switch
		{
			0 => Season.Spring,
			1 => Season.Summer,
			2 => Season.Autumn,
			_ => Season.Winter
		};

		// Update time of day
		double dayPhase = MinutesSinceEpoch % FullDayDurationMinutes;
		if ( dayPhase < 0 ) dayPhase += FullDayDurationMinutes;

		if ( dayPhase < HalfDayDurationMinutes )
		{
			double morningBoundary = HalfDayDurationMinutes * 0.25;
			double dayBoundary = HalfDayDurationMinutes * 0.75;
			if ( dayPhase < morningBoundary )
				CurrentTimeOfDay = TimeOfDay.Morning;
			else if ( dayPhase < dayBoundary )
				CurrentTimeOfDay = TimeOfDay.Day;
			else
				CurrentTimeOfDay = TimeOfDay.Evening;
		}
		else
		{
			CurrentTimeOfDay = TimeOfDay.Night;
		}

		// Update game time
		double gameTimeInMinutes = (dayPhase * 1440) / FullDayDurationMinutes;
		int gameHours = (int)(gameTimeInMinutes / 60) % 24;
		int gameMinutes = (int)(gameTimeInMinutes % 60);
		CurrentGameTime = $"{gameHours:00}:{gameMinutes:00}";
	}
}
