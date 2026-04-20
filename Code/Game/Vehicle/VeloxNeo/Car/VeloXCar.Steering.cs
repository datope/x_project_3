using System;
using VeloxNeo.Utils;

namespace VeloxNeo;

public partial class VeloxNeoChassis
{
	public static float ExpDecay( float a, float b, float decay, float dt ) => b + (a - b) * MathF.Exp( -decay * dt );
	[Property, Feature( "Steer" )] public float MaxSteerAngle { get; set; } = VeloxNeoTune.Steering.MaxSteerAngleDeg;
	[Property, Feature( "Steer" )] public float SteerAngleOffset { get; set; }
	[Property, Feature( "Steer" )] public float Caster { get; set; } = VeloxNeoTune.Steering.CasterDeg;

	[ConVar( "steer_return_speed" )]
	[Property] public static float SteerReturnSpeed { get; set; } = 6f;

	[ConVar( "steer_speed" )]
	public static float SteerInputResponse { get; set; } = 3f;


	[ConVar( "assist_mult" )]
	public static float MaxSteerAngleMultiplier { get; set; } = 1f;
	public int CarDirection { get { return ForwardSpeed < 1 ? 0 : (VelocityAngle < 90 && VelocityAngle > -90 ? 1 : -1); } }
	public float VelocityAngle { get; private set; }


	private float currentSteerAngle;
	private void UpdateSteering( float dt )
	{
		var maxsteer = SteerAngleOffset + MaxSteerAngle;
		float targetSteerAngle = SteeringAngle * maxsteer;

		if ( !Input.Down( "Jump" ) )
			targetSteerAngle *= Math.Clamp( 1 - Math.Clamp( TotalSpeed / 3000, 0f, 0.85f ), -1, 1 );

		VelocityAngle = -Body.Velocity.SignedAngle( WorldRotation.Forward, WorldRotation.Up );

		float targetAngle = 0;

		if ( CarDirection > 0 && IsOnGround )
			targetAngle = VelocityAngle * MaxSteerAngleMultiplier * Math.Min( 1, TotalSpeed / 150 );

		float lerpSpeed = Math.Abs( SteeringAngle ) < 0.1f ? SteerReturnSpeed * 2 : SteerInputResponse * 2;

		currentSteerAngle = ExpDecay( currentSteerAngle, targetSteerAngle, lerpSpeed, Time.Delta );
		SteerAngle = new( 0, Math.Clamp( currentSteerAngle + targetAngle, -maxsteer, maxsteer ), 0 );

		// Р‘РµР· Р·Р°Р¶РёРіР°РЅРёСЏ РЅРµС‚ РјРѕРјРµРЅС‚Р° СЃ РјРѕС‚РѕСЂР° РЅР° РєРѕР»С‘СЃР° вЂ” РїРѕРґРІРµСЃРєР° Рё С€СѓРј СЃРєРѕСЂРѕСЃС‚Рё РєСЂСѓС‚СЏС‚ SteerAngle/LastLength РІ РїРµС‚Р»СЋ
		// (В«СЂСѓР»СЊ РґС‘СЂРіР°РµС‚СЃСЏВ» РЅР° РїСѓСЃС‚РѕР№ РјР°С€РёРЅРµ). РќР° СЃС‚РѕСЏРЅРєРµ Р¶С‘СЃС‚РєРѕ РѕР±РЅСѓР»СЏРµРј.
		if ( !EngineIgnition && TotalSpeed < 300f )
		{
			currentSteerAngle = 0f;
			SteerAngle = default;
		}
	}
}
