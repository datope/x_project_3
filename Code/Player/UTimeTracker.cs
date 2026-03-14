using Sandbox;
using System;

[Title( "UTime Tracker" )]
[Category( "Player" )]
public sealed class UTimeTracker : Component
{
	[Property, Sync]
	public float TotalTime { get; set; }

	[Property, Sync]
	public float SessionTime { get; set; }

	public PlayerData PlayerData => Components.Get<PlayerData>();

	private TimeSince lastSave = 0;
	private const float SaveInterval = 30f; // Save every 30 seconds

	protected override void OnStart()
	{
		if ( !Networking.IsHost ) return;

		LoadData();
		SessionTime = 0;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;

		TotalTime += Time.Delta;
		SessionTime += Time.Delta;

		if ( lastSave > SaveInterval )
		{
			SaveData();
			lastSave = 0;
		}
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost )
		{
			SaveData();
		}
	}

	private string GetSavePath()
	{
		if ( !PlayerData.IsValid() ) return null;
		return $"utime/{PlayerData.SteamId}.json";
	}

	private void LoadData()
	{
		var path = GetSavePath();
		if ( string.IsNullOrEmpty( path ) ) return;

		if ( FileSystem.Data.FileExists( path ) )
		{
			try
			{
				var data = FileSystem.Data.ReadJson<UTimeData>( path );
				TotalTime = data.TotalTime;
			}
			catch ( Exception e )
			{
				Log.Error( $"Failed to load UTime data for {PlayerData.DisplayName}: {e.Message}" );
				TotalTime = 0;
			}
		}
		else
		{
			TotalTime = 0;
		}
	}

	private void SaveData()
	{
		var path = GetSavePath();
		if ( string.IsNullOrEmpty( path ) ) return;

		var data = new UTimeData { TotalTime = TotalTime };
		
		try
		{
			FileSystem.Data.WriteJson( path, data );
		}
		catch ( Exception e )
		{
			Log.Error( $"Failed to save UTime data for {PlayerData.DisplayName}: {e.Message}" );
		}
	}

	public class UTimeData
	{
		public float TotalTime { get; set; }
	}
}
