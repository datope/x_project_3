using Sandbox;
using System;
using System.Collections.Generic;

namespace VeloxNeo;

public partial class VeloxNeoChassis
{

	private class DownforcePoint
	{
		[KeyProperty] public float MaxForce { get; set; }
		[KeyProperty] public Vector3 Position { get; set; }
	}
	public const float RHO = 1.225f;
	[Property, Feature( "Aerodinamics" )] public Vector3 Dimensions = VeloxNeoTune.Aero.Dimensions;
	[Property, Feature( "Aerodinamics" )] public float FrontalCd { get; set; } = VeloxNeoTune.Aero.FrontalCd;
	[Property, Feature( "Aerodinamics" )] public float SideCd { get; set; } = VeloxNeoTune.Aero.SideCd;
	[Property, Feature( "Aerodinamics" )] public float MaxDownforceSpeed { get; set; } = VeloxNeoTune.Aero.MaxDownforceSpeed;
	/// <summary>РЎРј. <see cref="VeloxNeoTune.Aero.LongitudinalDragScale"/>; РјРѕР¶РЅРѕ РєСЂСѓС‚РёС‚СЊ РЅР° РїСЂРµС„Р°Р±Рµ Р±РµР· РїСЂР°РІРєРё С‚СЋРЅР°.</summary>
	[Property, Feature( "Aerodinamics" )] public float LongitudinalDragScale { get; set; } = VeloxNeoTune.Aero.LongitudinalDragScale;
	[Property, Feature( "Aerodinamics" )] private List<DownforcePoint> DownforcePoints { get; set; } = [];

	private float _forwardSpeed;
	private float _frontalArea;

	private float _sideArea;
	private float _sideSpeed;
	private float lateralDragForce;
	private float longitudinalDragForce;

	private void SimulateAerodinamics( float dt )
	{
		if ( TotalSpeed < 1f )
		{
			longitudinalDragForce = 0;
			lateralDragForce = 0;
			return;
		}

		_frontalArea = Dimensions.x * Dimensions.z * 0.85f;
		_sideArea = Dimensions.y * Dimensions.z * 0.8f;
		_forwardSpeed = LocalVelocity.x.InchToMeter();
		_sideSpeed = LocalVelocity.y.InchToMeter() / 2;
		longitudinalDragForce = 0.7f * RHO * _frontalArea * FrontalCd * (_forwardSpeed * _forwardSpeed) * (_forwardSpeed > 0 ? -1f : 1f) * LongitudinalDragScale;
		lateralDragForce = 2 * RHO * _sideArea * SideCd * (_sideSpeed * _sideSpeed) * (_sideSpeed > 0 ? -1f : 1f);
		var force = new Vector3( longitudinalDragForce.MeterToInch(), lateralDragForce.MeterToInch(), 0 ).RotateAround( Vector3.Zero, WorldRotation );
		Body.ApplyForce( force );
		//DebugOverlay.Normal( WorldPosition, force );

		float speedPercent = TotalSpeed / MaxDownforceSpeed;
		float forceCoeff = 1f - (1f - MathF.Pow( speedPercent, 2f ));

		foreach ( DownforcePoint dp in DownforcePoints )
			Body.ApplyForceAt( Transform.World.PointToWorld( dp.Position ), forceCoeff.MeterToInch() * dp.MaxForce.MeterToInch() * -WorldRotation.Up );
	}

	//protected override void DrawGizmos()
	//{
	//	Gizmo.Draw.LineBBox( new BBox( -Dimensions / 2 * 39.37f, Dimensions / 2 * 39.37f ) );
	//}
}
