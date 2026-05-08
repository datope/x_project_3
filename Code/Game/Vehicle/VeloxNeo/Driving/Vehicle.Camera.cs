using System;
using Sandbox.Driving;
using Sandbox.Rendering;
using VeloxNeo.Vehicles.Kamaz;

namespace VeloxNeo.Driving;

public partial class VeloxNeoVehicle : Component.ICollisionListener
{
	/// <summary> Добавка к FOV из префов при стоянке (0 км/ч), обычная и фиксед-камера. </summary>
	private const float DrivingFovIdleAddDeg = 9f;

	/// <summary> Км/ч по <see cref="VeloxNeo.VeloxNeoBase.TotalSpeed"/> как в звуке (<c>InchToMeter * 3.6</c>). </summary>
	private const float FovLaunchKmh = 100f;

	/// <summary> Максимум градусов к FOV от скорости в диапазоне 0…100 км/ч (линейно). </summary>
	private const float FovFirst100KmhExtraMaxDeg = 29f;

	/// <summary> Конец «хвоста» (км/ч): линейно от сотни до этой суммарной добавки от скорости. </summary>
	private const float FovTailEndKmh = 400f;

	private const float FovSpeedExtraTotalAt600KmhDeg = 60f;

	/// <summary> Сколько секунд «сырой» целевой FOV ниже удерживаемого — не уменьшаем (апшифт / рывок курса). </summary>
	private const float FovReleaseHoldSeconds = 1f;

	/// <summary> После паузы — насколько быстро догоняем вниз к актуальному target. </summary>
	private const float FovReleaseAfterHoldDecay = 3.5f;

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
		// Сбрасываем таймер тряски
		timeSinceCollision = 0;
		currentShakeIntensity = force;

		// Вычисляем интенсивность ViewPunch на основе силы и направления
		float pitchForce = CalculatePitchForce( force, localDirection, contactPoint );

		ViewPunch( pitchForce, 0, 0 );
	}

	private float CalculatePitchForce( float force, Vector3 localDirection, Vector3 contactPoint )
	{
		// Удар спереди/сзади вызывает кивание камеры
		float frontBackInfluence = Math.Abs( localDirection.x );

		// Удар снизу/сверху также влияет на pitch
		float verticalInfluence = Math.Abs( localDirection.z ) * 0.5f;

		// Определяем направление (вперед/назад)
		float direction = Math.Sign( localDirection.x ) * -1; // Инвертируем для естественного эффекта

		return force * (frontBackInfluence + verticalInfluence) * direction * 2f;
	}


	protected virtual Transform CameraUpdate( PlayerController controller )
	{
		if ( TuneshopTuneSession.TryGetOrbitCamera( this, controller, out var orbitTx ) )
			return orbitTx;

		UpdateCameraAngles( controller );

		float speed = Controller.Velocity.Length;
		DoEffects( Time.Delta, speed, controller );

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
		var currentSeat = Seats?.Find( s => s.IsValid() && s.GetOccupant() == controller );
		var eyeGo = currentSeat?.EyePosition;
		Vector3 basePos;
		if ( VehicleFix3rdView.Enabled && !controller.ThirdPerson )
			basePos = eyeGo.IsValid() ? eyeGo.WorldPosition : controller.EyePosition;
		else if ( VehicleFix3rdView.Enabled )
			basePos = WorldPosition + WorldRotation.Up * CameraOffset.z;
		else
			basePos = eyeGo.IsValid() ? eyeGo.WorldPosition : WorldPosition + WorldRotation.Up * CameraOffset.z;

		float kamazChaseBack = 0f;
		if ( string.Equals( VehicleCloudId.Resolve( GameObject ), KamazTune.VehicleId, StringComparison.OrdinalIgnoreCase ) )
		{
			var thirdPersonDrivingView = !( VehicleFix3rdView.Enabled && !controller.ThirdPerson );
			if ( thirdPersonDrivingView )
			{
				var fix3rdThirdPerson = VehicleFix3rdView.Enabled && controller.ThirdPerson;
				kamazChaseBack = fix3rdThirdPerson
					? KamazTune.ThirdPersonChaseBackAlongLookUnitsFix3rd
					: KamazTune.ThirdPersonChaseBackAlongLookUnits;
			}
		}

		var pos = basePos
			- totalRotation.Forward * kamazChaseBack
			+ totalRotation.Right * shakeOffset.y
			+ totalRotation.Up * shakeOffset.z;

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

		// Применяем только если новый импульс сильнее текущего
		if ( MathF.Abs( pitch ) < MathF.Abs( punchVelPitch ) ) return;

		punchVelPitch = pitch;
		punchVelYaw = yaw;
		punchVelRoll = roll;

		// Сбрасываем текущий угол тряски
		punchPitch = 0;
		punchYaw = 0;
		punchRoll = 0;
	}



	private float currentFOV;
	private PlayerController _fovAccelDriver;
	private float _fovSpeedExtraSmoothed;
	private float _fovReleaseHoldValue;
	private float _fovReleaseBelowTimer;
	private bool _fovReleaseHoldNeedInit;

	private void DoEffects( float dt, float speed, PlayerController controller )
	{
		float dtSafe = Math.Clamp( dt, 0.0001f, 0.05f );

		// Локально: не зависит от порядка partial и избегает «нет в контексте», если файл расколот/продублирован.
		static float SpeedFovExtraFromKmh( float sk )
		{
			sk = Math.Max( 0f, sk );
			// 0…100 км/ч: линейно 0 → FovFirst100KmhExtraMaxDeg
			if ( sk <= FovLaunchKmh )
				return ( sk / FovLaunchKmh ) * FovFirst100KmhExtraMaxDeg;
			// 100…FovTailEndKmh: линейно до FovSpeedExtraTotalAt600KmhDeg суммарно от скорости; выше — плато
			const float tailSpanKmh = FovTailEndKmh - FovLaunchKmh;
			float t = Math.Clamp( ( sk - FovLaunchKmh ) / tailSpanKmh, 0f, 1f );
			return FovFirst100KmhExtraMaxDeg +
			       t * ( FovSpeedExtraTotalAt600KmhDeg - FovFirst100KmhExtraMaxDeg );
		}

		// Обновляем ViewPunch
		punchPitch = ExpDecay( punchPitch, 0, 6, dt / 10 ) + punchVelPitch;
		punchYaw = ExpDecay( punchYaw, 0, 6, dt / 10 ) + punchVelYaw;
		punchRoll = ExpDecay( punchRoll, 0, 6, dt / 10 ) + punchVelRoll;

		// Затухание скорости тряски
		float decay = 10;
		punchVelPitch = ExpDecay( punchVelPitch, 0, decay, dt );
		punchVelYaw = ExpDecay( punchVelYaw, 0, decay, dt );
		punchVelRoll = ExpDecay( punchVelRoll, 0, decay, dt );

		float baseFov = Screen.CreateVerticalFieldOfView( Preferences.FieldOfView, 9.0f / 16.0f ) + DrivingFovIdleAddDeg;
		float speedKmh = Controller.TotalSpeed.InchToMeter() * 3.6f;

		if ( _fovAccelDriver != controller )
		{
			_fovAccelDriver = controller;
			currentFOV = baseFov;
			_fovSpeedExtraSmoothed = SpeedFovExtraFromKmh( speedKmh );
			_fovReleaseHoldNeedInit = true;
			_fovReleaseBelowTimer = 0f;
		}

		float fovScale = GamePreferences.FovSpeedExtra / FovSpeedExtraTotalAt600KmhDeg;
		float speedTargetDeg = SpeedFovExtraFromKmh( speedKmh ) * fovScale;
		_fovSpeedExtraSmoothed = ExpDecay( _fovSpeedExtraSmoothed, speedTargetDeg, 4.2f, dtSafe );

		float targetFov = baseFov + _fovSpeedExtraSmoothed;
		float maxExtra = GamePreferences.FovSpeedExtra;
		targetFov = Math.Min( targetFov, baseFov + maxExtra );

		if ( _fovReleaseHoldNeedInit )
		{
			_fovReleaseHoldValue = targetFov;
			_fovReleaseBelowTimer = 0f;
			_fovReleaseHoldNeedInit = false;
		}
		else if ( targetFov >= _fovReleaseHoldValue )
		{
			_fovReleaseHoldValue = targetFov;
			_fovReleaseBelowTimer = 0f;
		}
		else
		{
			_fovReleaseBelowTimer += dtSafe;
			if ( _fovReleaseBelowTimer >= FovReleaseHoldSeconds )
				_fovReleaseHoldValue = ExpDecay( _fovReleaseHoldValue, targetFov, FovReleaseAfterHoldDecay, dtSafe );
		}

		currentFOV = ExpDecay( currentFOV, _fovReleaseHoldValue, 4f, dtSafe );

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
	/// При ошибке &lt; smallAngleDegrees — медленный догон, иначе быстрый. Сырые цели заранее сглажены (разворот/задний ход без рывка).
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
