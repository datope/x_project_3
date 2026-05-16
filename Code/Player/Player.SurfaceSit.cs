using System.Linq;
using Sandbox;

public sealed partial class Player
{
	const float SurfaceSitSeatOffsetZ = -16f;
	const float SurfaceSitEyeOffsetZ = 30f;

	private static bool IsSurfaceSitInputPressed()
	{
		if ( !Input.Keyboard.Pressed( "e" ) )
			return false;

		return Input.Keyboard.Down( "ALT" )
			|| Input.Keyboard.Down( "LEFTALT" )
			|| Input.Keyboard.Down( "RIGHTALT" );
	}

	[Rpc.Host]
	private void RequestSurfaceSit()
	{
		if ( Rpc.Caller != Network.Owner )
			return;
		if ( Controller is not { IsValid: true } controller )
			return;
		if ( Scene is null || !Scene.IsValid )
			return;
		if ( Scene.GetAll<BaseChair>().Any( x => x.IsValid() && x.IsOccupied && x.GetOccupant() == controller ) )
			return;

		var eyes = EyeTransform;
		var trace = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * controller.ReachLength )
			.IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "player" )
			.UseHitPosition( true )
			.Run();

		if ( !trace.Hit || !trace.GameObject.IsValid() )
			return;

		var sitRotation = Rotation.FromYaw( controller.EyeAngles.yaw + 180f );
		var chairObject = new GameObject( true, "Surface Sit Chair" );
		chairObject.Flags |= GameObjectFlags.NotSaved;

		var parent = trace.GameObject;
		if ( parent.IsValid() )
			chairObject.Parent = parent;

		chairObject.WorldPosition = trace.HitPosition;
		chairObject.WorldRotation = sitRotation;

		var chair = chairObject.Components.Create<SurfaceSitChair>();
		chair.SitPose = BaseChair.AnimatorSitPose.Chair;
		chair.SitHeight = 0f;
		chair.TooltipTitle = "";
		chair.SeatPosition = CreateSurfaceSitPoint( chairObject, "Seat Position", SurfaceSitSeatOffsetZ );
		chair.EyePosition = CreateSurfaceSitPoint( chairObject, "Eye Position", SurfaceSitEyeOffsetZ );

		if ( Networking.IsActive )
			chairObject.NetworkSpawn( true, null );

		if ( chair.CanEnter( controller ) )
		{
			chair.Sit( controller );
			controller.EyeAngles = sitRotation.Angles();
		}
		else
		{
			chairObject.Destroy();
		}
	}

	private static GameObject CreateSurfaceSitPoint( GameObject parent, string name, float localZ )
	{
		var point = new GameObject( true, name );
		point.Flags |= GameObjectFlags.NotSaved;
		point.Parent = parent;
		point.LocalPosition = Vector3.Up * localZ;
		point.LocalRotation = Rotation.Identity;
		return point;
	}
}
