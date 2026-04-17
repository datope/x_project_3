using System.Collections.Generic;
using System.Linq;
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
/// <item><c>tuneshop_orbit_side_bias</c> — юниты к дистанции луча влево: чем больше, тем чаще ракурс «тачка справа» (HUD слева), пока справа от машины не сильно больше воздуха.</item>
/// </list>
/// </remarks>
public static class TuneshopTuneSession
{
	public static bool IsActive { get; private set; }
	public static Lada2108Vehicle ActiveVehicle { get; private set; }
	public static TimeSince TimeSinceOpened { get; private set; }

	private static float _orbitYawDeg;
	private static GameObject _hiddenMapObjects;

	[ConVar( "tuneshop_orbit_yaw", Help = "Тюн-режим: скорость вращения камеры вокруг машины по горизонтали (°/с)." )]
	public static float OrbitYawDegPerSec { get; set; } = 12f;

	[ConVar( "tuneshop_orbit_radius", Help = "Тюн-режим: дистанция камеры от центра машины по горизонтали (world units)." )]
	public static float OrbitRadius { get; set; } = 600f;

	[ConVar( "tuneshop_orbit_camera_height", Help = "Тюн-режим: высота центра орбиты камеры (Z, world units)." )]
	public static float OrbitCameraHeight { get; set; } = 96f;

	[ConVar( "tuneshop_orbit_look_height", Help = "Тюн-режим: высота точки прицеливания камеры над машиной (Z)." )]
	public static float OrbitLookHeight { get; set; } = 48f;

	[ConVar( "tuneshop_orbit_side_bias", Help = "Тюн-режим: сдвиг порога лучей влево/вправо (world units). Больше — чаще ракурс с тачкой справа в кадре (HUD слева), пока справа от машины не заметно больше места." )]
	public static float OrbitSideBiasWorldUnits { get; set; } = 120f;

	public static void Begin( Lada2108Vehicle vehicle )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( IsActive )
			return;

		ActiveVehicle = vehicle;
		IsActive = true;

		var origin = vehicle.WorldPosition;
		var trRight = vehicle.Scene.Trace.Ray( origin, origin + vehicle.WorldRotation.Right * 400f )
			.IgnoreGameObjectHierarchy( vehicle.GameObject.Root )
			.Run();
		var trLeft = vehicle.Scene.Trace.Ray( origin, origin + vehicle.WorldRotation.Left * 400f )
			.IgnoreGameObjectHierarchy( vehicle.GameObject.Root )
			.Run();

		// По умолчанию чаще yaw+30° (тачка визуально справа, тюн-HUD слева). Ветку yaw−30° берём только если
		// справа от машины заметно больше воздуха, чем слева (с запасом OrbitSideBiasWorldUnits).
		if ( trRight.Distance > trLeft.Distance + OrbitSideBiasWorldUnits )
			_orbitYawDeg = vehicle.WorldRotation.Angles().yaw + 30f;
		else
			_orbitYawDeg = vehicle.WorldRotation.Angles().yaw - 30f;

		TimeSinceOpened = 0f;
		_hiddenMapObjects = vehicle.Scene.GetAllObjects( true ).FirstOrDefault( x => x.Name == "MapObjects" );
		if ( _hiddenMapObjects.IsValid() )
		{
			_hiddenMapObjects.Enabled = false;
		}

		Lada2108DriveTuneHud.TuneHud = 1;
		Lada2108DriveTuneHud.TuneHudTab = 0;
	}

	public static void End()
	{
		if ( !IsActive )
			return;

		if ( _hiddenMapObjects.IsValid() )
		{
			_hiddenMapObjects.Enabled = true;
			_hiddenMapObjects = null;
		}

		IsActive = false;
		ActiveVehicle = null;
	}

	public static bool ShouldBlockChassisInput( Lada2108Base chassis )
	{
		if ( !IsActive || ActiveVehicle is not { IsValid: true } || chassis is null || !chassis.IsValid() )
			return false;

		return chassis == ActiveVehicle.Controller;
	}

	/// <summary>
	/// Каждый кадр выставляет <see cref="Sandbox.UI.VehicleMusicPanel"/>: в тюншопе при раскрытом плеере (M)
	/// колесо идёт на громкость — орбита не должна зумиться тем же скроллом.
	/// </summary>
	public static bool OrbitDefersMouseWheelToMusicVolume { get; private set; }

	public static void SetOrbitMouseWheelDeferToMusicVolume( bool defer )
	{
		OrbitDefersMouseWheelToMusicVolume = defer;
	}

	public static bool TryGetOrbitCamera( Lada2108Vehicle vehicle, PlayerController controller, out Transform tx )
	{
		tx = default;

		if ( !IsActive || ActiveVehicle != vehicle || vehicle is not { IsValid: true } )
			return false;

		if ( controller.IsProxy )
			return false;

		var scroll = Input.MouseWheel.y;
		if ( OrbitDefersMouseWheelToMusicVolume )
			scroll = 0f;
		if ( scroll != 0 )
		{
			OrbitRadius = Math.Clamp( OrbitRadius - scroll * 20f, 50f, 500f );
		}

		if ( Input.Down( "attack1" ) || Input.Down( "attack2" ) )
		{
			_orbitYawDeg -= Mouse.Delta.x * 0.4f;
			OrbitCameraHeight += Mouse.Delta.y * 0.4f;
			OrbitCameraHeight = Math.Clamp( OrbitCameraHeight, 10f, 400f );
		}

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
