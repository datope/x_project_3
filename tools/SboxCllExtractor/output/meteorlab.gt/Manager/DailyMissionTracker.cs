using Sandbox.Driving;

namespace Sandbox;

/// <summary>
/// Tracks daily mission progress (race finishes, drift points, etc.)
/// and calls <see cref="DailyRewardManager.CompleteMission"/> when a mission is fulfilled.
/// </summary>
public sealed class DailyMissionTracker : GameObjectSystem<DailyMissionTracker>, IRaceListener
{
	/// <summary>
	/// Session-local counters (reset every session; persisted missions use <see cref="DailyRewardManager"/>).
	/// </summary>
	private int _racesFinished;
	private int _driftPointsEarned;
	private float _playTimeSeconds;

	public static int RacesFinished => Current?._racesFinished ?? 0;
	public static int DriftPointsEarned => Current?._driftPointsEarned ?? 0;
	public static float PlayTimeMinutes => (Current?._playTimeSeconds ?? 0f) / 60f;

	public DailyMissionTracker( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishFixedUpdate, 500, Update, "DailyMissionUpdate" );
	}

	private void Update()
	{
		_playTimeSeconds += Time.Delta;
		var pData = PlayerData.Local;
		if ( !pData.IsValid() ) return;

		DailyRewardManager.CompleteMission( pData, DailyMissionType.PlayTime );
	}

	void IRaceListener.OnFinishRace( RaceTrack track )
	{
		var pData = PlayerData.Local;
		if ( !pData.IsValid() ) return;

		_racesFinished++;

		DailyRewardManager.CompleteMission( pData, DailyMissionType.WinRace );
		DailyRewardManager.CompleteMission( pData, DailyMissionType.FinishRaces );
	}

	/// <summary>
	/// Called from DriftCounter when a drift ends successfully.
	/// </summary>
	public static void OnDriftFinished( int points )
	{
		if ( Current is null ) return;
		Current._driftPointsEarned += points;

		var pData = PlayerData.Local;
		if ( !pData.IsValid() ) return;

		DailyRewardManager.CompleteMission( pData, DailyMissionType.DriftPoints );
	}

	/// <summary>
	/// Called from TaxiManager when a delivery is completed.
	/// </summary>
	public static void OnTaxiDelivery()
	{
		var pData = PlayerData.Local;
		if ( !pData.IsValid() ) return;

		DailyRewardManager.CompleteMission( pData, DailyMissionType.TaxiDelivery );
	}
}
