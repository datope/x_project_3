using Sandbox.Movement;
namespace Meteor.Movement;

/// <summary>
/// The character is not bound by physics.
/// </summary>
[Icon( "self_improvement" ), Group( "Movement" ), Title( "MoveMode - Noclip" )]
public class MoveModeNoclip : MoveMode
{
	[Property] public int Priority { get; set; } = 100;

	public static bool CanNoclip => Game.IsEditor;

	/// <summary>
	/// Button to toggle noclipping.
	/// </summary>
	[Property, InputAction]
	public string NoclipButton { get; set; } = "noclip";

	/// <summary>
	/// Command to toggle noclipping.
	/// </summary>
	[ConCmd( "noclip", Help = "Toggles noclipping." )]
	public static void NoclipCommand()
	{
		if ( !CanNoclip )
			return;

		var caller = Game.ActiveScene.GetAllComponents<MoveModeNoclip>()
			.FirstOrDefault( x => x.Network.Owner == Rpc.Caller );

		if ( !caller.IsValid() ) return;

		caller.IsNoclipping = !caller.IsNoclipping;
	}

	/// <summary>
	/// Set to true when entering a noclip <see cref="MoveMode"/>.
	/// </summary>
	public bool IsNoclipping { get; set; }

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !Input.Pressed( NoclipButton ) ) return;
		if ( !CanNoclip )
			return;
		IsNoclipping = !IsNoclipping;

	}

	public override int Score( PlayerController controller )
	{
		if ( IsNoclipping ) return Priority;
		return -100;
	}

	public override void AddVelocity()
	{
		Controller.Body.Velocity = Controller.WishVelocity * 5;
	}
	public override void UpdateRigidBody( Rigidbody body )
	{
		body.Gravity = false;
		body.LinearDamping = 10.0f;
		body.AngularDamping = 1.0f;
	}

	public override Vector3 UpdateMove( Rotation eyes, Vector3 input )
	{
		float speed = 2000.0f;

		if ( Input.Down( "Run" ) )
			speed *= 2.0f;

		if ( Input.Down( "Forward" ) )
			input += Vector3.Forward * speed;

		if ( Input.Down( "Backward" ) )
			input += Vector3.Backward * speed;

		if ( Input.Down( "Left" ) )
			input += Vector3.Left * speed;

		if ( Input.Down( "Right" ) )
			input += Vector3.Right * speed;

		if ( Input.Down( "Jump" ) )
			input += Vector3.Up * speed;

		if ( Input.Down( "Duck" ) )
		{
			input += Vector3.Down * speed;
			Input.Clear( "Duck" );
		}

		return eyes * input;
	}

	public override void OnModeBegin()
	{

		Controller.FeetCollider.IsTrigger = true;
		Controller.BodyCollider.IsTrigger = true;

		Controller.Renderer.Set( "b_noclip", true );
	}

	public override void OnModeEnd( MoveMode next )
	{
		Controller.FeetCollider.IsTrigger = false;
		Controller.BodyCollider.IsTrigger = false;

		Controller.Renderer.Set( "b_noclip", false );
	}
}
