using Sandbox;
using System.Linq;

/// <summary>
/// Samples pawn speed (on foot + vehicle seat). Host applies locally; owner client RPCs to host (server sim velocity is often wrong).
/// </summary>
[Title( "Player Max Speed Record" )]
[Category( "Player" )]
public sealed class PlayerMaxSpeedRecord : Component
{
	[RequireComponent] public Player Player { get; set; }

	/// <summary> Last frame’s sampled speed (km/h); used by HUD / scoreboard. </summary>
	public float LastSampledSpeedKmh { get; private set; }

	private Vector3 _lastSeatPos;
	private bool _hadSeat;

	private float _rpcWindowMaxKmh;
	private float _rpcWindowElapsed;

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
		var chair = Scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == controller );

		if ( chair.IsValid() )
		{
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

		var offlineOrHost = !Networking.IsActive || Networking.IsHost;
		if ( offlineOrHost )
		{
			tracker.RecordSpeed( speedKmh );
			return;
		}

		if ( Connection.Local is null || Player.Network.Owner != Connection.Local )
			return;

		_rpcWindowMaxKmh = Math.Max( _rpcWindowMaxKmh, speedKmh );
		_rpcWindowElapsed += Time.Delta;
		if ( _rpcWindowElapsed < 0.1f )
			return;

		_rpcWindowElapsed = 0f;
		if ( _rpcWindowMaxKmh < 0.25f )
		{
			_rpcWindowMaxKmh = 0f;
			return;
		}

		pd.RpcSubmitSpeedSample( _rpcWindowMaxKmh );
		_rpcWindowMaxKmh = 0f;
	}
}
