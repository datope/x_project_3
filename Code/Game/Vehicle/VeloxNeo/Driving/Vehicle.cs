using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo;
using VeloxNeo.Vehicles.Kamaz;
using Sandbox.Citizen;
using Sandbox.Driving;

namespace VeloxNeo.Driving;

public partial class VeloxNeoVehicle : Component, Component.IPressable, PlayerController.IEvents, Component.ITintable
{
	public sealed class Seat : BaseChair
	{
		public override void OnParentDestroy()
		{
			if ( Occupant.IsValid() )
				Eject( Occupant );
		}

		public VeloxNeoVehicle Vehicle { get; private set; }
		public override bool CanLeave( PlayerController player )
		{
			if ( TuneshopTuneSession.IsActive && TuneshopTuneSession.ActiveVehicle == Vehicle )
				return false;

			if ( !Vehicle.CanPlayerUseOtherPlayerVehicleSeatAtCurrentSpeed( player, entering: false ) )
				return false;

			var canLeave = base.CanLeave( player );
			if ( canLeave )
				Vehicle.FreezeOtherPlayerVehicleForSeatTransition( player );

			return canLeave;
		}

		public override bool CanEnter( PlayerController player )
		{
			if ( Vehicle.DoorsLocked )
			{
				return false;
			}

			if ( !Vehicle.CanPlayerUseOtherPlayerVehicleSeatAtCurrentSpeed( player, entering: true ) )
				return false;

			// Bot blocks only driver seat; passenger seats remain available
			if ( IsDriver && BotOccupant.IsValid() )
				return false;

			return base.CanEnter( player );
		}

		[Sync( SyncFlags.FromHost )] public Sandbox.Npcs.RaceBotNpc BotOccupant { get; set; }

		protected override void OnAwake()
		{
			Vehicle = Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndAncestors );
			base.OnAwake();
		}

		public override void UpdatePlayerAnimator( PlayerController player, SkinnedModelRenderer renderer )
		{
			base.UpdatePlayerAnimator( player, renderer );

			renderer.Set( "holdtype", (int)CitizenAnimationHelper.HoldTypes.None );
			renderer.Set( "attack_hold", 0f );
		}

		[Property] public bool IsDriver { get; set; } = true;
		public PlayerController Occupant => GetOccupant();
		public Transform Offset => LocalTransform;
		[Property] public GameObject LeftFoot { get; set; }
		[Property] public GameObject RightFoot { get; set; }
		[Property] public GameObject LeftHand { get; set; }
		[Property] public GameObject RightHand { get; set; }

		protected override void DrawGizmos()
		{
			
			Transform child = (SeatPosition ?? GameObject).WorldTransform;
			Transform transform = GameObject.WorldTransform.ToLocal( in child );

			SceneModel sceneModel = Gizmo.Draw.Model( "models/citizen_human/citizen_human_male.vmdl", transform.WithScale( 1f ) );
			sceneModel.ColorTint = Color.White.WithAlpha( 0.9f );
			sceneModel.SetAnimParameter( "sit", (int)SitPose );
			sceneModel.SetAnimParameter( "sit_offset_height", SitHeight * 12f );
			sceneModel.SetAnimParameter( "b_grounded", value: true );
			sceneModel.SetAnimParameter( "b_climbing", value: false );
			sceneModel.SetAnimParameter( "b_swim", value: false );
			sceneModel.SetAnimParameter( "duck", value: false );
			if ( LeftHand.IsValid() && LeftHand.Active ) SetIk( sceneModel, "hand_left", LeftHand.WorldTransform );
			else ClearIk( sceneModel, "hand_left" );

			if ( RightHand.IsValid() && RightHand.Active ) SetIk( sceneModel, "hand_right", RightHand.WorldTransform );
			else ClearIk( sceneModel, "hand_right" );

			if ( LeftFoot.IsValid() && LeftFoot.Active ) SetIk( sceneModel, "foot_left", LeftFoot.WorldTransform );
			else ClearIk( sceneModel, "foot_left" );

			if ( RightFoot.IsValid() && RightFoot.Active ) SetIk( sceneModel, "foot_right", RightFoot.WorldTransform );
			else ClearIk( sceneModel, "foot_right" );

			sceneModel.Update( RealTime.Delta * 10f );
		}

		private void SetIk( SceneModel sceneModel, string name, Transform tx )
		{
			Transform child = (SeatPosition ?? GameObject).WorldTransform;
			tx = child.ToLocal( in tx );
			sceneModel.SetAnimParameter( "ik." + name + ".enabled", value: true );
			sceneModel.SetAnimParameter( "ik." + name + ".position", tx.Position );
			sceneModel.SetAnimParameter( "ik." + name + ".rotation", tx.Rotation );
		}

		private static void ClearIk( SceneModel sceneModel, string name )
		{
			sceneModel.SetAnimParameter( "ik." + name + ".enabled", value: false );
		}

		private PlayerController _lastOccupant;
		public override Transform CalculateEyeTransform( PlayerController controller )
		{
			if ( !controller.IsProxy )
			{
				if ( _lastOccupant != controller )
				{
					controller.ThirdPerson = true;
					_lastOccupant = controller;
				}
				return Vehicle.CameraUpdate( controller );
			}

			return base.CalculateEyeTransform( controller );
		}

	}

	protected override void OnStart()
	{
		base.OnStart();
		EnsureOwnableOnRoot();

		if ( BodyRenderer is null || !BodyRenderer.IsValid() )
		{
			var searchRoot = GameObject;
			foreach ( var child in searchRoot.Children )
			{
				if ( child.Name != "body_visual" )
					continue;
				if ( child.Components.TryGet<ModelRenderer>( out var mr ) )
				{
					BodyRenderer = mr;
					break;
				}
			}
		}
	}

	protected override void OnAwake()
	{
		base.OnAwake();
		if ( Controller is null || !Controller.IsValid() )
			Controller = Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( BodyRenderer is null || !BodyRenderer.IsValid() )
		{
			foreach ( var child in GameObject.Children )
			{
				if ( child.Name != "body_visual" )
					continue;
				if ( child.Components.TryGet<ModelRenderer>( out var mr ) )
				{
					BodyRenderer = mr;
					break;
				}
			}
		}
		if ( Seats is null )
			Seats = [];
		if ( Seats.Count == 0 )
		{
			foreach ( var seat in Components.GetAll<Seat>( FindMode.EverythingInSelfAndDescendants ) )
				Seats.Add( seat );
		}

		SortSeatsForEntryOrder();
		NormalizeSeatRoles();

		if ( !Components.TryGet<VehicleRaceUiMirror>( out _ ) )
			Components.Create<VehicleRaceUiMirror>();
	}

	private void EnsureOwnableOnRoot()
	{
		if ( !Networking.IsHost )
			return;

		var owner = Network.Owner;
		if ( owner is null )
			return;

		Ownable.Set( GameObject, owner );
	}

	private void SortSeatsForEntryOrder()
	{
		Seats.Sort( ( a, b ) =>
		{
			var driverCompare = (a.IsValid() && a.IsDriver ? 0 : 1).CompareTo( b.IsValid() && b.IsDriver ? 0 : 1 );
			if ( driverCompare != 0 )
				return driverCompare;

			return string.Compare( a.IsValid() ? a.GameObject.Name : "", b.IsValid() ? b.GameObject.Name : "", StringComparison.Ordinal );
		} );
	}

	private void NormalizeSeatRoles()
	{
		for ( var i = 0; i < Seats.Count; i++ )
		{
			if ( Seats[i].IsValid() )
				Seats[i].IsDriver = i == 0;
		}
	}

	public bool IsDriverSeat( Seat seat ) =>
		seat.IsValid() && Seats.Count > 0 && Seats[0].IsValid() && seat == Seats[0];

	private const float OtherPlayerVehicleSeatSpeedLimitKmh = 5f;
	private const float OtherPlayerVehicleSeatSpeedLimit = OtherPlayerVehicleSeatSpeedLimitKmh / 3.6f * 39.3701f;

	private bool IsOtherPlayersVehicle( Player player )
	{
		if ( !player.IsValid() )
			return false;

		var playerOwner = player.Network.Owner;
		if ( playerOwner is null )
			return false;

		var vehicleOwner = GameObject.Network.Owner;
		if ( vehicleOwner is null )
			vehicleOwner = Ownable.FindInSelfOrAncestors( GameObject )?.Owner;

		return vehicleOwner is not null && vehicleOwner != playerOwner;
	}

	private bool CanPlayerUseOtherPlayerVehicleSeatAtCurrentSpeed( PlayerController controller, bool entering )
	{
		var player = PlayerFromController( controller );
		if ( !IsOtherPlayersVehicle( player ) )
			return true;

		if ( Controller is null || !Controller.IsValid() || Controller.TotalSpeed <= OtherPlayerVehicleSeatSpeedLimit )
			return true;

		player.ShowVehicleSeatSpeedNotice( entering );
		return false;
	}

	protected bool IsSeatActuallyOccupied( Seat seat )
	{
		if ( !seat.IsValid() )
			return false;

		var occupant = seat.Occupant;
		if ( !occupant.IsValid() )
			return false;

		// BaseChair can keep a stale occupant for a short time after leave; standing players are parented back to the scene.
		return occupant.GameObject.Parent != Scene;
	}

	private const float DebugSeatTransitionFreezeSeconds = 0.75f;
	private bool _debugSeatFreezeActive;
	private bool _debugSeatFreezePreviousMotionEnabled;
	private Player _debugSeatFreezePlayer;
	private RealTimeUntil _debugSeatFreezeUntil;

	private static Player PlayerFromController( PlayerController controller )
	{
		if ( !controller.IsValid() )
			return null;

		return controller.GameObject.Components.Get<Player>( FindMode.EverythingInSelfAndAncestors );
	}

	private bool IsOtherPlayersVehicleForCrashDebug( PlayerController controller )
	{
		var player = PlayerFromController( controller );
		if ( !player.IsValid() || !player.CarSeatDebugEnabled )
			return false;
		
		return IsOtherPlayersVehicle( player );
	}

	private void FreezeOtherPlayerVehicleForSeatTransition( PlayerController controller )
	{
		if ( !Networking.IsHost || !IsOtherPlayersVehicleForCrashDebug( controller ) )
			return;

		var player = PlayerFromController( controller );
		if ( !player.IsValid() )
			return;

		var body = Controller?.Body;
		if ( !body.IsValid() )
			return;

		if ( !_debugSeatFreezeActive )
		{
			_debugSeatFreezePreviousMotionEnabled = body.MotionEnabled;
			_debugSeatFreezeActive = true;
		}

		_debugSeatFreezePlayer = player;
		player.IgnoreOtherPlayerVehicleSeatCrashes = true;
		SetDebugSeatCarFreezeState( body, true );
		_debugSeatFreezeUntil = DebugSeatTransitionFreezeSeconds;
	}

	private void UpdateDebugSeatTransitionFreeze()
	{
		if ( !Networking.IsHost || !_debugSeatFreezeActive || _debugSeatFreezeUntil > 0f )
			return;

		var body = Controller?.Body;
		if ( body.IsValid() )
			SetDebugSeatCarFreezeState( body, !_debugSeatFreezePreviousMotionEnabled );

		if ( _debugSeatFreezePlayer.IsValid() )
			_debugSeatFreezePlayer.IgnoreOtherPlayerVehicleSeatCrashes = false;

		_debugSeatFreezeActive = false;
		_debugSeatFreezePlayer = null;
	}

	[Rpc.Broadcast]
	private static void SetDebugSeatCarFreezeState( Rigidbody body, bool frozen )
	{
		if ( !body.IsValid() || body.IsProxy )
			return;

		if ( frozen )
		{
			body.Velocity = Vector3.Zero;
			body.AngularVelocity = Vector3.Zero;
		}

		body.MotionEnabled = !frozen;
	}

	private void CleanupStaleSeatOccupants()
	{
		foreach ( var seat in Seats )
		{
			if ( !seat.IsValid() || !seat.IsOccupied )
				continue;

			var occupant = seat.Occupant;
			if ( !occupant.IsValid() || occupant.GameObject.Parent != Scene )
				continue;

			seat.Eject( occupant );
		}
	}

	[Property] public List<Seat> Seats { get; set; } = [];
	[ClientEditable, Property, Sync] public bool DoorsLocked { get; set; }
	[Property] public Vector3 CameraOffset { get; set; } = new Vector3( -256f, 0f, 40f );
	public ulong OwnerSteamID => Owner?.SteamId ?? 0L;
	public string OwnerName => Owner.DisplayName;
	public bool IsOwner => !IsProxy;// Connection.Local.Id == PlayerId;

	public Connection Owner => Connection.Find( PlayerId );
	public Guid PlayerId { get; set; }
	public PlayerController Driver
	{
		get
		{
			if ( Seats.Count == 0 || !Seats[0].IsValid() )
				return null;

			return IsSeatActuallyOccupied( Seats[0] ) ? Seats[0].Occupant : null;
		}
	}
	public List<PlayerController> Passengers => [.. Seats.Skip( 1 ).Where( IsSeatActuallyOccupied ).Select( x => x.Occupant )];
	public bool HasPassengers => Passengers.Count != 0;

	[RequireComponent, Property] public VeloxNeoBase Controller { get; protected set; }
	public Collider Collider => Controller?.Collider;
	[Property] public ModelRenderer BodyRenderer { get; protected set; }
	public IEnumerable<ModelRenderer> WheelsRenderers
	{
		get
		{
			if ( Controller == null || Controller.Wheels == null )
				return Array.Empty<ModelRenderer>();
			
			return Controller.Wheels
				.Where( w => w.IsValid() )
				.Select( x => x.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
				.Where( mr => mr.IsValid() );
		}
	}

	[ClientEditable] public Color Color { get => ((ITintable)BodyRenderer).Color; set => ((ITintable)BodyRenderer).Color = value; }
	[ClientEditable]
	public Color WheelsColor
	{
		get
		{
			if ( !_wheelsHudColorLogicalSeeded )
			{
				_wheelsHudColorLogicalSeeded = true;
				if ( string.Equals( VehicleCloudId.Resolve( GameObject ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase ) )
				{
					// Для КамАЗа дефолтный цвет колёс — чёрный из material_8.vmat
					_wheelsHudColorLogical = new Color( 0.009616f, 0.009616f, 0.009616f, 1f );
				}
				else
				{
					var mr = WheelsRenderers.FirstOrDefault();
					_wheelsHudColorLogical = mr.IsValid() ? mr.Tint : Color.White;
				}
			}

			return _wheelsHudColorLogical;
		}
		set
		{
			_wheelsHudColorLogicalSeeded = true;
			_wheelsHudColorLogical = value;

			var roughFallback = 1f;
			var metalFallback = 0f;
			if ( Components.TryGet<VeloxNeoCar>( out var carHud ) )
			{
				roughFallback = carHud.WheelsRoughness;
				metalFallback = carHud.WheelsMetalness;
			}

			foreach ( var wr in WheelsRenderers )
			{
				if ( !wr.IsValid() )
					continue;

				if ( KamazTune.TryApplyHudToKamazWheelModel( wr, value, roughFallback, metalFallback ) )
					continue;

				wr.Tint = value;
			}
		}
	}

	public Material BodyMaterial;


	[Rpc.Host]
	public void EjectPassengers()
	{
		foreach ( var pass in Passengers )
		{
			pass.GameObject.SetParent( null );
		}
	}

	[Rpc.Owner]
	public void ApplyJobSwapPhysicsOnOwner( Vector3 velocity, Vector3 angularVelocity )
	{
		if ( !TryApplyJobSwapPhysics( velocity, angularVelocity ) )
			ApplyJobSwapPhysicsDelayed( velocity, angularVelocity );
	}

	private async void ApplyJobSwapPhysicsDelayed( Vector3 velocity, Vector3 angularVelocity )
	{
		await GameTask.DelayRealtimeSeconds( 0.05f );

		if ( !IsValid )
			return;

		TryApplyJobSwapPhysics( velocity, angularVelocity );
	}

	private bool TryApplyJobSwapPhysics( Vector3 velocity, Vector3 angularVelocity )
	{
		var body = Controller?.Body;
		if ( !body.IsValid() || body.IsProxy )
			return false;

		body.Velocity = velocity;
		body.AngularVelocity = angularVelocity;
		return true;
	}

	private PlayerController lastDriver;
	private Color _wheelsHudColorLogical = Color.White;
	private bool _wheelsHudColorLogicalSeeded;

	private const float MaxRenderDistanceSq = 11800f * 11800f; // ~300 м

	protected override void OnUpdate()
	{
		base.OnUpdate();

		if ( !IsProxy && Driver.IsValid() && !Driver.IsProxy )
		{
			if ( Input.Pressed( "VehicleFixedCam" ) )
			{
				VehicleFix3rdView.Enabled = !VehicleFix3rdView.Enabled;
			}
		}

		if ( IsProxy )
		{
			var cam = Scene.Camera;
			if ( cam.IsValid() )
			{
				var visible = (GameObject.WorldPosition - cam.WorldPosition).LengthSquared < MaxRenderDistanceSq;
				if ( BodyRenderer.IsValid() )
					BodyRenderer.Enabled = visible;
				foreach ( var wr in WheelsRenderers )
					if ( wr.IsValid() ) wr.Enabled = visible;
			}
		}
	}

	protected override void OnFixedUpdate()
	{
		UpdateLights();
		UpdateDebugSeatTransitionFreeze();

		if ( IsProxy )
			return;

		if ( Controller is null || !Controller.IsValid() )
			return;

		if ( lastDriver != Driver )
		{
			Controller.EngineIgnition = Driver.IsValid();
			Controller.DriverId = Driver.IsValid() ? Driver.Network?.Owner?.Id ?? Guid.Empty : Guid.Empty;
			lastDriver = Driver;
		}

	}

	bool IPressable.CanPress( IPressable.Event e )
	{

		if ( !e.Source.Components.TryGet<PlayerController>( out var contr ) )
			return false;

		if ( contr.GameObject.Parent != Scene )
			return false;

		CleanupStaleSeatOccupants();
		return !Seats.Any( x => IsSeatActuallyOccupied( x ) && x.Occupant == contr );
	}

	public bool Press( IPressable.Event e )
	{
		CleanupStaleSeatOccupants();

		if ( e.Source.Components.TryGet<PlayerController>( out var controller )
			&& !CanPlayerUseOtherPlayerVehicleSeatAtCurrentSpeed( controller, entering: true ) )
			return false;

		if ( Seats.Count > 0 && TryPressSeat( Seats[0], e ) )
			return true;

		foreach ( var seat in Seats.Skip( 1 ) )
		{
			if ( TryPressSeat( seat, e ) )
				return true;
		}

		return false;
	}

	private bool TryPressSeat( Seat seat, IPressable.Event e )
	{
		if ( !seat.IsValid() || IsSeatActuallyOccupied( seat ) )
			return false;

		if ( seat.BotOccupant.IsValid() )
			return false;

		if ( e.Source.Components.TryGet<PlayerController>( out var controller ) )
			FreezeOtherPlayerVehicleForSeatTransition( controller );

		return seat.Press( e );
	}
}
