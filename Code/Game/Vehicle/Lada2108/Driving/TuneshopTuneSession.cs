using Sandbox;
using Sandbox.UI;

namespace Lada2108.Driving;

/// <summary>
/// Режим тюн-шопа из зоны: HUD как <c>lada2108_tune_hud 1</c>, блок ввода шасси, орбитальная камера, мышь для UI.
/// </summary>
/// <remarks>
/// Орбита (не вкладки тюна в HUD) — в консоли:
/// <list type="bullet">
/// <item><c>tuneshop_orbit_yaw</c> — скорость вращения камеры вокруг машины (°/с).</item>
/// <item><c>tuneshop_orbit_radius</c> — дистанция камеры от оси машины по горизонтали (world units).</item>
/// <item><c>tuneshop_orbit_camera_height</c> — высота точки, на которой строится круг орбиты (вверх от позиции машины).</item>
/// <item><c>tuneshop_orbit_look_height</c> — высота точки, куда смотрит камера (обычно центр кузова/чуть выше).</item>
/// </list>
/// </remarks>
public static class TuneshopTuneSession
{
	public static bool IsActive { get; private set; }
	public static Lada2108Vehicle ActiveVehicle { get; private set; }

	private static float _orbitYawDeg;

	[ConVar( "tuneshop_orbit_yaw", Help = "Тюн-режим: скорость вращения камеры вокруг машины по горизонтали (°/с)." )]
	public static float OrbitYawDegPerSec { get; set; } = 12f;

	[ConVar( "tuneshop_orbit_radius", Help = "Тюн-режим: дистанция камеры от центра машины по горизонтали (world units)." )]
	public static float OrbitRadius { get; set; } = 600f;

	[ConVar( "tuneshop_orbit_camera_height", Help = "Тюн-режим: высота центра орбиты камеры (Z, world units)." )]
	public static float OrbitCameraHeight { get; set; } = 96f;

	[ConVar( "tuneshop_orbit_look_height", Help = "Тюн-режим: высота точки прицеливания камеры над машиной (Z)." )]
	public static float OrbitLookHeight { get; set; } = 48f;

	public static void Begin( Lada2108Vehicle vehicle )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( IsActive )
			return;

		ActiveVehicle = vehicle;
		IsActive = true;
		_orbitYawDeg = 0f;

		Lada2108DriveTuneHud.TuneHud = 1;
		Lada2108DriveTuneHud.TuneHudTab = 0;
	}

	public static void End()
	{
		if ( !IsActive )
			return;

		IsActive = false;
		ActiveVehicle = null;
	}

	public static bool ShouldBlockChassisInput( Lada2108Base chassis )
	{
		if ( !IsActive || ActiveVehicle is not { IsValid: true } || chassis is null || !chassis.IsValid() )
			return false;

		return chassis == ActiveVehicle.Controller;
	}

	public static bool TryGetOrbitCamera( Lada2108Vehicle vehicle, PlayerController controller, out Transform tx )
	{
		tx = default;

		if ( !IsActive || ActiveVehicle != vehicle || vehicle is not { IsValid: true } )
			return false;

		if ( controller.IsProxy )
			return false;

		_orbitYawDeg += OrbitYawDegPerSec * Time.Delta;
		_orbitYawDeg %= 360f;

		var origin = vehicle.WorldPosition;
		var rad = _orbitYawDeg * (MathF.PI / 180f);
		var c = origin + Vector3.Up * OrbitCameraHeight;
		var camPos = c + new Vector3( MathF.Cos( rad ) * OrbitRadius, MathF.Sin( rad ) * OrbitRadius, 0f );
		var lookAt = origin + Vector3.Up * OrbitLookHeight;
		var forward = (lookAt - camPos).Normal;
		if ( forward.LengthSquared < 0.001f )
			forward = Vector3.Forward;

		var rot = Rotation.LookAt( forward, Vector3.Up );
		tx = new Transform( camPos, rot );
		return true;
	}
}
