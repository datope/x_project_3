using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary> Accepts legacy JSON <c>"trap": 123.4</c> or <c>"trap": { "SpeedKmh", "VehicleId" }</c>. </summary>
public sealed class SpeedtrapRecordsDictionaryConverter : JsonConverter<Dictionary<string, SpeedtrapRecordCloudDto>>
{
	public override Dictionary<string, SpeedtrapRecordCloudDto> Read( ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options )
	{
		if ( reader.TokenType == JsonTokenType.Null )
			return null;

		if ( reader.TokenType != JsonTokenType.StartObject )
			throw new JsonException( "Expected object for SpeedtrapRecords." );

		var dict = new Dictionary<string, SpeedtrapRecordCloudDto>( StringComparer.Ordinal );
		while ( reader.Read() && reader.TokenType != JsonTokenType.EndObject )
		{
			if ( reader.TokenType != JsonTokenType.PropertyName )
				continue;

			var key = reader.GetString();
			if ( string.IsNullOrEmpty( key ) )
				continue;

			reader.Read();
			var dto = ReadEntry( ref reader );
			if ( dto is not null )
				dict[key] = dto;
		}

		return dict;
	}

	private static SpeedtrapRecordCloudDto ReadEntry( ref Utf8JsonReader reader )
	{
		switch ( reader.TokenType )
		{
			case JsonTokenType.Number:
				return new SpeedtrapRecordCloudDto { SpeedKmh = (float)reader.GetDouble() };
			case JsonTokenType.StartObject:
			{
				using var doc = JsonDocument.ParseValue( ref reader );
				var root = doc.RootElement;
				var sp = 0f;
				if ( root.TryGetProperty( "SpeedKmh", out var p0 ) && p0.ValueKind == JsonValueKind.Number )
					sp = (float)p0.GetDouble();
				else if ( root.TryGetProperty( "speedKmh", out var p1 ) && p1.ValueKind == JsonValueKind.Number )
					sp = (float)p1.GetDouble();
				var vid = "";
				if ( root.TryGetProperty( "VehicleId", out var v0 ) && v0.ValueKind == JsonValueKind.String )
					vid = v0.GetString() ?? "";
				else if ( root.TryGetProperty( "vehicleId", out var v1 ) && v1.ValueKind == JsonValueKind.String )
					vid = v1.GetString() ?? "";
				return new SpeedtrapRecordCloudDto { SpeedKmh = sp, VehicleId = vid };
			}
			default:
				reader.Skip();
				return null;
		}
	}

	public override void Write( Utf8JsonWriter writer, Dictionary<string, SpeedtrapRecordCloudDto> value, JsonSerializerOptions options )
	{
		if ( value is null )
		{
			writer.WriteNullValue();
			return;
		}

		writer.WriteStartObject();
		foreach ( var kv in value )
		{
			if ( string.IsNullOrEmpty( kv.Key ) || kv.Value is null )
				continue;
			writer.WritePropertyName( kv.Key );
			writer.WriteStartObject();
			writer.WriteNumber( "SpeedKmh", kv.Value.SpeedKmh );
			writer.WriteString( "VehicleId", kv.Value.VehicleId ?? "" );
			writer.WriteEndObject();
		}
		writer.WriteEndObject();
	}
}
