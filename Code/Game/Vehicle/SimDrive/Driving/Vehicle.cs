using System;
using SimDrive;

namespace Sandbox.Driving;

public partial class Vehicle : Component, Component.IPressable, PlayerController.IEvents, Component.ITintable
{
	public sealed class Seat : BaseChair
	{
		public override void OnParentDestroy()
		{
			if ( Occupant.IsValid() )
				Eject( Occupant );
		}

		public Vehicle Vehicle { get; private set; }
		public override bool CanLeave( PlayerController player )
		{
			return base.CanLeave( player );
		}

		public override bool CanEnter( PlayerController player )
		{
			if ( Vehicle.DoorsLocked )
			{
				return false;
			}

			return base.CanEnter( player );
		}
		protected override void OnAwake()
		{
			Vehicle = Components.Get<Vehicle>( FindMode.EverythingInSelfAndAncestors );
			base.OnAwake();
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
			if ( Seats.Count == 0 )
				return null;

			return Seats[0].Occupant;
		}
	}
	public List<PlayerController> Passengers => [.. Seats.Where( x => x.IsValid() && !x.IsDriver && x.Occupant.IsValid() ).Select( x => x.Occupant )];
	public bool HasPassengers => Passengers.Count != 0;

	[RequireComponent, Property] public DriveChassisBase Controller { get; protected set; }
	public Collider Collider => Controller.Collider;
	[Property] public ModelRenderer BodyRenderer { get; protected set; }
	public IEnumerable<ModelRenderer> WheelsRenderers => Controller.Wheels.Select( x => x.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) );

	[ClientEditable] public Color Color { get => ((ITintable)BodyRenderer).Color; set => ((ITintable)BodyRenderer).Color = value; }
	[ClientEditable] public Color WheelsColor { get => WheelsRenderers.First().Tint; set => WheelsRenderers.All( x => { x.Tint = value; return true; } ); }

	public Material BodyMaterial;


	[Rpc.Host]
	public void EjectPassengers()
	{
		foreach ( var pass in Passengers )
		{
			pass.GameObject.SetParent( null );
		}
	}

	private PlayerController lastDriver;

	protected override void OnUpdate()
	{
		base.OnUpdate();

		if ( !IsProxy && Driver.IsValid() && !Driver.IsProxy )
		{
			if ( Input.Keyboard.Pressed( "b" ) )
			{
				VehicleFix3rdView.Enabled = !VehicleFix3rdView.Enabled;
			}
		}
	}

	protected override void OnFixedUpdate()
	{
		UpdateLights();
		if ( IsProxy )
			return;

		if ( lastDriver != Driver )
		{
			Controller.EngineIgnition = Driver.IsValid();
			Controller.DriverId = Driver?.Network?.Owner.Id ?? Guid.Empty;
			lastDriver = Driver;
		}

	}

	bool IPressable.CanPress( IPressable.Event e )
	{

		if ( !e.Source.Components.TryGet<PlayerController>( out var contr ) )
			return false;

		if ( contr.GameObject.Parent != Scene )
			return false;


		return !Seats.Find( x => x.IsValid() && x.Occupant == contr ).IsValid();
	}

	public bool Press( IPressable.Event e )
	{

		foreach ( var seat in Seats )
		{
			if ( seat.IsOccupied )
				continue;
			seat.Press( e );
			return true;
		}

		return false;
	}
}
