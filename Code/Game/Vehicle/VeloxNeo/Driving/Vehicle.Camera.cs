using System;
using Sandbox.Driving;

namespace VeloxNeo.Driving;

public partial class VeloxNeoVehicle : Component.ICollisionListener
{

	public float yawSensitivity = 0.5f; // Reduced for smoother control
	public float pitchSensitivity = 0.5f; // Reduced for smoother control
	public float returnDelay = 1.5f; // Delay before returning to center

	public Angles EyeAngles => new( cameraPitch, cameraYaw, cameraRoll );
	private float cameraYaw;
	private float cameraPitch;
	private float cameraRoll;

	private Vector3 shakeOffset;
	public float shakeStrength = 1f;
	public float cameraFOVInternal = 100f;
	public float cameraFOVExternal = 90f;
	public float lookSensitivity = 1.0f;
	public bool cameraInvertX = false;
	public bool cameraInvertY = false;

	private TimeSince timeSinceLastInput;
	private bool _fixSmoothTargetsInited;
	private float _fixSmoothedTargetYaw;
	private float _fixSmoothedTargetPitch;
	private float _fixSmoothedTargetRoll;


	public float minCollisionForce = 50f;
	public float maxCollisionForce = 1500f;
	public float collisionPunchMultiplier = 0.1f;
	public float collisionShakeDuration = 0.5f;
	private TimeSince timeSinceCollision;
	private float currentShakeIntensity;

	void ICollisionListener.OnCollisionStart( Collision collision )
	{
		float normalizedForce = MathX.Remap( collision.Contact.NormalSpeed, minCollisionForce, maxCollisionForce, 0, 1 );

		Vector3 localCollisionDir = WorldTransform.NormalToLocal( collision.Contact.Normal );
		Vector3 localContactPoint = WorldTransform.PointToLocal( collision.Contact.Point );

		ApplyCollisionEffects( normalizedForce, localCollisionDir, localContactPoint );
	}

	private void ApplyCollisionEffects( float force, Vector3 localDirection, Vector3 contactPoint )
	{
		// РЎР±СЂР°СЃС‹РІР°РµРј С‚Р°Р№РјРµСЂ С‚СЂСЏСЃРєРё
		timeSinceCollision = 0;
		currentShakeIntensity = force;

		// Р’С‹С‡РёСЃР»СЏРµРј РёРЅС‚РµРЅСЃРёРІРЅРѕСЃС‚СЊ ViewPunch РЅР° РѕСЃРЅРѕРІРµ СЃРёР»С‹ Рё РЅР°РїСЂР°РІР»РµРЅРёСЏ
		float pitchForce = CalculatePitchForce( force, localDirection, contactPoint );

		ViewPunch( pitchForce, 0, 0 );
	}

	private float CalculatePitchForce( float force, Vector3 localDirection, Vector3 contactPoint )
	{
		// РЈРґР°СЂ СЃРїРµСЂРµРґРё/СЃР·Р°РґРё РІС‹Р·С‹РІР°РµС‚ РєРёРІР°РЅРёРµ РєР°РјРµСЂС‹
		float frontBackInfluence = Math.Abs( localDirection.x );

		// РЈРґР°СЂ СЃРЅРёР·Сѓ/СЃРІРµСЂС…Сѓ С‚Р°РєР¶Рµ РІР»РёСЏРµС‚ РЅР° pitch
		float verticalInfluence = Math.Abs( localDirection.z ) * 0.5f;

		// РћРїСЂРµРґРµР»СЏРµРј РЅР°РїСЂР°РІР»РµРЅРёРµ (РІРїРµСЂРµРґ/РЅР°Р·Р°Рґ)
		float direction = Math.Sign( localDirection.x ) * -1; // РРЅРІРµСЂС‚РёСЂСѓРµРј РґР»СЏ РµСЃС‚РµСЃС‚РІРµРЅРЅРѕРіРѕ СЌС„С„РµРєС‚Р°

		return force * (frontBackInfluence + verticalInfluence) * direction * 2f;
	}


	protected virtual Transform CameraUpdate( PlayerController controller )
	{
		if ( TuneshopTuneSession.TryGetOrbitCamera( this, controller, out var orbitTx ) )
			return orbitTx;

		UpdateCameraAngles( controller );

		float speed = Controller.Velocity.Length;
		DoEffects( Time.Delta, speed );

		return CameraSetup( controller );
	}

	private void UpdateCameraAngles( PlayerController controller )
	{
		if ( VehicleFix3rdView.Enabled )
			return;

		Angles input = Input.AnalogLook;
		bool hasInput = input.yaw != 0f || input.pitch != 0f;

		if ( hasInput )
		{
			timeSinceLastInput = 0f;
			centerStrength = 0;
			cameraYaw += input.yaw * 0.25f;
			cameraYaw %= 360f; // Wrap yaw to prevent overflow
			cameraPitch += input.pitch * 0.25f;
			cameraPitch = Math.Clamp( cameraPitch, -25f, 60f ); // Tighter pitch clamp for GTA-like feel
		}

	}

	private float centerStrength;
	private Transform CameraSetup( PlayerController controller )
	{
		if ( VehicleFix3rdView.Enabled )
		{
			var carAngles = WorldRotation.Angles();
			var velAngles = Vector3.VectorAngle( Controller.Velocity );
			float speed = Controller.Velocity.Length;

			const float minSpeed = 80f;
			const float blendRange = 200f;
			float velocityWeight = 0f;
			if ( speed > minSpeed )
				velocityWeight = Math.Clamp( (speed - minSpeed) / blendRange, 0f, 1f );

			const float pitchOffset = 16f;
			float rawYaw = LerpAngleShortest( carAngles.yaw, velAngles.yaw, velocityWeight );
			float rawPitch = LerpAngleShortest( carAngles.pitch + pitchOffset, velAngles.pitch + pitchOffset, velocityWeight );
			float rawRoll = carAngles.roll;

			if ( !_fixSmoothTargetsInited )
			{
				_fixSmoothedTargetYaw = cameraYaw;
				_fixSmoothedTargetPitch = cameraPitch;
				_fixSmoothedTargetRoll = cameraRoll;
				_fixSmoothTargetsInited = true;
			}

			const float fixTargetSmoothYaw = 2f;
			const float fixTargetSmoothPitch = 2.5f;
			const float fixTargetSmoothRoll = 2.5f;
			_fixSmoothedTargetYaw = ExpDecayAngle( _fixSmoothedTargetYaw, rawYaw, fixTargetSmoothYaw, Time.Delta );
			_fixSmoothedTargetPitch = ExpDecayAngle( _fixSmoothedTargetPitch, rawPitch, fixTargetSmoothPitch, Time.Delta );
			_fixSmoothedTargetRoll = ExpDecayAngle( _fixSmoothedTargetRoll, rawRoll, fixTargetSmoothRoll, Time.Delta );

			const float smallAngleDegrees = 5f;
			const float followYaw = 2.2f;
			const float followPitch = 5f;
			const float followRoll = 6f;
			const float slowFollowYaw = 0.45f;
			const float slowFollowPitch = 0.65f;
			const float slowFollowRoll = 0.65f;

			cameraPitch = UpdateFix3rdAngleFollow( cameraPitch, _fixSmoothedTargetPitch, followPitch, slowFollowPitch, smallAngleDegrees, Time.Delta );
			cameraYaw = UpdateFix3rdAngleFollow( cameraYaw, _fixSmoothedTargetYaw, followYaw, slowFollowYaw, smallAngleDegrees, Time.Delta );
			cameraRoll = UpdateFix3rdAngleFollow( cameraRoll, _fixSmoothedTargetRoll, followRoll, slowFollowRoll, smallAngleDegrees, Time.Delta );
		}
		else
		{
			_fixSmoothTargetsInited = false;
			float decay = Math.Clamp( (Controller.TotalSpeed - 155) * 0.002f, 0, 1 ) * 2.25f * centerStrength;

			if ( timeSinceLastInput > returnDelay )
				centerStrength = ExpDecay( centerStrength, 1, 2, Time.Delta );

			var ang = Vector3.VectorAngle( Controller.Velocity );
			cameraPitch = ExpDecayAngle( cameraPitch, ang.pitch, decay, Time.Delta );
			cameraYaw = ExpDecayAngle( cameraYaw, ang.yaw, decay, Time.Delta );
			cameraRoll = ExpDecayAngle( cameraRoll, ang.roll, 8, Time.Delta );
		}
		Angles finalAngles = new(
			cameraPitch + punchPitch,
			cameraYaw + punchYaw,
			cameraRoll + punchRoll
		);

		Rotation totalRotation = Rotation.From( finalAngles );
		var driverSeat = Seats?.Find( s => s.IsValid() && s.IsDriver );
		var eyeGo = driverSeat?.EyePosition;
		Vector3 basePos;
		if ( VehicleFix3rdView.Enabled && !controller.ThirdPerson )
			basePos = eyeGo.IsValid() ? eyeGo.WorldPosition : controller.EyePosition;
		else if ( VehicleFix3rdView.Enabled )
			basePos = WorldPosition + WorldRotation.Up * CameraOffset.z;
		else
			basePos = eyeGo.IsValid() ? eyeGo.WorldPosition : WorldPosition + WorldRotation.Up * CameraOffset.z;
		var pos = basePos +
		  totalRotation.Right * shakeOffset.y +
		  totalRotation.Up * shakeOffset.z;

		controller.EyeAngles = controller.WorldTransform.RotationToLocal( totalRotation );
		Scene.Camera.FieldOfView = currentFOV;
		return new( pos, totalRotation );
	}


	private float punchPitch;
	private float punchYaw;
	private float punchRoll;
	private float punchVelPitch;
	private float punchVelYaw;
	private float punchVelRoll;

	public void ViewPunch( float pitch, float yaw, float roll = 0f )
	{

		// РџСЂРёРјРµРЅСЏРµРј С‚РѕР»СЊРєРѕ РµСЃР»Рё РЅРѕРІС‹Р№ РёРјРїСѓР»СЊСЃ СЃРёР»СЊРЅРµРµ С‚РµРєСѓС‰РµРіРѕ
		if ( MathF.Abs( pitch ) < MathF.Abs( punchVelPitch ) ) return;

		punchVelPitch = pitch;
		punchVelYaw = yaw;
		punchVelRoll = roll;

		// РЎР±СЂР°СЃС‹РІР°РµРј С‚РµРєСѓС‰РёР№ СѓРіРѕР» С‚СЂСЏСЃРєРё
		punchPitch = 0;
		punchYaw = 0;
		punchRoll = 0;
	}



	private float currentFOV = 80f;
	private void DoEffects( float dt, float speed )
	{

		// РћР±РЅРѕРІР»СЏРµРј ViewPunch
		punchPitch = ExpDecay( punchPitch, 0, 6, dt / 10 ) + punchVelPitch;
		punchYaw = ExpDecay( punchYaw, 0, 6, dt / 10 ) + punchVelYaw;
		punchRoll = ExpDecay( punchRoll, 0, 6, dt / 10 ) + punchVelRoll;

		// Р—Р°С‚СѓС…Р°РЅРёРµ СЃРєРѕСЂРѕСЃС‚Рё С‚СЂСЏСЃРєРё
		float decay = 10;
		punchVelPitch = ExpDecay( punchVelPitch, 0, decay, dt );
		punchVelYaw = ExpDecay( punchVelYaw, 0, decay, dt );
		punchVelRoll = ExpDecay( punchVelRoll, 0, decay, dt );

		speed -= 400;
		float targetFOV = 70 + Math.Clamp( speed * 0.01f, 0, 10 );

		currentFOV = ExpDecay( currentFOV, targetFOV, 2, dt );

		float mult = Math.Clamp( speed * 0.0005f, 0, 1 ) * shakeStrength * (VehicleFix3rdView.Enabled ? 0f : 1f);

		shakeOffset.y = MathF.Cos( Time.Now * 1.5f ) * 4 * mult;
		shakeOffset.z = (MathF.Cos( Time.Now * 2 ) * 1.8f +
					   MathF.Cos( Time.Now * 30 ) * 0.4f) * mult;
	}

	private static float AngleDifference( float a, float b )
	{
		return ((((b - a) % 360) + 540) % 360) - 180;
	}

	private static float LerpAngleShortest( float a, float b, float t )
	{
		return a + AngleDifference( a, b ) * t;
	}

	/// <summary>
	/// РџСЂРё РѕС€РёР±РєРµ &lt; smallAngleDegrees вЂ” РјРµРґР»РµРЅРЅС‹Р№ РґРѕРіРѕРЅ, РёРЅР°С‡Рµ Р±С‹СЃС‚СЂС‹Р№. РЎС‹СЂС‹Рµ С†РµР»Рё Р·Р°СЂР°РЅРµРµ СЃРіР»Р°Р¶РµРЅС‹ (СЂР°Р·РІРѕСЂРѕС‚/Р·Р°РґРЅРёР№ С…РѕРґ Р±РµР· СЂС‹РІРєР°).
	/// </summary>
	private static float UpdateFix3rdAngleFollow(
		float current,
		float target,
		float fastDecay,
		float slowDecay,
		float smallAngleDegrees,
		float dt )
	{
		float diff = AngleDifference( current, target );
		float absDiff = Math.Abs( diff );

		if ( absDiff >= smallAngleDegrees )
			return ExpDecayAngle( current, target, fastDecay, dt );

		return ExpDecayAngle( current, target, slowDecay, dt );
	}

	private static float ExpDecay( float a, float b, float decay, float dt )
	{
		return b + (a - b) * MathF.Exp( -decay * dt );
	}

	private static float ExpDecayAngle( float a, float b, float decay, float dt )
	{
		return ExpDecay( a, a + AngleDifference( a, b ), decay, dt );
	}
}
