using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary> POST vehicle tune / Dragy PB to Railway; periodic <see cref="PlayerStatsCloudSync"/> does not send these fields. </summary>
public static class PlayerVehicleCloudSync
{
	private sealed class TuneStagePurchaseResponse
	{
		public bool Ok { get; set; }
		public bool Applied { get; set; }
		public long Balance { get; set; }
		public Dictionary<string, PlayerStatsHttp.PlayerLocalStatsData> Players { get; set; }
	}

	/// <summary> Save suspension after Tune HUD apply (owner client). </summary>
	public static async Task PushVehicleTuneAsync( long steamId, string vehicleId, VehicleWheelTuneCloudDto tune )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( vehicleId ) || tune is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleTunes = new Dictionary<string, VehicleWheelTuneCloudDto>( StringComparer.Ordinal )
		{
			[vehicleId] = tune
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge Dragy PBs (server keeps minimum per split). Call only when a split improved. </summary>
	public static async Task PushVehicleDragyAsync( long steamId, string vehicleId, VehicleDragyCloudDto dragy )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( vehicleId ) || dragy is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleDragy = new Dictionary<string, VehicleDragyCloudDto>( StringComparer.Ordinal )
		{
			[vehicleId] = dragy
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge Speedtrap PB (server keeps maximum). Call only when record is improved. </summary>
	public static async Task PushSpeedtrapRecordAsync( long steamId, string trapId, float speedKmh, string vehicleId )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( trapId ) )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.SpeedtrapRecords = new Dictionary<string, SpeedtrapRecordCloudDto>( StringComparer.Ordinal )
		{
			[trapId] = new SpeedtrapRecordCloudDto
			{
				SpeedKmh = speedKmh,
				VehicleId = vehicleId ?? ""
			}
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge onboarding progress from the owner client, same direct cloud path as speedtraps. </summary>
	public static async Task PushOnboardingStepAsync( long steamId, int step )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.OnboardingStep = Math.Clamp( step, 0, OnboardingFlow.CompletedStep );

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Dev-only reset path: unlike normal progress merge, this may lower onboarding back to zero. </summary>
	public static async Task ResetOnboardingAsync( long steamId )
	{
		await PlayerStatsHttp.ResetOnboardingAsync( steamId );
	}

	/// <summary> Merge time-trial PB (server keeps minimum <see cref="TimeTrialPbCloudDto.TotalSeconds"/>). Call only when total time improved. </summary>
	public static async Task PushTimeTrialRecordAsync( long steamId, string trialId, TimeTrialPbCloudDto pb )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( trialId ) || pb is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.TimeTrialRecords = new Dictionary<string, TimeTrialPbCloudDto>( StringComparer.Ordinal )
		{
			[trialId] = pb
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge drag PB (server keeps minimum <see cref="DragRecordCloudDto.TotalSeconds"/>). Call only when total time improved. </summary>
	public static async Task PushDragRecordAsync( long steamId, string recordId, DragRecordCloudDto pb )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( recordId ) || pb is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.DragRecords = new Dictionary<string, DragRecordCloudDto>( StringComparer.Ordinal )
		{
			[recordId] = pb
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge skill chain PB (server keeps maximum <see cref="SkillChainRecordCloudDto.Score"/>). </summary>
	public static async Task PushSkillChainRecordAsync( long steamId, SkillChainRecordCloudDto pb )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || pb is null || pb.Score <= 0 )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.SkillChainRecord = pb;

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge drag PB and onboarding progress in one POST to avoid racing two partial cloud writes. </summary>
	public static async Task PushDragRecordWithOnboardingStepAsync( long steamId, string recordId, DragRecordCloudDto pb, int onboardingStep )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrEmpty( recordId ) || pb is null )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.OnboardingStep = Math.Clamp( onboardingStep, 0, OnboardingFlow.CompletedStep );
		row.DragRecords = new Dictionary<string, DragRecordCloudDto>( StringComparer.Ordinal )
		{
			[recordId] = pb
		};

		await MergeRowAsync( steamId, row );
	}

	/// <summary> Merge collected cake ids (server unions with existing ids). Call after local pickup. </summary>
	public static async Task PushCollectedCakesAsync( long steamId, IEnumerable<int> collectedCakeIds )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || collectedCakeIds is null )
			return;

		var normalized = collectedCakeIds
			.Where( id => id > 0 && id <= CakeCollectionTracker.TotalCakes )
			.Distinct()
			.OrderBy( id => id )
			.ToList();

		if ( normalized.Count == 0 )
			return;

		var row = BuildRowWithExistingEconomy( steamId );
		row.CollectedCakes = normalized;

		await MergeRowAsync( steamId, row );
	}

	/// <summary> POST one taxi ride to f4menu-web (server recomputes <c>taxi_stats</c>). Call after each completed ride. </summary>
	public static async Task PushTaxiStatsAsync( long steamId, float averageRating, long payout )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;
		if ( float.IsNaN( averageRating ) || float.IsInfinity( averageRating ) || averageRating < 1f || averageRating > 5f )
			return;

		await PlayerStatsHttp.PostTaxiRideAsync( steamId, averageRating, payout );
	}

	/// <summary> POST one truck job result to f4menu-web (server recomputes <c>trucker_stats</c>). Call after each completed/failed job. </summary>
	public static async Task PushTruckerStatsAsync( long steamId, bool success, int deliveredCargo, long payout )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return;

		await PlayerStatsHttp.PostTruckerJobAsync( steamId, success, Math.Max( 0, deliveredCargo ), Math.Max( 0L, payout ) );
	}

	/// <summary> Save owned tune stage for a vehicle (server keeps max). </summary>
	public static async Task<bool> PushTuneStageAsync( long steamId, string vehicleId, int stage )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrWhiteSpace( vehicleId ) )
			return false;

		var normalizedStage = Math.Clamp( stage, 0, VeloxNeoDriveTuneHud.MaxTuneStage );
		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleTuneStages = new Dictionary<string, int>( StringComparer.Ordinal )
		{
			[vehicleId] = normalizedStage
		};

		return await MergeRowAsync( steamId, row );
	}

	public static async Task<bool> PurchaseTuneStageAsync( long steamId, string vehicleId, int stage )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || string.IsNullOrWhiteSpace( vehicleId ) )
			return false;

		var normalizedStage = Math.Clamp( stage, 1, VeloxNeoDriveTuneHud.MaxTuneStage );
		var url = $"{PlayerStatsHttp.ApiBaseUrl.TrimEnd( '/' )}/api/player-stats/{steamId}/tune-stage-purchase";
		var body = JsonSerializer.Serialize( new
		{
			vehicleId,
			stage = normalizedStage
		} );

		try
		{
			var response = await Http.RequestAsync(
				url,
				"POST",
				new StringContent( body, Encoding.UTF8, "application/json" ),
				BuildWriteHeaders() );
			if ( !response.IsSuccessStatusCode )
				return false;

			var json = await response.Content.ReadAsStringAsync();
			var dto = JsonSerializer.Deserialize<TuneStagePurchaseResponse>( json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true } );
			if ( dto is null || !dto.Ok )
				return false;

			var rows = new Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData>();
			foreach ( var kv in dto.Players ?? new Dictionary<string, PlayerStatsHttp.PlayerLocalStatsData>() )
			{
				if ( long.TryParse( kv.Key, out var sid ) && SteamIdRules.IsUsableSteam64Id( sid ) && kv.Value is not null )
				{
					kv.Value.SteamId = sid;
					rows[sid] = kv.Value;
				}
			}
			if ( rows.Count > 0 )
				PlayerStatsHttp.ApplyPlayerStats( rows );

			return true;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerVehicleCloudSync: tune stage purchase canceled" );
			return false;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerVehicleCloudSync: tune stage purchase failed" );
			return false;
		}
	}

	/// <summary> Save one tune preset slot for a vehicle (owner client). </summary>
	public static async Task PushVehicleTunePresetAsync( long steamId, VehicleTunePresetCloudDto preset )
	{
		await PushVehicleTunePresetsAsync( steamId, new[] { preset } );
	}

	/// <summary> Save the full preset set for a vehicle (owner client). </summary>
	public static async Task PushVehicleTunePresetsAsync( long steamId, IEnumerable<VehicleTunePresetCloudDto> presets )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) || presets is null )
			return;

		var normalizedPresets = presets
			.Where( p => p is not null
				&& !string.IsNullOrWhiteSpace( p.VehicleId )
				&& p.Slot >= 1 && p.Slot <= 10
				&& !string.IsNullOrWhiteSpace( p.Name )
				&& p.Tune is not null )
			.ToList();

		var row = BuildRowWithExistingEconomy( steamId );
		row.VehicleTunePresets = normalizedPresets;

		await MergeRowAsync( steamId, row );
	}

	private static PlayerStatsHttp.PlayerLocalStatsData BuildRowWithExistingEconomy( long steamId )
	{
		var row = new PlayerStatsHttp.PlayerLocalStatsData { SteamId = steamId };

		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var prev ) && prev is not null )
		{
			row.TotalTime             = prev.TotalTime;
			row.FirstJoin             = prev.FirstJoin;
			row.MaxSpeedKmh           = prev.MaxSpeedKmh;
			row.MaxSpeedVehicleId     = prev.MaxSpeedVehicleId ?? "";
			row.OnboardingStep        = prev.OnboardingStep;
			row.SoundCloudPlaylistUrl = prev.SoundCloudPlaylistUrl ?? "";
		}

		if ( PlayerData.For( steamId ) is { IsValid: true } pd )
		{
			if ( !string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl ) )
				row.SoundCloudPlaylistUrl = pd.SoundCloudPlaylistUrl.Trim();
		}

		return row;
	}

	private static Dictionary<string, string> BuildWriteHeaders()
	{
		var secret = PlayerStatsHttp.SharedSecret?.Trim() ?? "";
		if ( string.IsNullOrEmpty( secret ) )
			return null;

		return new Dictionary<string, string>( StringComparer.Ordinal )
		{
			["X-Player-Stats-Secret"] = secret
		};
	}

	private static async Task<bool> MergeRowAsync( long steamId, PlayerStatsHttp.PlayerLocalStatsData row )
	{
		try
		{
			await PlayerStatsHttp.PostMergeAsync( new Dictionary<long, PlayerStatsHttp.PlayerLocalStatsData> { [steamId] = row } );
			return true;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerVehicleCloudSync: cloud push canceled" );
			return false;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerVehicleCloudSync: cloud push failed" );
			return false;
		}
	}
}
