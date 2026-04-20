using System;

namespace VeloxNeo.Driving;

public sealed class SteeringWheel : Component
{
	[Property] VeloxNeoVehicle Vehicle { get; set; }
	[Property] GameObject Wheel { get; set; }
	[Property] float Multiplayer { get; set; } = 3;
	protected override void OnUpdate()
	{
		base.OnUpdate();



		Wheel.LocalRotation = Wheel.LocalRotation.SlerpTo( Rotation.FromAxis( Vector3.Backward, Vehicle.Controller.SteerAngle.yaw * Multiplayer * 2 ), Time.Delta * 15 );
	}

	protected override void DrawGizmos()
	{


		if ( !Gizmo.IsSelected )
		{
			Wheel.LocalRotation = Wheel.LocalRotation.SlerpTo( Rotation.FromAxis( Vector3.Backward, Vehicle.Controller.SteerAngle.yaw * Multiplayer * 2 ), Time.Delta * 15 );
			return;
		}


		using ( Gizmo.Scope( "steering" ) )
		{
			Wheel.LocalRotation = Wheel.LocalRotation.SlerpTo( Rotation.FromAxis( Vector3.Backward, MathF.Sin( Time.Now ) * 45 * Multiplayer * 2 ), Time.Delta * 15 );
		}

	}

	[Button]
	public void SetByBounds()
	{
		var renderer = Wheel.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );


		var undoScope = Scene.Editor?.UndoScope( "SetByBounds" ).WithGameObjectChanges( [GameObject, Wheel], GameObjectUndoFlags.Properties );

		using ( undoScope.Push() )
		{
			LocalPosition = renderer.LocalBounds.Center;
			Wheel.WorldPosition = LocalPosition;
			renderer.WorldPosition = 0;
		}
	}
}
