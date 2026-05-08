using Sandbox;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VeloxNeo.Driving;

namespace VeloxNeo;

[Group( "VeloxNeo" )]
[Title( "Lada 2108 - Car" )]
public partial class VeloxNeoChassis : VeloxNeoBase
{
	/// <summary>Если вкл — <see cref="WheelPowertrain"/> подставляет на колесо заданный <see cref="DebugDriveTorqueNm"/> вместо момента с мотора (только отладка трения/шасси).</summary>
	[Property, Group( "Debug" )] public bool DebugDriveTorqueOverride { get; set; }

	/// <summary>Момент привода на каждое моторное колесо (Н·м), когда включён <see cref="DebugDriveTorqueOverride"/>.</summary>
	[Property, Group( "Debug" )] public float DebugDriveTorqueNm { get; set; }

	protected override void OnStart()
	{
		base.OnStart();
		_sinceSpawn = 0;
		if ( Wheels is null || Wheels.Count == 0 )
			SetupWheels();
		if ( Wheels is null || Wheels.Count == 0 )
			return;

		if ( MotorWheels is null || MotorWheels.Count == 0 )
			MotorWheels = new List<VeloxNeoWheel>( Wheels );
		
		CreatePowertrain();

		Vehicles.Lada2107.Lada2107Tune.ApplyBaselineIfLada2107( this );
		Vehicles.Kamaz.KamazTune.ApplyBaselineIfKamazBort( this );

		ApplyWheelTuneFromInspector();

		if ( Engine.IsValid() && Engine.Type == Engine.EngineType.ICE )
			Engine.FlyingStartEnabled = true;
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( IsProxy )
			return;
		UpdateABS();
		UpdateESC();
		UpdateTCS();
		var dt = Time.Delta;
		SimulateAerodinamics( dt );
		SimulateDownforce();
		SimulateCurbAssist();
		SimulateAntiRollBarLimit();
		UpdateSteering( dt );
		UpdateUnflip( dt );
		UpdateDrift( dt );
	}

	private void UpdateUnflip( float dt )
	{
		if ( !Body.IsValid() )
			return;

		if ( Math.Abs( SteeringAngle ) < 0.1f )
			return;

		if ( IsOnGround || Math.Abs( WorldRotation.Roll() ) < 60 )
			return;

		var angVel = Body.WorldTransform.PointToLocal( WorldPosition + Body.AngularVelocity );


		float maxAngularVelocity = 2.0f;

		float velocityFactor = 1.0f - Math.Clamp( Math.Abs( angVel.x ) / maxAngularVelocity, 0f, 1f );

		if ( velocityFactor <= 0.01f )
			return;

		var force = SteeringAngle * velocityFactor * 150;

		Body.AngularVelocity -= Body.WorldRotation.Forward * force * dt;
	}

	[Rpc.Broadcast]
	public void TriggerSpeedtrap( string trapId, string trapLabel, float kmh )
	{
		if ( Sandbox.UI.VeloxNeoDriveTuneHud.ResolveChassisFromLocalOccupant() != this )
			return;

		if ( !Application.IsDedicatedServer )
			Sound.Play( "sounds/map/speedtrap.sound" );

		var isDriver = Components.TryGet<VeloxNeoVehicle>( out var vehForRole ) && vehForRole.IsValid()
			&& VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehForRole );

		long recordSteamId = 0L;
		if ( Components.TryGet<VeloxNeoVehicle>( out var vehForSteam ) && vehForSteam.IsValid()
		     && VeloxNeoRaceRecords.TryGetDriverSteamId( vehForSteam, out var driverSid ) )
			recordSteamId = driverSid;

		if ( recordSteamId == 0L )
		{
			var pl = Player.FindLocalPlayer();
			var pd = pl?.PlayerData;
			if ( pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
				recordSteamId = pd.SteamId;
		}

		float? prevBest = null;
		if ( recordSteamId != 0L
		     && PlayerStatsHttp.LastSnapshot.TryGetValue( recordSteamId, out var snap )
		     && snap?.SpeedtrapRecords is { } rmap
		     && rmap.TryGetValue( trapId, out var prevRec )
		     && prevRec is not null )
		{
			prevBest = prevRec.SpeedKmh;
		}

		var isNewPb = !prevBest.HasValue || kmh > prevBest.Value + 0.0001f;

		var hudArgs = new Sandbox.UI.SpeedTrapHud.ShowArgs
		{
			SpeedKmh     = kmh,
			IsNewPb      = isNewPb,
			PrevBestKmh  = prevBest,
			TrapId       = trapId,
			TrapLabel    = trapLabel,
			LocalSteamId = recordSteamId
		};

		if ( isDriver && isNewPb && recordSteamId != 0L && !string.IsNullOrWhiteSpace( trapId ) )
		{
			Sandbox.UI.SpeedTrapHud.Show( hudArgs, refreshImmediately: false );
			var vid = "";
			if ( Components.TryGet<VeloxNeoVehicle>( out var vv ) && vv is { IsValid: true } )
				vid = VehicleCloudId.Resolve( vv.GameObject );
			_ = PushSpeedtrapThenRefreshLeaderboardAsync( recordSteamId, trapId, kmh, vid, hudArgs );
			return;
		}

		Sandbox.UI.SpeedTrapHud.Show( hudArgs );
	}

	private static async Task PushSpeedtrapThenRefreshLeaderboardAsync( long recordSteamId, string trapId, float kmh, string vehicleId, Sandbox.UI.SpeedTrapHud.ShowArgs hudArgs )
	{
		await PlayerVehicleCloudSync.PushSpeedtrapRecordAsync( recordSteamId, trapId, kmh, vehicleId );
		await GameTask.MainThread();
		Sandbox.UI.SpeedTrapHud.RefreshLeaderboard( hudArgs );
	}
}
