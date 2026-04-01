// Port of https://github.com/Facepunch/sbox-libwheel — renamed to avoid clashing with Sandbox base types named Wheel.
using Sandbox;
using System;
using System.Linq;

namespace LibWheel;

[Category( "Vehicles" )]
[Title( "LibWheel Raycast Wheel" )]
[Icon( "sync" )]
public sealed class LibWheelRaycastWheel : Component
{
	[Property] public float MinSuspensionLength { get; set; } = 0f;
	[Property] public float MaxSuspensionLength { get; set; } = 8f;
	/// <summary> Spring rate (N per unit travel along the ray). Tuned for ApplyForceAt = true force (no /dt). </summary>
	[Property] public float SuspensionStiffness { get; set; } = 16500f;
	[Property] public float SuspensionDamping { get; set; } = 680f;
	[Property] public float WheelRadius { get; set; } = 14.0f;

	/// <summary> Extra rad/s per unit of <see cref="ApplyMotorTorque"/> (visual only; host sees real motor). </summary>
	[Property, Group( "Visual" )] public float VisualMotorSpinScale { get; set; } = 0.001f;

	/// <summary> Moves <c>wheel_visual</c> down along hub local -Z (Bentayga hubs use Z-up); aligns tread with raycast contact. </summary>
	[Property, Group( "Visual" )] public float VisualTireDropLocalZ { get; set; } = 6f;

	[Property, Group( "Grip" )] public float MinGripBlend { get; set; } = 0.42f;
	[Property, Group( "Grip" )] public float MinSurfaceFrictionScale { get; set; } = 0.62f;

	[Property] public WheelFrictionInfo ForwardFriction { get; set; }
	[Property] public WheelFrictionInfo SideFriction { get; set; }

	public bool IsGrounded => _groundTrace.Hit;

	const float LowSpeedThreshold = 16f;

	SceneTraceResult _groundTrace;
	Rigidbody _rigidbody;
	GameObject _visual;
	Vector3 _traceStart;
	Vector3 _traceDown;
	float _traceRayLength;
	float _motorTorque;
	float _suspensionTotalLength;
	float _spinRadians;

	protected override void OnEnabled()
	{
		_rigidbody = Components.GetInAncestorsOrSelf<Rigidbody>();
		_suspensionTotalLength = (MaxSuspensionLength + WheelRadius) - MinSuspensionLength;
	}

	protected override void OnStart()
	{
		_visual = GameObject.Children.FirstOrDefault( c => c.Name == "wheel_visual" );
		if ( _visual.IsValid() && VisualTireDropLocalZ > 0f )
			_visual.LocalPosition = new Vector3( 0f, 0f, -VisualTireDropLocalZ );
	}

	protected override void OnFixedUpdate()
	{
		if ( !_rigidbody.IsValid() )
			return;

		DoTrace();

		if ( !IsProxy )
		{
			UpdateSuspension();
			UpdateWheelForces();
		}

		AccumulateVisualSpinRadians();
		if ( !IsProxy )
			_motorTorque = 0f;
	}

	protected override void OnUpdate()
	{
		if ( !_visual.IsValid() )
			return;

		var deg = _spinRadians * (180f / MathF.PI);
		_visual.LocalRotation = Rotation.FromAxis( Vector3.Right, deg );
	}

	/// <summary> Roll from hub forward speed + motor (gas/brake); runs every physics step on all peers. </summary>
	void AccumulateVisualSpinRadians()
	{
		if ( !_visual.IsValid() )
			return;

		var vForward = Vector3.Dot( _rigidbody.GetVelocityAtPoint( WorldPosition ), WorldRotation.Forward );
		var ω = vForward / Math.Max( 0.001f, WheelRadius );
		if ( !IsProxy )
			ω += _motorTorque * VisualMotorSpinScale;
		_spinRadians += ω * Time.Delta;
	}

	public void ApplyMotorTorque( float value )
	{
		_motorTorque = value;
	}

	void UpdateWheelForces()
	{
		if ( !IsGrounded )
			return;

		// Hub orientation (steering on front wheels); trace still uses chassis-down in DoTrace.
		var rot = WorldRotation;
		var forwardDir = rot.Forward;
		var sideDir = rot.Right;
		var wheelVelocity = _rigidbody.GetVelocityAtPoint( WorldPosition );
		var wheelSpeed = wheelVelocity.Length;

		float sideSlip = CalculateSlip( wheelVelocity, sideDir, wheelSpeed );
		float forwardSlip = CalculateSlip( wheelVelocity, forwardDir, wheelSpeed );

		var sideForce = CalculateFrictionForce( SideFriction, sideSlip, sideDir );
		var forwardForce = CalculateFrictionForce( ForwardFriction, forwardSlip, forwardDir );

		float factor = wheelSpeed.LerpInverse( 0f, LowSpeedThreshold );
		factor = MathF.Max( factor, MinGripBlend );
		var groundFriction = MathF.Max( _groundTrace.Surface.Friction, MinSurfaceFrictionScale );

		// ApplyForceAt expects continuous force (N); engine applies F·dt internally — do NOT divide by Time.Delta.
		var contactForce = (sideForce + forwardForce) * factor * groundFriction;
		contactForce += _motorTorque * forwardDir;
		_rigidbody.ApplyForceAt( WorldPosition, contactForce );
	}

	static float CalculateSlip( Vector3 velocity, Vector3 direction, float speed )
	{
		var epsilon = 0.01f;
		return Vector3.Dot( velocity, direction ) / (speed + epsilon);
	}

	static Vector3 CalculateFrictionForce( WheelFrictionInfo friction, float slip, Vector3 direction )
	{
		return -friction.Evaluate( MathF.Abs( slip ) ) * MathF.Sign( slip ) * direction;
	}

	public Vector3 GetCenter()
	{
		var up = _rigidbody.GameObject.WorldRotation.Up;
		return _groundTrace.EndPosition + up * WheelRadius;
	}

	void UpdateSuspension()
	{
		if ( !IsGrounded )
			return;

		var up = -_traceDown;
		var worldVelocity = _rigidbody.GetVelocityAtPoint( WorldPosition );
		// Signed distance along cast direction (chassis down) — more reliable than SceneTraceResult.Distance.
		var hitDist = Vector3.Dot( _groundTrace.EndPosition - _traceStart, _traceDown );
		hitDist = hitDist.Clamp( 0f, _traceRayLength );
		// Do NOT clamp to a tiny hitDist: with rest length ~58 that made k·(hit-rest) enormous and floated the car.
		if ( _groundTrace.StartedSolid && hitDist < 0.25f )
			hitDist = (_traceRayLength * 0.25f).Clamp( 0.25f, _traceRayLength );

		var suspensionCompression = hitDist - _suspensionTotalLength;
		var velAlongSpring = Vector3.Dot( worldVelocity, up );
		var dampingForce = -SuspensionDamping * velAlongSpring;
		var springForce = -SuspensionStiffness * suspensionCompression;
		var totalForce = dampingForce + springForce;

		_rigidbody.ApplyForceAt( WorldPosition, up * totalForce );
	}

	void DoTrace()
	{
		_traceDown = _rigidbody.GameObject.WorldRotation.Down;
		_traceStart = WorldPosition + _traceDown * MinSuspensionLength;
		var endPos = _traceStart + _traceDown * (MaxSuspensionLength + WheelRadius);
		_traceRayLength = (endPos - _traceStart).Length;

		_groundTrace = Scene.Trace
			.Radius( 1f )
			.IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "car" )
			.FromTo( _traceStart, endPos )
			.Run();
	}

	protected override void DrawGizmos()
	{
		if ( !Gizmo.IsSelected )
			return;

		Gizmo.Draw.IgnoreDepth = true;

		{
			var suspensionStart = Vector3.Zero - Vector3.Down * MinSuspensionLength;
			var suspensionEnd = Vector3.Zero + Vector3.Down * MaxSuspensionLength;

			Gizmo.Draw.Color = Color.Cyan;
			Gizmo.Draw.LineThickness = 0.25f;

			Gizmo.Draw.Line( suspensionStart, suspensionEnd );

			Gizmo.Draw.Line( suspensionStart + Vector3.Forward, suspensionStart + Vector3.Backward );
			Gizmo.Draw.Line( suspensionEnd + Vector3.Forward, suspensionEnd + Vector3.Backward );
		}

		{
			var circleAxis = Vector3.Right;
			var circlePosition = Vector3.Zero;

			Gizmo.Draw.LineThickness = 1.0f;
			Gizmo.Draw.Color = Color.White;
			Gizmo.Draw.LineCircle( circlePosition, circleAxis, WheelRadius );
		}

		{
			var arrowStart = Vector3.Forward * WheelRadius;
			var arrowEnd = arrowStart + Vector3.Forward * 8f;

			Gizmo.Draw.Color = Color.Red;
			Gizmo.Draw.Arrow( arrowStart, arrowEnd, 4, 1 );
		}
	}
}
