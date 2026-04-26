using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace VeloxNeo.Driving;

/// <summary>
/// Режим тюн-шопа из зоны: тюн-HUD, орбитальная камера, мышь для UI. Параметры орбиты — статические свойства ниже (зона может подстраивать радиус/высоту).
/// </summary>
public static class TuneshopTuneSession
{
	public static bool IsActive { get; private set; }
	public static VeloxNeoVehicle ActiveVehicle { get; private set; }
	public static TimeSince TimeSinceOpened { get; private set; }

	private static float _orbitYawDeg;

	public static float OrbitYawDegPerSec { get; set; } = 12f;

	public static float OrbitRadius { get; set; } = 600f;

	public static float OrbitCameraHeight { get; set; } = 96f;

	public static float OrbitLookHeight { get; set; } = 48f;

	public static float OrbitSideBiasWorldUnits { get; set; } = 120f;

	public static void Begin( VeloxNeoVehicle vehicle )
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

		var cam = vehicle.Scene?.Camera ?? Game.ActiveScene?.Camera;
		if ( cam.IsValid() )
		{
			cam.RenderExcludeTags.Add( "mapobject" );
		}

		VeloxNeoDriveTuneHud.TuneHud = 1;
		VeloxNeoDriveTuneHud.TuneHudTab = 0;
		OnboardingFlow.NotifyTuneshopOpened();
	}

	public static void End()
	{
		if ( !IsActive )
			return;

		var cam = ActiveVehicle?.Scene?.Camera ?? Game.ActiveScene?.Camera;
		if ( cam.IsValid() )
		{
			cam.RenderExcludeTags.Remove( "mapobject" );
		}

		IsActive = false;
		ActiveVehicle = null;
		OnboardingFlow.NotifyTuneshopClosedAfterOpen();
	}

	public static bool ShouldBlockChassisInput( VeloxNeoBase chassis )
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

	public static bool TryGetOrbitCamera( VeloxNeoVehicle vehicle, PlayerController controller, out Transform tx )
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
