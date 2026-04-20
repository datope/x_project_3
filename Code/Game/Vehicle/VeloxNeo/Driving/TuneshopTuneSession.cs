using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace VeloxNeo.Driving;

/// <summary>
/// Р РµР¶РёРј С‚СЋРЅ-С€РѕРїР° РёР· Р·РѕРЅС‹: С‚СЋРЅ-HUD, РѕСЂР±РёС‚Р°Р»СЊРЅР°СЏ РєР°РјРµСЂР°, РјС‹С€СЊ РґР»СЏ UI. РџР°СЂР°РјРµС‚СЂС‹ РѕСЂР±РёС‚С‹ вЂ” СЃС‚Р°С‚РёС‡РµСЃРєРёРµ СЃРІРѕР№СЃС‚РІР° РЅРёР¶Рµ (Р·РѕРЅР° РјРѕР¶РµС‚ РїРѕРґСЃС‚СЂР°РёРІР°С‚СЊ СЂР°РґРёСѓСЃ/РІС‹СЃРѕС‚Сѓ).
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

		// РџРѕ СѓРјРѕР»С‡Р°РЅРёСЋ С‡Р°С‰Рµ yaw+30В° (С‚Р°С‡РєР° РІРёР·СѓР°Р»СЊРЅРѕ СЃРїСЂР°РІР°, С‚СЋРЅ-HUD СЃР»РµРІР°). Р’РµС‚РєСѓ yawв€’30В° Р±РµСЂС‘Рј С‚РѕР»СЊРєРѕ РµСЃР»Рё
		// СЃРїСЂР°РІР° РѕС‚ РјР°С€РёРЅС‹ Р·Р°РјРµС‚РЅРѕ Р±РѕР»СЊС€Рµ РІРѕР·РґСѓС…Р°, С‡РµРј СЃР»РµРІР° (СЃ Р·Р°РїР°СЃРѕРј OrbitSideBiasWorldUnits).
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
	}

	public static bool ShouldBlockChassisInput( VeloxNeoBase chassis )
	{
		if ( !IsActive || ActiveVehicle is not { IsValid: true } || chassis is null || !chassis.IsValid() )
			return false;

		return chassis == ActiveVehicle.Controller;
	}

	/// <summary>
	/// РљР°Р¶РґС‹Р№ РєР°РґСЂ РІС‹СЃС‚Р°РІР»СЏРµС‚ <see cref="Sandbox.UI.VehicleMusicPanel"/>: РІ С‚СЋРЅС€РѕРїРµ РїСЂРё СЂР°СЃРєСЂС‹С‚РѕРј РїР»РµРµСЂРµ (M)
	/// РєРѕР»РµСЃРѕ РёРґС‘С‚ РЅР° РіСЂРѕРјРєРѕСЃС‚СЊ вЂ” РѕСЂР±РёС‚Р° РЅРµ РґРѕР»Р¶РЅР° Р·СѓРјРёС‚СЊСЃСЏ С‚РµРј Р¶Рµ СЃРєСЂРѕР»Р»РѕРј.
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
