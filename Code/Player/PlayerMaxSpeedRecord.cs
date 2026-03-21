using Sandbox;
using System.Linq;

/// <summary>
/// Host-only: samples pawn speed (on foot + vehicle seat) and updates <see cref="UMaxSpeedTracker"/> on PlayerData.
/// </summary>
[Title( "Player Max Speed Record" )]
[Category( "Player" )]
public sealed class PlayerMaxSpeedRecord : Component
{
	[RequireComponent] public Player Player { get; set; }

	private Vector3 _lastSeatPos;
	private bool _hadSeat;

	protected override void OnFixedUpdate()
	{
		var offlineOrHost = !Networking.IsActive || Networking.IsHost;
		if ( !offlineOrHost || Player is not { IsValid: true } )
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

		tracker.RecordSpeed( speedKmh );
	}
}
