using System;
using Sandbox;

namespace VeloxNeo.Driving;

public sealed class SteeringWheel : Component
{
	[Property] public VeloxNeoVehicle Vehicle { get; set; }
	/// <summary>Визуальный объект руля. Крутится родитель с этим компонентом, а этот объект остается дочерним мешем.</summary>
	[Property] public GameObject Wheel { get; set; }
	/// <summary>Визуальный множитель угла относительно <see cref="VeloxNeo.VeloxNeoBase.SteerAngle"/>.</summary>
	[Property] public float Multiplier { get; set; } = 3f;
	/// <summary>Ось вращения руля в <b>локальном</b> пространстве объекта <see cref="Wheel"/> (например <c>Up</c>, <c>Right</c>, <c>Backward</c>).</summary>
	[Property, Group( "Steer visual" )] public Vector3 LocalSpinAxis { get; set; } = Vector3.Backward;

	private Rotation _baseLocalRotation;
	private bool _hasBaseLocalRotation;

	private Vector3 NormalizedSpinAxis
	{
		get
		{
			var a = LocalSpinAxis;
			return a.LengthSquared < 1e-12f ? Vector3.Backward : a.Normal;
		}
	}

	protected override void OnStart()
	{
		base.OnStart();
		CaptureBaseLocalRotation();
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( VeloxNeoWheel.WheelVisualsFrozen )
			return;

		if ( !Vehicle.IsValid() || Wheel is null || !Wheel.IsValid() )
			return;
		var chassis = Vehicle.Controller;
		if ( chassis is null || !chassis.IsValid() )
			return;

		var target = SteeringTargetRotation( chassis.SteerAngle.yaw * Multiplier * 2f );
		LocalRotation = LocalRotation.SlerpTo( target, Time.Delta * 15f );
	}

	protected override void DrawGizmos()
	{
		if ( VeloxNeoWheel.WheelVisualsFrozen )
			return;

		if ( !Wheel.IsValid() || !Vehicle.IsValid() )
			return;

		if ( !Gizmo.IsSelected )
		{
			var chassis = Vehicle.Controller;
			if ( chassis is null || !chassis.IsValid() )
				return;
			var target = SteeringTargetRotation( chassis.SteerAngle.yaw * Multiplier * 2f );
			LocalRotation = LocalRotation.SlerpTo( target, Time.Delta * 15f );
			return;
		}

		using ( Gizmo.Scope( "steering" ) )
		{
			var target = SteeringTargetRotation( MathF.Sin( Time.Now ) * 45f * Multiplier * 2f );
			LocalRotation = LocalRotation.SlerpTo( target, Time.Delta * 15f );
		}

	}

	private void CaptureBaseLocalRotation()
	{
		if ( _hasBaseLocalRotation )
			return;

		_baseLocalRotation = LocalRotation;
		_hasBaseLocalRotation = true;
	}

	private Rotation SteeringTargetRotation( float angleDegrees )
	{
		CaptureBaseLocalRotation();
		return _baseLocalRotation.RotateAroundAxis( NormalizedSpinAxis, angleDegrees );
	}

	[Button]
	public void SetByBounds()
	{
		if ( Wheel is null || !Wheel.IsValid() )
			return;
		if ( !Wheel.Components.TryGet<ModelRenderer>( out var renderer, FindMode.EverythingInSelfAndDescendants ) || !renderer.IsValid() )
			return;


		var undoScope = Scene.Editor?.UndoScope( "SetByBounds" ).WithGameObjectChanges( [GameObject, Wheel], GameObjectUndoFlags.Properties );

		using ( undoScope.Push() )
		{
			var pivotOffset = Wheel.LocalPosition + renderer.LocalBounds.Center;

			// Move this pivot to the model center while moving the visual child back,
			// so the wheel stays visually in place but rotates around the new pivot.
			LocalPosition += pivotOffset;
			Wheel.LocalPosition -= pivotOffset;
		}
	}
}
