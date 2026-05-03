using Sandbox;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

public sealed class EconomyTransactionResult
{
	public bool Success { get; init; }
	public long Balance { get; init; }
	public bool Applied { get; init; }
	public string TransactionId { get; init; } = "";
}

public static class EconomyHttp
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	private sealed class EconomyResponseDto
	{
		public bool Ok { get; set; }
		public long Balance { get; set; }
		public bool Applied { get; set; }
		public string TransactionId { get; set; } = "";
		public Dictionary<string, PlayerStatsHttp.PlayerLocalStatsData> Players { get; set; } = new();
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

	public static async Task<EconomyTransactionResult> ApplyTransactionAsync(
		long steamId,
		string transactionId,
		long delta,
		string source,
		Dictionary<string, object> meta = null )
	{
		if ( !SteamIdRules.IsUsableSteam64Id( steamId ) )
			return new EconomyTransactionResult { Success = false, TransactionId = transactionId ?? "" };
		if ( string.IsNullOrWhiteSpace( transactionId ) || delta == 0 || string.IsNullOrWhiteSpace( source ) )
			return new EconomyTransactionResult { Success = false, TransactionId = transactionId ?? "" };

		try
		{
			var url = $"{PlayerStatsHttp.ApiBaseUrl.TrimEnd( '/' )}/api/economy/transactions";
			var body = JsonSerializer.Serialize( new
			{
				transactionId,
				steamId = steamId.ToString(),
				delta,
				source,
				meta
			}, JsonOptions );
			var response = await Http.RequestAsync(
				url,
				"POST",
				new StringContent( body, Encoding.UTF8, "application/json" ),
				BuildWriteHeaders() );

			if ( !response.IsSuccessStatusCode )
			{
				Log.Warning( $"EconomyHttp: transaction POST HTTP {(int)response.StatusCode}" );
				return new EconomyTransactionResult { Success = false, TransactionId = transactionId };
			}

			var json = await response.Content.ReadAsStringAsync();
			var dto = JsonSerializer.Deserialize<EconomyResponseDto>( json, JsonOptions );
			if ( dto is null || !dto.Ok )
				return new EconomyTransactionResult { Success = false, TransactionId = transactionId };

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

			return new EconomyTransactionResult
			{
				Success = true,
				Balance = dto.Balance,
				Applied = dto.Applied,
				TransactionId = string.IsNullOrWhiteSpace( dto.TransactionId ) ? transactionId : dto.TransactionId
			};
		}
		catch ( OperationCanceledException e )
		{
			Log.Warning( e, "EconomyHttp: transaction POST canceled" );
			return new EconomyTransactionResult { Success = false, TransactionId = transactionId };
		}
		catch ( Exception e )
		{
			Log.Warning( e, "EconomyHttp: transaction POST failed" );
			return new EconomyTransactionResult { Success = false, TransactionId = transactionId };
		}
	}
}
