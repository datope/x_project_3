using System;
using VeloxNeo.Driving;
using Sandbox;
using Sandbox.Driving;

namespace VeloxNeo;

/// <summary> Apply cloud-saved <see cref="VehicleWheelTuneCloudDto"/> once per session (after <see cref="PlayerStatsHttp"/> snapshot load). </summary>
public partial class VeloxNeoChassis
{
	private bool _cloudTuneApplied;
	private TimeSince _sinceSpawn;

	/// <summary> Re-apply wheels if cloud snapshot loads after prefab tune was already applied in <see cref="VeloXCar"/>. </summary>
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( IsProxy || _cloudTuneApplied )
			return;
		if ( _sinceSpawn > 45f )
		{
			_cloudTuneApplied = true;
			return;
		}

		if ( !TryApplyCloudTune() )
			return;

		_cloudTuneApplied = true;
		ApplyWheelTuneFromInspector();
	}

	private bool TryApplyCloudTune()
	{
		if ( GameObject.Network?.Owner != Connection.Local )
			return false;

		if ( !Components.TryGet<VeloxNeoVehicle>( out var v ) )
			return false;
		if ( !v.IsValid() )
			return false;

		var pl = Player.FindLocalPlayer();
		if ( pl is null || !pl.IsValid() )
			return false;
		var pd = pl.PlayerData;
		if ( pd is null || !pd.IsValid() || !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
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
}
