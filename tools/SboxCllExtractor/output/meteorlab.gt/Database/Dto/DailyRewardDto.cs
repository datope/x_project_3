namespace Sandbox.Database.Dto;

public class DailyRewardDto
{
	/// <summary>
	/// Current streak day (0 = hasn't started, 1–28 = days claimed).
	/// </summary>
	public int StreakDay { get; set; }

	/// <summary>
	/// UTC date of the last claimed reward (yyyy-MM-dd).
	/// </summary>
	public string LastClaimDate { get; set; }

	/// <summary>
	/// Whether the mission for the current (next to claim) day has been completed.
	/// Resets each day.
	/// </summary>
	public bool MissionCompleted { get; set; }

	/// <summary>
	/// UTC date when the mission was completed (yyyy-MM-dd). Used to reset per-day.
	/// </summary>
	public string MissionDate { get; set; }
}
