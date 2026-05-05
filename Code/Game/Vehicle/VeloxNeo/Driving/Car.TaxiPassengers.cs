using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Npcs.Taxi;

namespace VeloxNeo.Driving;

public sealed partial class VeloxNeoCar
{
	private enum TaxiMusicRequestKind
	{
		None,
		VolumeLouder,
		VolumeQuieter,
		TurnOn
	}

	private const float TaxiPassengerImpactWarningSpeed = 500f;
	private const float TaxiRideImpactLineCooldownSeconds = 4f;
	private const float InchPerSecondToKmh = 0.0254f * 3.6f;
	private const float WorldUnitToKilometer = 0.0254f / 1000f;
	private const float TaxiBaseFare = 30f;
	private const float TaxiFarePerKilometer = 40f;
	private const float TaxiTipFractionOfBaseFare = 0.15f;

	private static readonly string[] PickupLines =
	[
		"Please get me there as fast as you can.",
		"I am in a hurry, please drive fast.",
		"Thanks for picking me up. Let's make it quick.",
		"Please take the fastest route.",
		"I hope you know the roads well.",
		"Good evening. I need to get there quickly.",
		"Let's not waste any time, please.",
		"I am running late, so speed matters today.",
		"Please keep it quick and clean.",
		"I trust you can make this a fast ride.",
		"Take me there quickly, but try not to scare me.",
		"Thanks for stopping. I really need this ride.",
		"Please get me there without too much drama.",
		"I have somewhere important to be.",
		"Let's make this a smooth trip."
	];

	private static readonly string[] MusicLouderLines =
	[
		"Could you turn the music up a little, please?",
		"Can you make the music a bit louder?",
		"I like this track. Could you turn it up?",
		"Could we have a little more music in here?",
		"Turn it up a bit, please. The ride feels too quiet.",
		"A little more volume would be nice.",
		"Could you raise the music volume, please?",
		"Mind making the music louder?",
		"This song deserves a bit more volume."
	];

	private static readonly string[] MusicQuieterLines =
	[
		"Could you turn the music down a little, please?",
		"Can you lower the music, please?",
		"The music is a bit loud. Could you turn it down?",
		"Could we make it a little quieter in here?",
		"Please lower the music. I need a calmer ride.",
		"That is a bit too loud for me.",
		"Mind turning the volume down?",
		"Could you reduce the music volume, please?",
		"I would appreciate a quieter ride."
	];

	private static readonly string[] MusicTurnOnLines =
	[
		"Could you turn on some music, please?",
		"Mind putting some music on for the ride?",
		"It is quiet in here. Could we have music?",
		"Please turn the radio on if you can.",
		"I would enjoy some music on this trip."
	];

	private static readonly string[] ImpactWarningLines =
	[
		"Careful! That was a hard hit.",
		"Hey, watch the road!",
		"Please drive more carefully.",
		"Whoa! Try not to hit everything.",
		"That did not feel safe.",
		"Easy there, I would like to arrive in one piece.",
		"Please keep the car under control.",
		"Are we supposed to survive this ride?",
		"That sounded expensive."
	];

	private static readonly string[] GoodFinalLines =
	[
		"Great ride, thank you.",
		"That was fast and smooth. Thanks.",
		"Excellent driving. I appreciate it.",
		"That was a really good trip.",
		"Fast, clean, and comfortable. Nice work.",
		"I enjoyed that ride. Thank you.",
		"You handled that very well.",
		"That was exactly the ride I needed.",
		"Perfect timing. Thank you for the ride.",
		"You made that look easy.",
		"I got here faster than expected. Great work.",
		"That was a five-star ride in my book.",
		"I will remember this taxi next time."
	];

	private static readonly string[] MidFinalLines =
	[
		"Thanks. It was okay.",
		"We got there, but the ride could have been smoother.",
		"Not bad, but there is room to improve.",
		"That was acceptable, I suppose.",
		"Thanks, but the ride was a little uneven.",
		"It was fine. Nothing special.",
		"We made it, and that counts.",
		"Decent ride, but I have had better.",
		"Thank you. It was not perfect, but it worked.",
		"Could have been smoother, but we arrived.",
		"That was alright. Please take it easier next time.",
		"Not my favorite ride, but not the worst either.",
		"I appreciate the lift, even if it was a bit rough."
	];

	private static readonly string[] BadFinalLines =
	[
		"I am never taking this taxi again.",
		"That was a rough ride.",
		"Please be more careful with your next passenger.",
		"That was not a comfortable experience.",
		"I need a moment after that ride.",
		"Next time, please drive like you have passengers.",
		"That was stressful from start to finish.",
		"I am glad this trip is over.",
		"I think I will walk next time.",
		"That ride was way too intense for me.",
		"Please slow down before someone gets hurt.",
		"I did not feel safe in this taxi.",
		"I am leaving this car as quickly as possible."
	];

	private static readonly string[] GoodReviews =
	[
		"Fast, clean, and surprisingly comfortable.",
		"I would happily ride with this driver again.",
		"The driver was quick without making the ride feel unsafe.",
		"Great service. The trip felt smooth and professional.",
		"This driver understands how to move through the city.",
		"Excellent ride. I got there quickly and calmly.",
		"Good speed, good control, good service.",
		"That was one of the better taxi rides I have had.",
		"The driver balanced speed and comfort perfectly.",
		"I felt safe the whole way and arrived quickly.",
		"This was professional taxi service.",
		"The trip was smooth, quick, and pleasant.",
		"I would gladly tip extra for that kind of driving."
	];

	private static readonly string[] MidReviews =
	[
		"It was fine, but the driver could be smoother.",
		"The ride got me there, but it was not very memorable.",
		"Decent service, with a few rough moments.",
		"The driver did okay, but there is room to improve.",
		"Not bad overall, just not especially pleasant.",
		"The trip was acceptable for a quick taxi ride.",
		"I got where I needed to go, so I cannot complain too much.",
		"Average ride. Nothing terrible, nothing amazing.",
		"The driver did enough, but not much more.",
		"A little more care would make this much better.",
		"The ride was useful, but not very comfortable.",
		"I arrived on time, though the trip felt rough in places.",
		"The service was okay, but I expected a smoother ride."
	];

	private static readonly string[] BadReviews =
	[
		"The ride felt unsafe and uncomfortable.",
		"I would not recommend this driver.",
		"Too many hard hits and not enough care.",
		"The driver needs to think more about passengers.",
		"That was stressful, loud, and rough.",
		"I expected a taxi ride, not a survival test.",
		"The driver ignored what I asked for.",
		"I hope the next ride is much safer than this one.",
		"The car took too many hits for my liking.",
		"I spent most of the ride worrying about the next crash.",
		"The driver needs more practice before taking passengers.",
		"I would rather be late than ride like that again.",
		"The trip felt careless from beginning to end."
	];

	private TaxiPassengerNpc _currentTaxiPassenger;
	private TaxiRideSession _taxiRideSession;
	private double _nextTaxiPassengerImpactLineTime;

	public bool HasTaxiPassenger => _currentTaxiPassenger.IsValid();

	public bool HasTaxiPassengerForDestination( string pointId )
	{
		return _currentTaxiPassenger.IsValid() && _currentTaxiPassenger.DestinationPointId == pointId;
	}

	public Guid TaxiPassengerOwnerId =>
		_currentTaxiPassenger.IsValid() ? _currentTaxiPassenger.AssignedDriverId : Guid.Empty;

	public bool HasTaxiPassengerAssignedTo( Guid driverId ) =>
		driverId != Guid.Empty && TaxiPassengerOwnerId == driverId;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		UpdateTaxiPassengerInput();
		UpdateTaxiRideSession();
	}

	private void UpdateTaxiPassengerInput()
	{
		if ( IsProxy || !TaxiMode || HasTaxiPassenger )
			return;

		if ( !Driver.IsValid() || Driver.IsProxy )
			return;

		if ( !Sandbox.Input.Keyboard.Pressed( "f" ) )
			return;

		foreach ( var point in Scene.GetAllComponents<global::TaxiRidePoint>() )
		{
			if ( point.IsValid() && point.IsLocalTargetPoint() && point.IsStoppedVehicleInZone( this ) )
			{
				RequestTaxiPassengerPickup( point.PointId );
				return;
			}
		}
	}

	[Rpc.Host]
	private void RequestTaxiPassengerPickup( string pointId )
	{
		if ( !Networking.IsHost || string.IsNullOrWhiteSpace( pointId ) )
			return;

		var point = Scene.GetAllComponents<global::TaxiRidePoint>()
			.FirstOrDefault( x => x.IsValid() && x.PointId == pointId );

		point?.TryCallPassengerFor( this );
	}

	public bool TrySeatTaxiPassenger( TaxiPassengerNpc passenger, global::TaxiRidePoint pickupPoint )
	{
		if ( !Networking.IsHost || !passenger.IsValid() || !pickupPoint.IsValid() )
			return false;

		if ( HasTaxiPassenger || !TaxiMode )
			return false;

		var driver = Driver;
		if ( !driver.IsValid() || driver.Network.Owner is not { } owner )
			return false;

		if ( !passenger.CanBePickedUpBy( owner.Id, pickupPoint.PointId ) )
			return false;

		var seat = Seats.Count >= 4 && Seats[3].IsValid() && !IsSeatActuallyOccupied( Seats[3] )
			? Seats[3]
			: Seats.Skip( 1 ).FirstOrDefault( x => x.IsValid() && !IsSeatActuallyOccupied( x ) );
		if ( !seat.IsValid() )
			return false;

		var seatPoint = seat.SeatPosition ?? seat.GameObject;
		if ( !seatPoint.IsValid() )
			return false;

		_currentTaxiPassenger = passenger;
		passenger.BoardVehicle( this, seatPoint, seat.SitHeight );
		StartTaxiRideSession( passenger, pickupPoint, owner );
		return true;
	}

	public bool TryDropOffTaxiPassenger( global::TaxiRidePoint dropoffPoint )
	{
		if ( !Networking.IsHost || !dropoffPoint.IsValid() || !_currentTaxiPassenger.IsValid() )
			return false;

		var passenger = _currentTaxiPassenger;
		if ( !passenger.IsValid() || passenger.DestinationPointId != dropoffPoint.PointId )
			return false;

		var driver = Driver;
		if ( !driver.IsValid() || driver.Network.Owner is not { } owner )
			return false;

		dropoffPoint.GetPassengerDropOff( this, out var exitPosition, out var walkAwayDirection );
		passenger.ExitVehicle( exitPosition, walkAwayDirection, this );
		FinishTaxiRideSession();
		_currentTaxiPassenger = null;
		GameManager.Current?.CompleteTaxiRideForDriver( owner.Id, this );
		return true;
	}

	public void NotifyTaxiPassengerImpact( float normalSpeed )
	{
		if ( normalSpeed < TaxiPassengerImpactWarningSpeed )
			return;

		if ( Networking.IsHost )
		{
			RecordTaxiPassengerImpact( normalSpeed );
			return;
		}

		SubmitTaxiPassengerImpact( normalSpeed );
	}

	[Rpc.Host]
	private void SubmitTaxiPassengerImpact( float normalSpeed )
	{
		RecordTaxiPassengerImpact( normalSpeed );
	}

	private void StartTaxiRideSession( TaxiPassengerNpc passenger, global::TaxiRidePoint pickupPoint, Connection owner )
	{
		var destination = Scene.GetAllComponents<global::TaxiRidePoint>()
			.FirstOrDefault( x => x.IsValid() && x.PointId == passenger.DestinationPointId && x.AssignedDriverId == owner.Id );

		var destinationPosition = destination.IsValid() ? destination.WorldPosition : WorldPosition;
		var routeDistance = (destinationPosition - WorldPosition).WithZ( 0f ).Length;

		_taxiRideSession = new TaxiRideSession
		{
			DriverOwner = owner,
			PassengerName = passenger.PassengerName,
			StartPosition = WorldPosition,
			DestinationPosition = destinationPosition,
			RouteDistance = MathF.Max( routeDistance, 1f )
		};

		Sandbox.UI.Chat.SendPassengerText( owner, passenger.PassengerName, PickRandom( PickupLines ) );
	}

	private void UpdateTaxiRideSession()
	{
		if ( !Networking.IsHost || _taxiRideSession is null || !_currentTaxiPassenger.IsValid() )
			return;

		if ( Controller is { IsValid: true } )
		{
			_taxiRideSession.SpeedKmhSum += Controller.TotalSpeed * InchPerSecondToKmh;
			_taxiRideSession.SpeedSampleCount++;
		}

		UpdateMusicRequestState();

		if ( _taxiRideSession.HalfwayChecked )
			return;

		var distanceToDestination = (WorldPosition - _taxiRideSession.DestinationPosition).WithZ( 0f ).Length;
		if ( distanceToDestination > _taxiRideSession.RouteDistance * 0.5f )
			return;

		_taxiRideSession.HalfwayChecked = true;
		TryStartMusicRequest();
	}

	private void TryStartMusicRequest()
	{
		if ( _taxiRideSession is null )
			return;

		var radio = GetTaxiRideRadio();
		if ( !radio.IsValid() )
			return;

		if ( !radio.IsPlaying )
		{
			if ( Random.Shared.Float( 0f, 1f ) > 0.5f )
				return;

			_taxiRideSession.MusicRequestKind = TaxiMusicRequestKind.TurnOn;
			_taxiRideSession.MusicRequestStartVolume = radio.Volume;
			_taxiRideSession.MusicRequestActive = true;
			_taxiRideSession.MusicRequestSatisfied = false;

			var turnOnLine = PickRandom( MusicTurnOnLines );
			Sandbox.UI.Chat.SendPassengerText( _taxiRideSession.DriverOwner, _taxiRideSession.PassengerName, turnOnLine );
			return;
		}

		var volume = radio.Volume;
		var chance = volume < 20f || volume > 80f ? 0.6f : 0.2f;
		if ( Random.Shared.Float( 0f, 1f ) > chance )
			return;

		var wantsLouder = volume < 20f || (volume <= 80f && Random.Shared.Int( 0, 1 ) == 0);
		_taxiRideSession.MusicRequestKind = wantsLouder ? TaxiMusicRequestKind.VolumeLouder : TaxiMusicRequestKind.VolumeQuieter;
		_taxiRideSession.MusicRequestStartVolume = volume;
		_taxiRideSession.MusicRequestActive = true;
		_taxiRideSession.MusicRequestSatisfied = false;

		var volumeLine = wantsLouder ? PickRandom( MusicLouderLines ) : PickRandom( MusicQuieterLines );
		Sandbox.UI.Chat.SendPassengerText( _taxiRideSession.DriverOwner, _taxiRideSession.PassengerName, volumeLine );
	}

	private void UpdateMusicRequestState()
	{
		if ( _taxiRideSession is not { MusicRequestActive: true, MusicRequestSatisfied: false } )
			return;

		var radio = GetTaxiRideRadio();
		if ( !radio.IsValid() )
			return;

		switch ( _taxiRideSession.MusicRequestKind )
		{
			case TaxiMusicRequestKind.TurnOn:
				if ( radio.IsPlaying )
					_taxiRideSession.MusicRequestSatisfied = true;
				return;

			case TaxiMusicRequestKind.VolumeLouder:
			{
				var volume = radio.Volume;
				if ( volume >= MathF.Max( 20f, _taxiRideSession.MusicRequestStartVolume + 12f ) )
					_taxiRideSession.MusicRequestSatisfied = true;
				return;
			}

			case TaxiMusicRequestKind.VolumeQuieter:
			{
				var volume = radio.Volume;
				if ( volume <= MathF.Min( 80f, _taxiRideSession.MusicRequestStartVolume - 12f ) )
					_taxiRideSession.MusicRequestSatisfied = true;
				return;
			}
		}
	}

	private Sandbox.Driving.VehicleRadio GetTaxiRideRadio()
	{
		return GameObject.Root.Components.Get<Sandbox.Driving.VehicleRadio>( FindMode.EverythingInSelfAndDescendants );
	}

	private void RecordTaxiPassengerImpact( float normalSpeed )
	{
		if ( !Networking.IsHost || _taxiRideSession is null || !_currentTaxiPassenger.IsValid() )
			return;

		_taxiRideSession.HardImpactCount++;
		_taxiRideSession.ImpactSpeedTotal += normalSpeed;

		if ( Time.Now < _nextTaxiPassengerImpactLineTime )
			return;

		_nextTaxiPassengerImpactLineTime = Time.Now + TaxiRideImpactLineCooldownSeconds;
		Sandbox.UI.Chat.SendPassengerText( _taxiRideSession.DriverOwner, _taxiRideSession.PassengerName, PickRandom( ImpactWarningLines ) );
	}

	private void FinishTaxiRideSession()
	{
		if ( !Networking.IsHost || _taxiRideSession is null )
			return;

		UpdateMusicRequestState();

		var averageSpeedKmh = _taxiRideSession.SpeedSampleCount > 0
			? _taxiRideSession.SpeedKmhSum / _taxiRideSession.SpeedSampleCount
			: 0f;

		var speedScore = GetSpeedScore( averageSpeedKmh );
		var impactScore = GetImpactScore( _taxiRideSession.ImpactSpeedTotal );
		var responsivenessScore = ApplySafetyToResponsivenessScore( GetResponsivenessScore(), impactScore );
		var ratingFloat = (speedScore + responsivenessScore + impactScore) / 3f;
		var rating = Math.Clamp( (int)MathF.Round( ratingFloat ), 1, 5 );
		var paymentCoefficient = Math.Clamp( 0.5f + (rating - 1) * 0.25f, 0.5f, 1.5f );
		var tipCoefficient = GetTipCoefficient( rating );
		var distanceKm = _taxiRideSession.RouteDistance * WorldUnitToKilometer;
		var baseFare = TaxiBaseFare + distanceKm * TaxiFarePerKilometer;
		var finalFare = baseFare * paymentCoefficient;
		var tipAmount = baseFare * TaxiTipFractionOfBaseFare * tipCoefficient;
		var totalPayout = finalFare + tipAmount;
		var review = PickReview( rating );
		var payoutDollars = Math.Max( 0L, (long)MathF.Round( totalPayout ) );

		var driverData = PlayerData.For( _taxiRideSession.DriverOwner );
		if ( driverData.IsValid() && payoutDollars > 0 )
		{
			EconomyService.AwardMoney(
				driverData,
				$"taxi:ride:{_taxiRideSession.RideId:N}",
				payoutDollars,
				"taxi_ride",
				new Dictionary<string, object>
				{
					["rating"] = ratingFloat,
					["distanceKm"] = distanceKm,
					["passenger"] = _taxiRideSession.PassengerName
				} );

			if ( PlayerStatsHttp.LastSnapshot.TryGetValue( driverData.SteamId, out var row )
				&& row.OnboardingStep < OnboardingFlow.CompletedStep )
			{
				EconomyService.AwardMoney(
					driverData,
					$"onboarding:complete:{driverData.SteamId}",
					EconomyService.OnboardingCompletionReward,
					"onboarding_complete",
					new Dictionary<string, object>
					{
						["completedStep"] = OnboardingFlow.CompletedStep
					} );
			}
		}

		// Push taxi stats to cloud (rating 1-5, payout). Server will merge (sum trips/earnings, weighted avg rating).
		if ( driverData.IsValid() && SteamIdRules.IsUsableSteam64Id( driverData.SteamId ) )
		{
			_ = PlayerVehicleCloudSync.PushTaxiStatsAsync( driverData.SteamId, ratingFloat, payoutDollars );
		}

		Sandbox.UI.Chat.SendPassengerText( _taxiRideSession.DriverOwner, _taxiRideSession.PassengerName, PickFinalLine( rating ) );
		Sandbox.UI.TaxiRideSummaryHud.ShowForDriver(
			_taxiRideSession.DriverOwner,
			_taxiRideSession.PassengerName,
			speedScore,
			impactScore,
			responsivenessScore,
			ratingFloat,
			averageSpeedKmh,
			distanceKm,
			paymentCoefficient,
			tipCoefficient,
			baseFare,
			finalFare,
			tipAmount,
			totalPayout,
			review );

		OnboardingFlow.NotifyTaxiRideCompleted( _taxiRideSession.DriverOwner );
		_taxiRideSession = null;
	}

	private static int GetSpeedScore( float averageSpeedKmh )
	{
		if ( averageSpeedKmh >= 110f ) return 5;
		if ( averageSpeedKmh >= 85f ) return 4;
		if ( averageSpeedKmh >= 60f ) return 3;
		if ( averageSpeedKmh >= 35f ) return 2;
		return 1;
	}

	private int GetResponsivenessScore()
	{
		if ( _taxiRideSession is not { MusicRequestActive: true } )
			return 5;

		return _taxiRideSession.MusicRequestSatisfied ? 5 : 1;
	}

	private static int ApplySafetyToResponsivenessScore( int responsivenessScore, int safetyScore )
	{
		var multiplier = Math.Clamp( safetyScore, 1, 5 ) / 5f;
		return Math.Clamp( (int)MathF.Ceiling( responsivenessScore * multiplier ), 1, 5 );
	}

	private static int GetImpactScore( float impactSpeedTotal )
	{
		if ( impactSpeedTotal <= 0f ) return 5;
		if ( impactSpeedTotal <= 700f ) return 4;
		if ( impactSpeedTotal <= 1300f ) return 3;
		if ( impactSpeedTotal <= 2200f ) return 2;
		return 1;
	}

	private static float GetTipCoefficient( int rating )
	{
		if ( rating >= 4 && Random.Shared.Float( 0f, 1f ) < 0.12f )
			return Random.Shared.Float( 3f, 10f );

		return rating switch
		{
			5 => Random.Shared.Float( 1.4f, 3f ),
			4 => Random.Shared.Float( 0.8f, 2f ),
			3 => Random.Shared.Float( 0.2f, 1f ),
			_ => 0f
		};
	}

	private static string PickFinalLine( int rating )
	{
		if ( rating >= 4 ) return PickRandom( GoodFinalLines );
		if ( rating >= 3 ) return PickRandom( MidFinalLines );
		return PickRandom( BadFinalLines );
	}

	private static string PickReview( int rating )
	{
		if ( rating >= 4 ) return PickRandom( GoodReviews );
		if ( rating >= 3 ) return PickRandom( MidReviews );
		return PickRandom( BadReviews );
	}

	private static string PickRandom( string[] lines )
	{
		return lines[Random.Shared.Int( 0, lines.Length - 1 )];
	}

	private sealed class TaxiRideSession
	{
		public Guid RideId { get; init; } = Guid.NewGuid();
		public Connection DriverOwner { get; init; }
		public string PassengerName { get; init; }
		public Vector3 StartPosition { get; init; }
		public Vector3 DestinationPosition { get; init; }
		public float RouteDistance { get; init; }
		public float SpeedKmhSum { get; set; }
		public int SpeedSampleCount { get; set; }
		public bool HalfwayChecked { get; set; }
		public bool MusicRequestActive { get; set; }
		public bool MusicRequestSatisfied { get; set; }
		public TaxiMusicRequestKind MusicRequestKind { get; set; }
		public float MusicRequestStartVolume { get; set; }
		public float ImpactSpeedTotal { get; set; }
		public int HardImpactCount { get; set; }
	}
}
