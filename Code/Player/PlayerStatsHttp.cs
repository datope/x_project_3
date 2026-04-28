using Sandbox;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Railway f4menu-web: GET/POST <c>/api/player-stats</c> (no local FileSystem.Data).
/// </summary>
public static class PlayerStatsHttp
{
	/// <summary> Matches f4menu-web default <c>money</c> for new rows. </summary>
	public const long DefaultStartingMoney = 5000L;

	public const string DefaultApiBaseUrl = "https://f4menu-web-production.up.railway.app";

	/// <summary> Same shape as f4menu-web <c>player_stats.json</c>. </summary>
	public sealed class PlayerLocalStatsData
	{
		public long SteamId { get; set; }
		public double TotalTime { get; set; }
		public long FirstJoin { get; set; }
		public float MaxSpeedKmh { get; set; }
		public string MaxSpeedVehicleId { get; set; } = "";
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

		/// <summary> Sorted list of collected cake IDs (1–33). POST on each pickup. </summary>
		[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull )]
		public List<int> CollectedCakes { get; set; }
	}

	private sealed class VaultDto
	{
		public Dictionary<string, PlayerLocalStatsData> Players { get; set; } = new();
	}

	public static string ApiBaseUrl { get; set; } = DefaultApiBaseUrl;

	/// <summary> Optional; must match Railway <c>PLAYER_STATS_SECRET</c>. </summary>
	public static string SharedSecret { get; set; } = "";

	/// <summary> Last successful GET/POST merge snapshot (host) for leaderboards. </summary>
	public static Dictionary<long, PlayerLocalStatsData> LastSnapshot { get; } = new();

	/// <summary> Revision counter incremented when snapshot is updated. </summary>
	public static int Revision { get; private set; }

	private static int _snapshotApplySerial;
	private static int _snapshotReadSerial;

	public static void ReplaceSnapshot( Dictionary<long, PlayerLocalStatsData> next )
	{
		LastSnapshot.Clear();
		foreach ( var kv in next )
		{
			if ( !SteamIdRules.IsUsableSteam64Id( kv.Key ) )
				continue;
			LastSnapshot[kv.Key] = kv.Value;
		}
		Revision++;
		_snapshotApplySerial++;
	}

	/// <summary> GET + guarded apply; old GET responses do not overwrite a newer local snapshot. </summary>
	public static async Task<bool> RefreshSnapshotAsync()
	{
		var readSerial = ++_snapshotReadSerial;
		var applySerialAtStart = _snapshotApplySerial;
		var result = await TryGetSnapshotAsync();
		if ( !result.Success )
			return false;

		if ( readSerial != _snapshotReadSerial || applySerialAtStart != _snapshotApplySerial )
			return false;

		ReplaceSnapshot( result.Snapshot );
		return true;
	}

	public static async Task<(bool Success, Dictionary<long, PlayerLocalStatsData> Snapshot)> TryGetSnapshotAsync()
	{
		var dict = new Dictionary<long, PlayerLocalStatsData>();
		try
		{
			var url = $"{ApiBaseUrl.TrimEnd( '/' )}/api/player-stats";
			var json = await Http.RequestStringAsync( url );
			if ( string.IsNullOrWhiteSpace( json ) )
				return (true, dict);

			var doc = JsonSerializer.Deserialize<VaultDto>( json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true } );
			if ( doc?.Players is null )
				return (true, dict);

			foreach ( var kv in doc.Players )
			{
				if ( !long.TryParse( kv.Key, out var sid ) || !SteamIdRules.IsUsableSteam64Id( sid ) )
					continue;
				if ( kv.Value is null )
					continue;
				kv.Value.SteamId = sid;
				dict[sid] = kv.Value;
			}
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "PlayerStatsHttp: GET snapshot canceled" );
			return (false, dict);
		}
		catch ( Exception e )
		{
			Log.Warning( e, "PlayerStatsHttp: GET snapshot failed" );
			return (false, dict);
		}

		return (true, dict);
	}

	public static async Task<Dictionary<long, PlayerLocalStatsData>> GetSnapshotAsync()
	{
		var result = await TryGetSnapshotAsync();
		return result.Snapshot;
	}

	/// <summary> POST merge, then GET merged snapshot (server may require <c>X-Player-Stats-Secret</c> when set on Railway). </summary>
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
			await Http.RequestAsync( url, "POST", new StringContent( body, System.Text.Encoding.UTF8, "application/json" ) );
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

		var result = await TryGetSnapshotAsync();
		return result.Success ? result.Snapshot : null;
	}
}
