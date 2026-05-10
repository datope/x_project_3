using Sandbox;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Railway f4menu-web: GET/POST <c>/api/player-stats</c> (no local FileSystem.Data).
/// </summary>
public static class PlayerStatsHttp
{
	/// <summary> Matches f4menu-web wallet default for new rows. </summary>
	public const long DefaultStartingMoney = 0L;

	public const string DefaultApiBaseUrl = "https://f4menu-web-production.up.railway.app";

	/// <summary> Same shape as f4menu-web <c>player_stats.json</c>. </summary>
	public sealed class PlayerLocalStatsData
	{
		public long SteamId { get; set; }
		public double TotalTime { get; set; }
		public long FirstJoin { get; set; }
		public float MaxSpeedKmh { get; set; }
		public string MaxSpeedVehicleId { get; set; } = "";
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
		public long Money { get; set; }
		/// <summary> Onboarding progress: 0..2 are active steps, 3 means completed. </summary>
		public int OnboardingStep { get; set; }
		/// <summary> SoundCloud playlist URL from F4; persisted in Supabase <c>player_stats.soundcloud_playlist_url</c>. </summary>
		public string SoundCloudPlaylistUrl { get; set; } = "";

		/// <summary> Per-vehicle tune (POST only when saving Tune HUD). Omitted from periodic sync. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public Dictionary<string, VehicleWheelTuneCloudDto> VehicleTunes { get; set; }

		/// <summary> Per-player tune preset slots. Omitted from periodic sync unless the tune HUD saves a slot. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public List<VehicleTunePresetCloudDto> VehicleTunePresets { get; set; }

		/// <summary> Per-vehicle Dragy PB (POST only on record). Omitted from periodic sync. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public Dictionary<string, VehicleDragyCloudDto> VehicleDragy { get; set; }

		/// <summary> Per-speedtrap max speed PB + car id (legacy GET may still be plain number until next merge). </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		[JsonConverter( typeof( SpeedtrapRecordsDictionaryConverter ) )]
		public Dictionary<string, SpeedtrapRecordCloudDto> SpeedtrapRecords { get; set; }

		/// <summary> Per time-trial id: best total time + cumulative splits (POST on PB). </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public Dictionary<string, TimeTrialPbCloudDto> TimeTrialRecords { get; set; }

		/// <summary> Per drag record id: best total time + cumulative distance splits (POST on PB). </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public Dictionary<string, DragRecordCloudDto> DragRecords { get; set; }

		/// <summary> Best completed skill chain score. POST only when a chain finishes successfully. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public SkillChainRecordCloudDto SkillChainRecord { get; set; }

		/// <summary> Sorted list of collected cake IDs (1–33). POST on each pickup. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public List<int> CollectedCakes { get; set; }

		/// <summary> Accumulated taxi stats (trips, earnings, rating). POST after each ride. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public TaxiStatsCloudDto TaxiStats { get; set; }

		/// <summary> Accumulated trucker stats (delivered cargo, job results, earnings). POST after each truck job. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public TruckerStatsCloudDto TruckerStats { get; set; }

		/// <summary> Per-vehicle highest owned tune stage (1–5). { "lada2107": 2 } = stages 1+2 owned. POST when player buys a stage. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public Dictionary<string, int> VehicleTuneStages { get; set; }
	}

	private sealed class VaultDto
	{
		public Dictionary<string, PlayerLocalStatsData> Players { get; set; } = new();
	}

	public static string ApiBaseUrl { get; set; } = DefaultApiBaseUrl;

	/// <summary> Optional; must match Railway <c>PLAYER_STATS_SECRET</c>. </summary>
	public static string SharedSecret { get; set; } = "";

	/// <summary> Local per-player cache. This is no longer a full database snapshot. </summary>
	public static Dictionary<long, PlayerLocalStatsData> LastSnapshot { get; } = new();

	/// <summary> Revision counter incremented when snapshot is updated. </summary>
	public static int Revision { get; private set; }

	public static void ApplyPlayerStats( Dictionary<long, PlayerLocalStatsData> next )
	{
		foreach ( var kv in next )
		{
			if ( !SteamIdRules.IsUsableSteam64Id( kv.Key ) )
				continue;
				
			// Preserve local tune stages if they are higher (since we disabled cloud sync for stages temporarily)
			if ( LastSnapshot.TryGetValue( kv.Key, out var existing ) && existing is not null )
			{
				if ( existing.VehicleTuneStages is not null )
				{
					kv.Value.VehicleTuneStages ??= new Dictionary<string, int>( StringComparer.Ordinal );
					foreach ( var stageKv in existing.VehicleTuneStages )
					{
						if ( !kv.Value.VehicleTuneStages.TryGetValue( stageKv.Key, out var newStage ) || newStage < stageKv.Value )
						{
							kv.Value.VehicleTuneStages[stageKv.Key] = stageKv.Value;
						}
					}
				}
			}

			LastSnapshot[kv.Key] = kv.Value;
		}
		Revision++;
	}

	public static async Task<(bool Success, PlayerLocalStatsData Row)> TryGetPlayerStatsAsync( long steamId )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return (false, null);

		try
		{
			var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats/{steamId}";
			var json = await Http.RequestStringAsync( url );
			var rows = ParseVaultRows( json );
			if ( rows.TryGetValue( steamId, out var row ) )
			{
				ApplyPlayerStats( rows );
				return (true, row);
			}

			return (true, null);
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: GET player canceled" );
			return (false, null);
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: GET player failed" );
			return (false, null);
		}
	}

	private static Dictionary<long, PlayerLocalStatsData> ParseVaultRows( string json )
	{
		var dict = new Dictionary<long, PlayerLocalStatsData>();
		if ( string.IsNullOrWhiteSpace( json ) )
			return dict;

		var doc = JsonSerializer.Deserialize<VaultDto>( json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true } );
		if ( doc?.Players is null )
			return dict;

		foreach ( var kv in doc.Players )
		{
			if ( !long.TryParse( kv.Key, out var sid ) || !SteamIdRules.IsUsableSteam64Id( sid ) )
				continue;
			if ( kv.Value is null )
				continue;
			kv.Value.SteamId = sid;
			dict[sid] = kv.Value;
		}

		return dict;
	}

	private static Dictionary<string, string> BuildWriteHeaders()
	{
		var secret = SharedSecret?.Trim() ?? "";
		if ( string.IsNullOrEmpty( secret ) )
			return null;

		return new Dictionary<string, string>( StringComparer.Ordinal )
		{
			["X-Player-Stats-Secret"] = secret
		};
	}

	/// <summary> POST one taxi ride; server merges into <c>taxi_stats</c> and returns refreshed <c>Players</c> slice. </summary>
	public static async Task<Dictionary<long, PlayerLocalStatsData>> PostTaxiRideAsync( long steamId, float averageRating, long payout )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return null;

		var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats/{steamId}/taxi-ride";
		var payload = new
		{
			averageRating = Math.Round( averageRating, 2, MidpointRounding.AwayFromZero ),
			payout
		};
		var body = JsonSerializer.Serialize( payload );
		try
		{
			var response = await Http.RequestAsync( url, "POST", new StringContent( body, Encoding.UTF8, "application/json" ), BuildWriteHeaders() );
			var json = await response.Content.ReadAsStringAsync();
			var rows = ParseVaultRows( json );
			ApplyPlayerStats( rows );
			return rows;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: taxi-ride POST canceled" );
			return null;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: taxi-ride POST failed" );
			return null;
		}
	}

	/// <summary> POST one truck job result; server merges into <c>trucker_stats</c> and returns refreshed <c>Players</c> slice. </summary>
	public static async Task<Dictionary<long, PlayerLocalStatsData>> PostTruckerJobAsync( long steamId, bool success, int deliveredCargo, long payout )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return null;

		var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats/{steamId}/trucker-job";
		var payload = new
		{
			success,
			deliveredCargo = Math.Max( 0, deliveredCargo ),
			payout = Math.Max( 0L, payout )
		};
		var body = JsonSerializer.Serialize( payload );
		try
		{
			var response = await Http.RequestAsync( url, "POST", new StringContent( body, Encoding.UTF8, "application/json" ), BuildWriteHeaders() );
			var json = await response.Content.ReadAsStringAsync();
			var rows = ParseVaultRows( json );
			ApplyPlayerStats( rows );
			return rows;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: trucker-job POST canceled" );
			return null;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: trucker-job POST failed" );
			return null;
		}
	}

	public static async Task<PlayerLocalStatsData> ResetOnboardingAsync( long steamId )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return null;

		try
		{
			var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats/{steamId}/onboarding-reset";
			var response = await Http.RequestAsync( url, "POST", new StringContent( "{}", Encoding.UTF8, "application/json" ), BuildWriteHeaders() );
			var rows = ParseVaultRows( await response.Content.ReadAsStringAsync() );
			ApplyPlayerStats( rows );
			return rows.TryGetValue( steamId, out var row ) ? row : null;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: onboarding reset canceled" );
			return null;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: onboarding reset failed" );
			return null;
		}
	}

	/// <summary> POST merge; server returns only affected player rows. </summary>
	public static async Task<Dictionary<long, PlayerLocalStatsData>> PostMergeAsync( Dictionary<long, PlayerLocalStatsData> batch )
	{
		var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats";
		var payload = new VaultDto { Players = new Dictionary<string, PlayerLocalStatsData>( StringComparer.Ordinal ) };
		foreach ( var kv in batch )
		{
			if ( !SteamIdRules.IsUsableSteam64Id( kv.Key ) )
				continue;
			payload.Players[kv.Key.ToString()] = kv.Value;
		}

		var body = JsonSerializer.Serialize( payload, new JsonSerializerOptions
		{
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		} );
		try
		{
			var response = await Http.RequestAsync( url, "POST", new StringContent( body, Encoding.UTF8, "application/json" ), BuildWriteHeaders() );
			var json = await response.Content.ReadAsStringAsync();
			var rows = ParseVaultRows( json );
			ApplyPlayerStats( rows );
			return rows;
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: POST canceled" );
			return null;
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: POST failed" );
			return null;
		}

	}
}
