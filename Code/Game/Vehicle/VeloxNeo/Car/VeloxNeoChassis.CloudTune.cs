using System;
using System.Linq;
using System.Threading.Tasks;
using VeloxNeo.Driving;
using Sandbox;
using Sandbox.Driving;

namespace VeloxNeo;

/// <summary> Apply cloud-saved <see cref="VehicleWheelTuneCloudDto"/> once per session (after <see cref="PlayerStatsHttp"/> snapshot load). </summary>
public partial class VeloxNeoChassis
{
	private bool _cloudTuneApplied;
	private bool _cloudTuneFetchInFlight;
	private bool _cloudTuneFetchAttempted;
	private TimeSince _sinceSpawn;
	private TimeSince _sinceCloudTuneFetch;
	private const float CloudTuneFetchRetrySeconds = 2f;

	/// <summary> Re-apply wheels if cloud snapshot loads after prefab tune was already applied in <see cref="VeloXCar"/>. </summary>
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( IsProxy || _cloudTuneApplied )
			return;

		if ( !TryApplyCloudTune() )
		{
			TryFetchCloudTune();
			return;
		}

		_cloudTuneApplied = true;
		ApplyWheelTuneFromInspector();
	}

	private void TryFetchCloudTune()
	{
		if ( _cloudTuneFetchInFlight )
			return;
		if ( _cloudTuneFetchAttempted && _sinceCloudTuneFetch < CloudTuneFetchRetrySeconds )
			return;

		var pd = FindLocalPlayerData();
		if ( pd is not { IsValid: true } || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;

		_cloudTuneFetchAttempted = true;
		_sinceCloudTuneFetch = 0;
		_ = FetchCloudTuneAsync( pd.SteamId );
	}

	private async Task FetchCloudTuneAsync( long steamId )
	{
		_cloudTuneFetchInFlight = true;
		var result = await PlayerStatsHttp.TryGetPlayerStatsAsync( steamId );
		await GameTask.MainThread();

		_cloudTuneFetchInFlight = false;
		if ( !result.Success || !IsValid || _cloudTuneApplied )
			return;
		if ( result.Row is null )
		{
			_cloudTuneApplied = true;
			return;
		}

		if ( TryApplyCloudTune() )
		{
			_cloudTuneApplied = true;
			ApplyWheelTuneFromInspector();
			return;
		}

		var pd = FindLocalPlayerData();
		if ( pd is { IsValid: true }
			&& pd.SteamId == steamId
			&& PlayerStatsHttp.LastSnapshot.TryGetValue( steamId, out var row )
			&& row is not null )
		{
			_cloudTuneApplied = true;
		}
	}

	private bool TryApplyCloudTune()
	{
		if ( GameObject.Network?.Owner != Connection.Local )
			return false;

		if ( !Components.TryGet<VeloxNeoVehicle>( out var v ) )
			return false;
		if ( !v.IsValid() )
			return false;

		var pd = FindLocalPlayerData();
		if ( pd is not { IsValid: true } || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return false;

		if ( !PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) || row is null )
			return false;
		if ( row.VehicleTunes is null || row.VehicleTunes.Count == 0 )
			return false;

		var vid = VehicleCloudId.Resolve( v.GameObject );
		if ( !row.VehicleTunes.TryGetValue( vid, out var dto ) || dto is null )
			return false;

		WheelTuneAll ??= new VeloxNeoWheelTuneData();
		PowertrainTune ??= new VeloxNeoPowertrainTuneData();
		VehicleSoundTune ??= new VeloxNeoVehicleSoundTuneData();
		Components.TryGet<VeloxNeoCar>( out var cloudCar, FindMode.EverythingInSelfAndAncestors );
		Components.TryGet<VehicleRadio>( out var cloudRadio, FindMode.EverythingInSelfAndAncestors );
		VehicleWheelTuneCloudApply.CopyTo( dto, WheelTuneAll, PowertrainTune, VehicleSoundTune, cloudCar, cloudRadio, this );
		return true;
	}

	private static PlayerData FindLocalPlayerData()
	{
		var fromPlayer = Player.FindLocalPlayer()?.PlayerData;
		if ( fromPlayer is { IsValid: true } )
			return fromPlayer;

		return PlayerData.All.FirstOrDefault( pd => pd is { IsValid: true } && pd.IsMe );
	}
}
