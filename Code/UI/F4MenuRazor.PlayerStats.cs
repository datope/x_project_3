using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandbox.UI;

public sealed partial class F4MenuRazor
{
	private string _statsTrapTab = "trap_1";
	private string _statsTimeTrialTab = TimeTrial1Data.TrialId;
	private string _statsDragTab = DragData.GetRecordId( DragDistance.OneEighth );
	private string _statsDragyTab = "0_60";

	private PlayerStatsHttp.PlayerLocalStatsData GetLocalPlayerStatsRow()
	{
		var sid = Connection.Local?.SteamId.Value ?? 0L;
		if ( sid <= 0 ) return null;
		return PlayerStatsHttp.LastSnapshot.TryGetValue( sid, out var row ) ? row : null;
	}

	private string GetLocalPlaytimeDisplay()
	{
		var row = GetLocalPlayerStatsRow();
		var pd = PlayerData.For( Connection.Local );
		var liveSeconds = pd?.Components.Get<UTimeTracker>()?.TotalTime ?? 0d;
		var snapshotSeconds = row?.TotalTime ?? 0d;
		return PlaytimeFormat.FormatScoreboardTimeline( Math.Max( liveSeconds, snapshotSeconds ) );
	}

	private string GetLocalMoneyDisplay()
	{
		var pd = PlayerData.For( Connection.Local );
		if ( pd is { IsValid: true } )
			return FormatMoney( pd.Money );
		var row = GetLocalPlayerStatsRow();
		return FormatMoney( row?.Money ?? 0L );
	}

	private string GetLocalCakesDisplay()
	{
		var row = GetLocalPlayerStatsRow();
		var snapshotCount = row?.CollectedCakes?
			.Where( id => id >= 1 && id <= CakeCollectionTracker.TotalCakes )
			.Distinct()
			.Count() ?? 0;
		var localCount = CakeCollectionTracker.CollectedCount;
		return $"{Math.Max( snapshotCount, localCount )}/{CakeCollectionTracker.TotalCakes}";
	}

	private string GetLocalTopSkillChainDisplay()
	{
		var row = GetLocalPlayerStatsRow();
		var score = row?.SkillChainRecord?.Score ?? 0L;
		return score > 0L ? score.ToString() : "—";
	}

	private string GetLocalMaxSpeedDisplay()
	{
		var row = GetLocalPlayerStatsRow();
		var pd = PlayerData.For( Connection.Local );
		var live = pd is { IsValid: true }
			? Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f )
			: 0f;
		var best = Math.Max( live, row?.MaxSpeedKmh ?? 0f );
		return best > 0f ? FormatMaxSpeed( best ) : "—";
	}

	private string GetLocalMaxSpeedVehicle()
	{
		var row = GetLocalPlayerStatsRow();
		var pd = PlayerData.For( Connection.Local );
		var liveSpeed = pd is { IsValid: true }
			? Math.Max( pd.MaxSpeedKmhRecord, pd.Components.Get<UMaxSpeedTracker>()?.MaxSpeedKmh ?? 0f )
			: 0f;
		var snapshotSpeed = row?.MaxSpeedKmh ?? 0f;
		var vehicleId = liveSpeed >= snapshotSpeed
			? pd?.MaxSpeedVehicleIdRecord ?? row?.MaxSpeedVehicleId
			: row?.MaxSpeedVehicleId;
		return string.IsNullOrWhiteSpace( vehicleId ) ? "" : VehicleDisplayName( vehicleId );
	}

	/// <summary>
	/// "Любимая машина" локального игрока: выбирается по тому, на какой машине у него больше всего сохранённых рекордов.
	/// Считаем PB по: speedtraps, time trials, drag, акселерации (vehicle_dragy ключи) + max-speed-vehicle.
	/// </summary>
	private string GetLocalFavoriteVehicleDisplay()
	{
		var row = GetLocalPlayerStatsRow();
		if ( row is null )
			return "—";

		var counts = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );

		void Bump( string vid )
		{
			if ( string.IsNullOrWhiteSpace( vid ) ) return;
			counts.TryGetValue( vid, out var cur );
			counts[vid] = cur + 1;
		}

		if ( !string.IsNullOrWhiteSpace( row.MaxSpeedVehicleId ) )
			Bump( row.MaxSpeedVehicleId );

		if ( row.SpeedtrapRecords is { Count: > 0 } )
			foreach ( var r in row.SpeedtrapRecords.Values )
				if ( r is { SpeedKmh: > 0f } )
					Bump( r.VehicleId );

		if ( row.TimeTrialRecords is { Count: > 0 } )
			foreach ( var r in row.TimeTrialRecords.Values )
				if ( r is { TotalSeconds: > 0f } )
					Bump( r.VehicleId );

		if ( row.DragRecords is { Count: > 0 } )
			foreach ( var r in row.DragRecords.Values )
				if ( r is { TotalSeconds: > 0f } )
					Bump( r.VehicleId );

		if ( row.VehicleDragy is { Count: > 0 } )
			foreach ( var kv in row.VehicleDragy )
				Bump( kv.Key );

		if ( counts.Count == 0 )
			return "—";

		var bestId = counts.OrderByDescending( x => x.Value ).First().Key;
		return VehicleDisplayName( bestId );
	}

	private (string Value, string Vehicle) GetLocalSpeedtrapPb( string trapId )
	{
		var row = GetLocalPlayerStatsRow();
		if ( row?.SpeedtrapRecords?.TryGetValue( trapId, out var record ) == true && record is { SpeedKmh: > 0f } )
		{
			var car = string.IsNullOrWhiteSpace( record.VehicleId ) ? "" : VehicleDisplayName( record.VehicleId );
			return (FormatMaxSpeed( record.SpeedKmh ), car);
		}
		return ("—", "");
	}

	private (string Value, string Vehicle) GetLocalTimeTrialPb( string trialId )
	{
		var row = GetLocalPlayerStatsRow();
		if ( row?.TimeTrialRecords?.TryGetValue( trialId, out var record ) == true && record is { TotalSeconds: > 0f } )
		{
			var car = string.IsNullOrWhiteSpace( record.VehicleId ) ? "" : VehicleDisplayName( record.VehicleId );
			return (FormatRaceTime( record.TotalSeconds ), car);
		}
		return ("—", "");
	}

	private (string Value, string Vehicle) GetLocalDragPb( string recordId )
	{
		var row = GetLocalPlayerStatsRow();
		if ( row?.DragRecords?.TryGetValue( recordId, out var record ) == true && record is { TotalSeconds: > 0f } )
		{
			var car = string.IsNullOrWhiteSpace( record.VehicleId ) ? "" : VehicleDisplayName( record.VehicleId );
			return (FormatRaceTime( record.TotalSeconds ), car);
		}
		return ("—", "");
	}

	private (string Value, string Vehicle) GetLocalDragyPb( string metricKey )
	{
		var row = GetLocalPlayerStatsRow();
		if ( row?.VehicleDragy is null )
			return ("—", "");

		float best = 0f;
		var bestVehicleId = "";
		foreach ( var kv in row.VehicleDragy )
		{
			var seconds = GetDragyMetric( kv.Value, metricKey );
			if ( seconds is not > 0f ) continue;
			if ( best <= 0f || seconds.Value < best )
			{
				best = seconds.Value;
				bestVehicleId = kv.Key;
			}
		}

		if ( best <= 0f )
			return ("—", "");

		return (FormatRaceTime( best ), VehicleDisplayName( bestVehicleId ));
	}

	public void SetStatsTrapTab( string id )
	{
		_statsTrapTab = id;
		StateHasChanged();
	}

	public void SetStatsTimeTrialTab( string id )
	{
		_statsTimeTrialTab = id;
		StateHasChanged();
	}

	public void SetStatsDragTab( string id )
	{
		_statsDragTab = id;
		StateHasChanged();
	}

	public void SetStatsDragyTab( string id )
	{
		_statsDragyTab = id;
		StateHasChanged();
	}

	// ── Taxi stats (real data from cloud snapshot) ──
	private string TaxiTripsCompletedDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var trips = row?.TaxiStats?.Trips ?? 0;
			return trips > 0 ? trips.ToString() : "—";
		}
	}

	private string TaxiMoneyEarnedDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var earned = row?.TaxiStats?.TotalEarned ?? 0L;
			return earned > 0 ? FormatMoney( earned ) : "—";
		}
	}

	private string TaxiAverageRatingDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var trips = row?.TaxiStats?.Trips ?? 0;
			var avg = row?.TaxiStats?.AverageRating ?? 0f;
			return trips > 0 ? avg.ToString( "0.00" ) : "—";
		}
	}

	// ── Trucker stats (real data from cloud snapshot) ──
	private string TruckerDeliveredCargoDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var delivered = row?.TruckerStats?.DeliveredCargo ?? 0;
			return delivered > 0 ? delivered.ToString() : "—";
		}
	}

	private string TruckerSuccessfulJobsDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var success = row?.TruckerStats?.SuccessfulJobs ?? 0;
			return success > 0 ? success.ToString() : "—";
		}
	}

	private string TruckerSuccessfulJobsLabel => Language switch
	{
		F4Language.Ru => "Успешные джобы",
		F4Language.Fr => "Jobs reussis",
		_ => "Successful jobs"
	};

	private string TruckerSuccessRateDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var success = row?.TruckerStats?.SuccessfulJobs ?? 0;
			var failed = row?.TruckerStats?.FailedJobs ?? 0;
			var total = success + failed;
			if ( total <= 0 )
				return "—";

			var rate = success / (float)total * 100f;
			return $"{rate:0}%";
		}
	}

	private string TruckerMoneyEarnedDisplay
	{
		get
		{
			var row = GetLocalPlayerStatsRow();
			var earned = row?.TruckerStats?.TotalEarned ?? 0L;
			return earned > 0 ? FormatMoney( earned ) : "—";
		}
	}

	private (string Label, string ClassName) GetLocalUserJob()
	{
		var pd = PlayerData.For( Connection.Local );
		var title = pd is { IsValid: true } ? pd.JobTitle : "Racer";
		return (title ?? "").Trim().ToLowerInvariant() switch
		{
			"taxi driver" => ("Taxi Driver", "f4-stats-top-job--taxi"),
			"truck driver" => ("Truck Driver", "f4-stats-top-job--racer"),
			"racer" or "" => ("Racer", "f4-stats-top-job--racer"),
			_ => (title, "f4-stats-top-job--racer")
		};
	}
}

