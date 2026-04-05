using Sandbox.Database.Dto;

namespace Sandbox;

/// <summary>
/// Abstract base for a single mission requirement within a <see cref="DayReward"/>.
/// </summary>
public abstract class DailyMission
{
	public abstract DailyMissionType MissionType { get; }
	public abstract string MissionDesc { get; }

	/// <summary>
	/// Returns <see langword="true"/> when session-local conditions are met.
	/// </summary>
	public abstract bool IsFulfilled();

	/// <summary>
	/// Short progress string for the UI (e.g. "2/3"), or <see langword="null"/> when there is nothing to track.
	/// </summary>
	public virtual string GetProgress() => null;
}

// ─── Concrete missions ───────────────────────────────────────

public sealed class PlayTimeMission : DailyMission
{
	public int RequiredMinutes { get; }

	public PlayTimeMission( int requiredMinutes )
	{
		RequiredMinutes = requiredMinutes;
	}

	public override DailyMissionType MissionType => DailyMissionType.PlayTime;
	public override string MissionDesc => $"Play {RequiredMinutes} minutes";
	public override bool IsFulfilled() => DailyMissionTracker.PlayTimeMinutes >= RequiredMinutes;
	public override string GetProgress() => $"{DailyMissionTracker.PlayTimeMinutes:F0}/{RequiredMinutes}";
}

public sealed class WinRaceMission : DailyMission
{
	public override DailyMissionType MissionType => DailyMissionType.WinRace;
	public override string MissionDesc => "Win any race";
	public override bool IsFulfilled() => true;
}

public sealed class FinishRacesMission : DailyMission
{
	public int RequiredRaces { get; }

	public FinishRacesMission( int requiredRaces )
	{
		RequiredRaces = requiredRaces;
	}

	public override DailyMissionType MissionType => DailyMissionType.FinishRaces;
	public override string MissionDesc => $"Finish {RequiredRaces} races";
	public override bool IsFulfilled() => DailyMissionTracker.RacesFinished >= RequiredRaces;
	public override string GetProgress() => $"{DailyMissionTracker.RacesFinished}/{RequiredRaces}";
}

public sealed class DriftPointsMission : DailyMission
{
	public int RequiredPoints { get; }

	public DriftPointsMission( int requiredPoints )
	{
		RequiredPoints = requiredPoints;
	}

	public override DailyMissionType MissionType => DailyMissionType.DriftPoints;
	public override string MissionDesc => $"Earn {RequiredPoints:N0} drift points";
	public override bool IsFulfilled() => DailyMissionTracker.DriftPointsEarned >= RequiredPoints;
	public override string GetProgress() => $"{DailyMissionTracker.DriftPointsEarned:N0}/{RequiredPoints:N0}";
}

public sealed class TaxiDeliveryMission : DailyMission
{
	public override DailyMissionType MissionType => DailyMissionType.TaxiDelivery;
	public override string MissionDesc => "Complete a taxi delivery";
	public override bool IsFulfilled() => true;
}

// ─── Prize hierarchy

/// <summary>
/// Abstract base for a prize the player receives when claiming a <see cref="DayReward"/>.
/// </summary>
public abstract class DailyPrize
{
	/// <summary>Short display text (e.g. "$5,000" or "Hyundai N74 Vision").</summary>
	public abstract string Description { get; }

	/// <summary>
	/// Applies the prize to the player. Does NOT call <see cref="PlayerData.Save"/> — the caller handles that.
	/// </summary>
	public abstract void Grant( PlayerData pData );
}

public sealed class MoneyPrize( ulong amount ) : DailyPrize
{
	public ulong Amount { get; } = amount;

	public override string Description => $"${Amount:N0}";

	public override void Grant( PlayerData pData )
	{
		pData.WalletBalance += Amount;
	}
}

public sealed class CarPrize( string prefabPath, string displayName ) : DailyPrize
{
	public string PrefabPath { get; } = prefabPath;
	public string DisplayName { get; } = displayName;

	public override string Description => DisplayName;

	public override void Grant( PlayerData pData )
	{
		pData.AddVehicle( new VehicleDto
		{
			PrefabPath = PrefabPath,
			License = LicensePlateGenerator.Generate( "Japan" ),
		} );
	}

	/// <summary>
	/// Generates a preview texture for this car using <see cref="AssetPreviewRender"/>.
	/// </summary>
	public Texture GetPreview()
	{
		return AssetPreviewRender.GetIcon( new VehicleDto
		{
			Id = PrefabPath.ToGuid(),
			PrefabPath = PrefabPath,
		} );
	}
}

// ─── Day reward (container) ──────────────────────────────────

/// <summary>
/// A single day in the daily-reward streak.
/// Holds <see cref="DailyPrize"/>s the player earns and <see cref="DailyMission"/>s they must complete to claim.
/// </summary>
public class DayReward( DailyPrize[] prizes, params DailyMission[] missions )
{
	public DailyPrize[] Prizes { get; } = prizes ?? [];
	public DailyMission[] Missions { get; } = missions ?? [];

	public bool IsFree => Missions.Length == 0;

	// ── Convenience helpers for the UI ──

	public bool IsCar => Prizes.Any( p => p is CarPrize );
	public ulong Money => Prizes.OfType<MoneyPrize>().Aggregate( 0UL, ( s, p ) => s + p.Amount );
	public CarPrize Car => Prizes.OfType<CarPrize>().FirstOrDefault();
	public string RewardDescription => string.Join( " + ", Prizes.Select( p => p.Description ) );

	/// <summary>Whether any of the missions matches the given event type.</summary>
	public bool HasMission( DailyMissionType type ) => Missions.Any( m => m.MissionType == type );

	/// <summary>Returns <see langword="true"/> when ALL mission requirements are met.</summary>
	public bool IsMissionFulfilled() => Missions.All( m => m.IsFulfilled() );

	/// <summary>Applies every prize to the player (does NOT save).</summary>
	public void GrantAll( PlayerData pData )
	{
		foreach ( var prize in Prizes )
			prize.Grant( pData );
	}
}
