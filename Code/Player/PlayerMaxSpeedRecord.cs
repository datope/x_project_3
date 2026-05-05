using Sandbox;
using System;
using System.Linq;
using VeloxNeo.Driving;

/// <summary>
/// Samples pawn speed (on foot + vehicle seat). Host applies locally; owner client RPCs to host (server sim velocity is often wrong).
/// </summary>
[Title( "Player Max Speed Record" )]
[Category( "Player" )]
public sealed class PlayerMaxSpeedRecord : Component
{
	[RequireComponent] public Player Player { get; set; }

	private const float ClientSubmitIntervalSeconds = 1f;
	private const float MinRecordDeltaKmh = 0.25f;

	/// <summary> Last frame’s sampled speed (km/h); used by HUD / scoreboard. </summary>
	public float LastSampledSpeedKmh { get; private set; }

	private Vector3 _lastSeatPos;
	private bool _hadSeat;

	private float _rpcWindowMaxKmh;
	private float _rpcWindowElapsed;
	private string _rpcWindowVehicleId = "";
	private string _lastTuneStatusVehicleId = "";
	private int _lastTuneStatusStage = -1;
	private TimeSince _sinceTuneStatusSubmit;
	private const float TuneStatusSubmitIntervalSeconds = 1f;

	/// <summary> Sample every frame so peaks between physics ticks are not missed. </summary>
	protected override void OnUpdate()
	{
		if ( Player is not { IsValid: true } )
			return;

		var pd = Player.PlayerData;
		if ( !pd.IsValid() )
			return;

		var tracker = pd.GameObject.Components.Get<UMaxSpeedTracker>();
		if ( !tracker.IsValid() )
			return;

		var controller = Player.Controller;
		if ( !controller.IsValid() )
			return;

		float speedKmh = 0f;
		var vehicleId = "";
		var chair = Scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == controller );

		if ( chair.IsValid() )
		{
			vehicleId = ResolveVehicleId( chair );
			var currentPos = chair.SeatPosition.IsValid() ? chair.SeatPosition.WorldPosition : chair.GameObject.WorldPosition;
			if ( _hadSeat )
			{
				var dist = (currentPos - _lastSeatPos).Length;
				if ( dist < 4000f )
					speedKmh = MathX.InchToMeter( dist / Time.Delta ) * 3.6f;
			}

			_lastSeatPos = currentPos;
			_hadSeat = true;
		}
		else
		{
			_hadSeat = false;
			speedKmh = MathX.InchToMeter( controller.Velocity.Length ) * 3.6f;
		}

		LastSampledSpeedKmh = speedKmh;
		SubmitTuneStatus( pd, vehicleId );

		var offlineOrHost = !Networking.IsActive || Networking.IsHost;
		if ( offlineOrHost )
		{
			tracker.RecordSpeed( speedKmh, vehicleId );
			return;
		}

		if ( Connection.Local is null || Player.Network.Owner != Connection.Local )
			return;

		if ( speedKmh > _rpcWindowMaxKmh )
		{
			_rpcWindowMaxKmh = speedKmh;
			_rpcWindowVehicleId = vehicleId;
		}
		_rpcWindowElapsed += Time.Delta;
		if ( _rpcWindowElapsed < ClientSubmitIntervalSeconds )
			return;

		_rpcWindowElapsed = 0f;
		if ( _rpcWindowMaxKmh <= tracker.MaxSpeedKmh + MinRecordDeltaKmh )
		{
			_rpcWindowMaxKmh = 0f;
			_rpcWindowVehicleId = "";
			return;
		}

		pd.RpcSubmitSpeedSample( _rpcWindowMaxKmh, _rpcWindowVehicleId );
		_rpcWindowMaxKmh = 0f;
		_rpcWindowVehicleId = "";
	}

	private static string ResolveVehicleId( BaseChair chair )
	{
		if ( chair is null || !chair.IsValid() )
			return "";

		var root = chair.GameObject.Root;
		return root.Components.TryGet<VeloxNeoVehicle>( out var vehicle ) && vehicle.IsValid()
			? VehicleCloudId.Resolve( vehicle.GameObject )
			: "";
	}

	private void SubmitTuneStatus( PlayerData pd, string vehicleId )
	{
		if ( pd is not { IsValid: true } || string.IsNullOrWhiteSpace( vehicleId ) )
			return;

		var stage = 0;
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row ) && row is not null )
		{
			if ( row.VehicleTunes is not null
				&& row.VehicleTunes.TryGetValue( vehicleId, out var tune )
				&& tune?.TuneStage is int tuneStage )
			{
				stage = Math.Clamp( tuneStage, 0, Sandbox.UI.VeloxNeoDriveTuneHud.MaxTuneStage );
			}
			else if ( row.VehicleTuneStages is not null
				&& row.VehicleTuneStages.TryGetValue( vehicleId, out var ownedStage ) )
			{
				stage = Math.Clamp( ownedStage, 0, Sandbox.UI.VeloxNeoDriveTuneHud.MaxTuneStage );
			}
		}

		if ( _lastTuneStatusVehicleId == vehicleId && _lastTuneStatusStage == stage && _sinceTuneStatusSubmit < TuneStatusSubmitIntervalSeconds )
			return;

		_lastTuneStatusVehicleId = vehicleId;
		_lastTuneStatusStage = stage;
		_sinceTuneStatusSubmit = 0;

		if ( !Networking.IsActive || Networking.IsHost )
		{
			pd.ActiveVehicleId = vehicleId;
			pd.ActiveTuneStage = stage;
			return;
		}

		if ( Connection.Local is null || Player.Network.Owner != Connection.Local )
			return;

		pd.RpcSubmitTuneStatus( vehicleId, stage );
	}
}
