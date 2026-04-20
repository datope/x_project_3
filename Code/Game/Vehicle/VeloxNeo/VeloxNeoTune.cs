using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace VeloxNeo;

/// <summary>
/// Р’СЃРµ РѕСЃРЅРѕРІРЅС‹Рµ С†РёС„СЂС‹ РґР»СЏ Р›Р°РґС‹ РІ РѕРґРЅРѕРј РјРµСЃС‚Рµ. (Р•СЃР»Рё РІ РїСЂРµС„Р°Р±Рµ СѓР¶Рµ РІС‹СЃС‚Р°РІР»РµРЅС‹ СЃРІРѕРё Р·РЅР°С‡РµРЅРёСЏ РІ РёРЅСЃРїРµРєС‚РѕСЂРµ вЂ” РѕРЅРё РІР°Р¶РЅРµРµ, РїРѕРєР° РёС… РЅРµ СЃР±СЂРѕСЃРёС€СЊ.)
/// </summary>
public static class VeloxNeoTune
{
	// ========== РљРЈР—РћР’: РІРµСЃ РјР°С€РёРЅС‹ Рё РєР°Рє РѕРЅР° РІРµРґС‘С‚ СЃРµР±СЏ РїСЂРё РІСЂР°С‰РµРЅРёРё ==========
	public static class Chassis
	{
		/// <summary>РњР°СЃСЃР° РєСѓР·РѕРІР° (РєРі). РљР°Рє <c>VeloXBase</c> РІ <c>cars</c> (2114): 900.</summary>
		public const float MassKg = 900f;
		/// <summary>РСЃРєСѓСЃСЃС‚РІРµРЅРЅРѕРµ В«Р·Р°РјРµРґР»РµРЅРёРµВ» РІСЂР°С‰РµРЅРёСЏ РєСѓР·РѕРІР°. (РњР°С€РёРЅР° РјРµРЅСЊС€Рµ РґС‘СЂРіР°РµС‚СЃСЏ Рё РєСЂСѓС‚РёС‚СЃСЏ РєР°Рє СЋР»Р°; СЌС‚Рѕ РЅРµ РІРµС‚РµСЂ Рё РЅРµ С€РёРЅС‹, Р° РїРѕРґРєСЂСѓС‚РєР° СЃС‚Р°Р±РёР»СЊРЅРѕСЃС‚Рё.)</summary>
		public static readonly Vector3 AngularDrag = new( -0.1f, -0.1f, -3 );
		/// <summary>
		/// РўРµРЅР·РѕСЂ РёРЅРµСЂС†РёРё РєСѓР·РѕРІР° вЂ” С‚СЂРё С‡РёСЃР»Р° В«РЅР°СЃРєРѕР»СЊРєРѕ С‚СЂСѓРґРЅРѕ РєСЂСѓС‚РёС‚СЊ РјР°С€РёРЅСѓВ» РІРѕРєСЂСѓРі С‚СЂС‘С… РѕСЃРµР№.
		/// (РџСЂРѕСЃС‚С‹РјРё СЃР»РѕРІР°РјРё: РЅРµ РјР°СЃСЃР°, Р° В«СѓРїСЂСЏРјСЃС‚РІРѕ РїСЂРё РєСЂРµРЅРµ, РєРёРІРєРµ Рё СЂР°Р·РІРѕСЂРѕС‚РµВ».
		/// Р‘РѕР»СЊС€РѕРµ С‡РёСЃР»Рѕ = РјР°С€РёРЅСѓ СЃР»РѕР¶РЅРµРµ СЂР°СЃРєР°С‡Р°С‚СЊ/РїРµСЂРµРІРµСЂРЅСѓС‚СЊ СЌС‚РёРј СЃРїРѕСЃРѕР±РѕРј РІСЂР°С‰РµРЅРёСЏ.
		/// Р—РґРµСЃСЊ СЌС‚Рѕ СЃС‚Р°СЂС‚РѕРІР°СЏ РЅР°СЃС‚СЂРѕР№РєР° С‚РµР»Р° РІ OnStart.)
		/// </summary>
		public static readonly Vector3 BodyInertiaTensor = new( 800000, 6000000, 4000000 );
		/// <summary>РќР°СЃРєРѕР»СЊРєРѕ СЃРєРѕР»СЊР·РёС‚ РєРѕСЂРїСѓСЃ РїРѕ Р·РµРјР»Рµ, РµСЃР»Рё РѕРЅ РєР°СЃР°РµС‚СЃСЏ. (РќРµ С€РёРЅС‹ вЂ” РёРјРµРЅРЅРѕ РєСѓР·РѕРІ/Р±Р°РјРїРµСЂ.)</summary>
		public const float ColliderFriction = 0.3f;
	}

	// ========== РўРћР РњРћР—Рђ: РЅР°СЃРєРѕР»СЊРєРѕ СЃРёР»СЊРЅРѕ РєРѕР»РѕРґРєРё Р¶РјСѓС‚ РєРѕР»С‘СЃР° ==========
	public static class Brakes
	{
		/// <summary>РЎРёР»Р° С‚РѕСЂРјРѕР·Р° РЅР° РїРµСЂРµРґРЅРёРµ РєРѕР»С‘СЃР°. (Р‘РѕР»СЊС€Рµ вЂ” СЂРµР·С‡Рµ С‚РѕСЂРјРѕР·РёС‚ РїРµСЂРµРґ.)</summary>
		public const float BrakeForce = 4500f;
		/// <summary>РЎРёР»Р° СЂСѓС‡РЅРёРєР° РЅР° Р·Р°РґРЅРёРµ РєРѕР»С‘СЃР°. (Р‘РѕР»СЊС€Рµ вЂ” СЃРёР»СЊРЅРµРµ Р±Р»РѕРєРёСЂСѓРµС‚ Р·Р°Рґ Рё РїСЂРѕС‰Рµ Р·Р°РЅРѕСЃРёС‚СЊ.)</summary>
		public const float HandbrakeForce = 35000f;
	}

	// ========== РРќР•Р Р¦РРЇ Р’ РљРђР–Р”РћРњ РљРђР”Р Р• Р¤РР—РРљР (РµС‰С‘ СЂР°Р· В«СѓРїСЂСЏРјСЃС‚РІРѕВ» РїСЂРё РїРѕРІРѕСЂРѕС‚Р°С…) ==========
	public static class PhysInertia
	{
		/// <summary>
		/// РўСЂРё С‡РёСЃР»Р° вЂ” СЃРЅРѕРІР° В«РЅР°СЃРєРѕР»СЊРєРѕ С‚СЂСѓРґРЅРѕ РєСЂСѓС‚РёС‚СЊ РјР°С€РёРЅСѓВ» РІРѕРєСЂСѓРі РµС‘ СЃРѕР±СЃС‚РІРµРЅРЅС‹С… РѕСЃРµР№, РЅРѕ СѓР¶Рµ РІ РѕСЃРЅРѕРІРЅРѕР№ СЃРёРјСѓР»СЏС†РёРё РєР°Р¶РґС‹Р№ РєР°РґСЂ.
		/// (РЈРјРЅРѕР¶Р°РµС‚СЃСЏ РЅР° РјР°СЃСЃСѓ: С‚СЏР¶С‘Р»Р°СЏ РјР°С€РёРЅР° СЃ С‚РµРјРё Р¶Рµ С‡РёСЃР»Р°РјРё РІРµРґС‘С‚ СЃРµР±СЏ РёРЅР°С‡Рµ.
		/// Р‘РѕР»СЊС€Рµ вЂ” СЂР°Р·РІРѕСЂРѕС‚С‹ Рё РєСЂРµРЅ РѕС‰СѓС‰Р°СЋС‚СЃСЏ С‚СЏР¶РµР»РµРµ/РјРµРґР»РµРЅРЅРµРµ.)
		/// </summary>
		public static readonly Vector3 Diagonal = new( 800, 3000, 6000 );
		/// <summary>РњРЅРѕР¶РёС‚РµР»СЊ Рє С‚СЂС‘Рј С‡РёСЃР»Р°Рј РІС‹С€Рµ. (1 = РєР°Рє РµСЃС‚СЊ; РїРѕРґРєСЂСѓС‚РёС‚СЊ РІСЃС‘ СЂР°Р·РѕРј, РЅРµ С‚СЂРѕРіР°СЏ СЃР°РјРё 800/3000/6000.)</summary>
		public static readonly Vector3 Offset = new( 1, 1, 1 );
	}

	// ========== Р’РћР—Р”РЈРҐ: СЃРѕРїСЂРѕС‚РёРІР»РµРЅРёРµ Рё РїСЂРёР¶РёРј ==========
	public static class Aero
	{
		/// <summary>РџСЂРёРјРµСЂРЅС‹Рµ РґР»РёРЅР°/С€РёСЂРёРЅР°/РІС‹СЃРѕС‚Р° РєСѓР·РѕРІР° РІ РјРµС‚СЂР°С…. (РќСѓР¶РЅС‹ РёРіСЂРµ, С‡С‚РѕР±С‹ РѕС†РµРЅРёС‚СЊ В«Р»РѕР±В» Рё В«Р±РѕРєВ» РґР»СЏ СЃРѕРїСЂРѕС‚РёРІР»РµРЅРёСЏ РІРѕР·РґСѓС…Р°.)</summary>
		public static readonly Vector3 Dimensions = new( 2f, 4.5f, 1.5f );
		/// <summary>РљР°Рє <c>VeloXCar.Aerodinamics</c> РІ <c>cars</c> (2114).</summary>
		public const float FrontalCd = 0.35f;
		/// <summary>РљР°Рє <c>VeloXCar.Aerodinamics</c> РІ <c>cars</c>.</summary>
		public const float SideCd = 1.05f;
		/// <summary>РљР°Рє <c>VeloXCar.Aerodinamics</c> РІ <c>cars</c>.</summary>
		public const float MaxDownforceSpeed = 80f;
		/// <summary>
		/// РњРЅРѕР¶РёС‚РµР»СЊ Рє СЃРёР»Рµ Р»РѕР±РѕРІРѕРіРѕ СЃРѕРїСЂРѕС‚РёРІР»РµРЅРёСЏ (С‚РѕС‚ Р¶Рµ РєРѕРґ, С‡С‚Рѕ <c>cars</c>, РЅРѕ 2108 РІРёР·СѓР°Р»СЊРЅРѕ РєРѕРјРїР°РєС‚РЅРµРµ / РєРѕР»С‘СЃР° rв‰€0.32 вЂ” РЅР° РїСЂР°РєС‚РёРєРµ РІС‹Р»РµР·Р°РµС‚ ~230 vs ~180 Сѓ 2114).
		/// ~<c>(230/180)Ві в‰€ 2.05</c> С‚РµРѕСЂ. РґР»СЏ С‡РёСЃС‚РѕРіРѕ В«РїРѕС‚РѕР»РєР° РїРѕ РјРѕС‰РЅРѕСЃС‚РёВ»; 1.75вЂ“1.95 вЂ” СЂР°Р·СѓРјРЅС‹Р№ РґРёР°РїР°Р·РѕРЅ РїРѕРґРіРѕРЅРєРё.
		/// </summary>
		public const float LongitudinalDragScale = 1.88f;
	}

	// ========== Р РЈР›Р¬: СѓРіР»С‹ РїРѕРІРѕСЂРѕС‚Р° РєРѕР»С‘СЃ ==========
	public static class Steering
	{
		/// <summary>РњР°РєСЃРёРјСѓРј, РЅР°СЃРєРѕР»СЊРєРѕ РјРѕР¶РЅРѕ РїРѕРІРµСЂРЅСѓС‚СЊ РїРµСЂРµРґРЅРёРµ РєРѕР»С‘СЃР° РІ РіСЂР°РґСѓСЃР°С…. (Р‘РѕР»СЊС€Рµ вЂ” РјРѕР¶РЅРѕ РєСЂСѓС‡Рµ СЂРµР·Р°С‚СЊ РїРѕРІРѕСЂРѕС‚С‹.)</summary>
		public const float MaxSteerAngleDeg = 40f;
		/// <summary>РљР°СЃС‚РµСЂ вЂ” РЅР°РєР»РѕРЅ РѕСЃРё РїРѕРІРѕСЂРѕС‚Р° РєРѕР»РµСЃР° РєР°Рє РЅР° РІРµР»РѕСЃРёРїРµРґРЅРѕР№ РІРёР»РєРµ. (Р’Р»РёСЏРµС‚ РЅР° С‚Рѕ, РєР°Рє РєРѕР»РµСЃРѕ В«РІСЃС‚Р°РµС‚В» Рё РІРµРґС‘С‚ СЃРµР±СЏ РІ РїРѕРґРІРµСЃРєРµ; РЅРµ РїСѓС‚Р°С‚СЊ СЃ РїСЂРѕСЃС‚Рѕ СѓРіР»РѕРј СЂСѓР»СЏ.)</summary>
		public const float CasterDeg = 25f;
	}

	/// <summary>Р”РІРёРіР°С‚РµР»СЊ: РєР»Р°СЃСЃ РІ РєРѕРґРµ РЅР°Р·С‹РІР°РµС‚СЃСЏ <see cref="Engine"/>, Р·РґРµСЃСЊ Р±Р»РѕРє РЅР°Р·РІР°РЅ Motor, С‡С‚РѕР±С‹ РёРјРµРЅР° РЅРµ Р±РёР»РёСЃСЊ.</summary>
	public static class Motor
	{
		/// <summary>РћР±РѕСЂРѕС‚С‹ РЅР° С…РѕР»РѕСЃС‚РѕРј С…РѕРґСѓ. (РњРёРЅРёРјР°Р»СЊРЅС‹Рµ РѕР±РѕСЂРѕС‚С‹, РєРѕРіРґР° РіР°Р· РѕС‚РїСѓС‰РµРЅ Рё РјРѕС‚РѕСЂ СЂР°Р±РѕС‚Р°РµС‚.)</summary>
		public const float IdleRpm = 900f;
		/// <summary>РњР°РєСЃ. РјРѕС‰РЅРѕСЃС‚СЊ (РєР’С‚), РєР°Рє <c>Engine.MaxPower</c> РїРѕ СѓРјРѕР»С‡Р°РЅРёСЋ РІ <c>cars</c> (120, РЅРµ 1200).</summary>
		public const float MaxPowerKw = 120f;
		/// <summary>РџРѕС‚РµСЂРё РІРЅСѓС‚СЂРё РјРѕС‚РѕСЂР° РѕС‚ 0 РґРѕ 1. (Р‘РѕР»СЊС€Рµ вЂ” С‡Р°СЃС‚СЊ РјРѕС‰РЅРѕСЃС‚Рё В«СЃСЉРµРґР°РµС‚СЃСЏВ» С‚СЂРµРЅРёРµРј/РЅР°СЃРѕСЃРѕРј, РјРµРЅСЊС€Рµ РґРѕС…РѕРґРёС‚ РґРѕ РєРѕР»С‘СЃ.)</summary>
		public const float EngineLossPercent = 0.8f;
		/// <summary>Р›РёРјРёС‚ РѕР±РѕСЂРѕС‚РѕРІ вЂ” РІС‹С€Рµ РЅРµР»СЊР·СЏ. (РљР°Рє РѕС‚СЃРµС‡РєР°: РґР°Р»СЊС€Рµ РіР°Р· РЅРµ РґР°С‘С‚ РєСЂСѓС‚РёС‚СЊ СЃРёР»СЊРЅРµРµ.)</summary>
		public const float RevLimiterRpm = 6700f;
		/// <summary>РљР°Рє РґРѕР»РіРѕ РґРµСЂР¶РёС‚СЃСЏ РѕС‚СЃРµС‡РєР°. (Р”Р»РёРЅРЅРµРµ вЂ” Р±РѕР»РµРµ СЂРІР°РЅС‹Р№ Р·РІСѓРє/РѕС‰СѓС‰РµРЅРёРµ РЅР° Р»РёРјРёС‚Рµ.)</summary>
		public const float RevLimiterCutoffDuration = 0.12f;
		/// <summary>РЎРєРѕР»СЊРєРѕ СЃРµРєСѓРЅРґ РєСЂСѓС‚РёС‚СЃСЏ СЃС‚Р°СЂС‚РµСЂ РїСЂРё Р·Р°РїСѓСЃРєРµ.</summary>
		public const float StartDuration = 0.5f;
		/// <summary>
		/// РРЅРµСЂС†РёСЏ РјРѕС‚РѕСЂР° РІ С†РµРїРё В«РєРѕР»РµРЅРІР°Р» вЂ” РєРѕСЂРѕР±РєР° вЂ” РєРѕР»С‘СЃР°В».
		/// (РџСЂРѕСЃС‚С‹РјРё СЃР»РѕРІР°РјРё: РЅР°СЃРєРѕР»СЊРєРѕ С‚СЂСѓРґРЅРѕ РІ РёРіСЂРµ СЂР°Р·РѕРіРЅР°С‚СЊ/Р·Р°С‚РѕСЂРјРѕР·РёС‚СЊ РІСЂР°С‰РµРЅРёРµ РјРѕС‚РѕСЂР°; Р±РѕР»СЊС€Рµ вЂ” РѕР±РѕСЂРѕС‚С‹ РјРµРЅСЏСЋС‚СЃСЏ РїР»Р°РІРЅРµРµ, РјРµРЅСЊС€Рµ вЂ” СЂРµР·С‡Рµ.)
		/// </summary>
		public const float Inertia = 0.25f;

		/// <summary>
		/// РљСЂРёРІР°СЏ РјРѕС‰РЅРѕСЃС‚Рё: РїРѕ РіРѕСЂРёР·РѕРЅС‚Р°Р»Рё В«РіРґРµ РїРѕ С‚Р°С…РѕРјРµС‚СЂСѓВ», РїРѕ РІРµСЂС‚РёРєР°Р»Рё В«РєР°РєР°СЏ РґРѕР»СЏ РѕС‚ РјР°РєСЃРёРјСѓРјР° СЃРёР»С‹В».
		/// (РџСЂРѕСЃС‚С‹РјРё СЃР»РѕРІР°РјРё: РЅР° РЅРёР·РєРёС… РѕР±РѕСЂРѕС‚Р°С… СЃР»Р°Р±РµРµ, РІ СЃРµСЂРµРґРёРЅРµ СЃРёР»СЊРЅРµРµ, РЅР° РєСЂР°СЃРЅРѕР№ Р·РѕРЅРµ СЃРЅРѕРІР° РїР°РґР°РµС‚ вЂ” РєР°Рє РЅР°СЃС‚РѕСЏС‰РёР№ РјРѕС‚РѕСЂ.)
		/// </summary>
		public static Curve DefaultPowerCurve() => new( new List<Curve.Frame>
		{
			new( 0, 0.4f ),
			new( 0.16f, 0.65f ),
			new( 0.32f, 0.85f ),
			new( 0.64f, 1f ),
			new( 0.8f, 0.9f ),
			new( 0.9f, 0.6f ),
			new( 1f, 0.2f ),
		} );
	}

	/// <summary>РљРѕСЂРѕР±РєР° РїРµСЂРµРґР°С‡: РєР»Р°СЃСЃ РІ РєРѕРґРµ <see cref="Transmission"/>, Р·РґРµСЃСЊ Р±Р»РѕРє Gearbox.</summary>
	public static class Gearbox
	{
		/// <summary>Р§РёСЃР»Р° РїРµСЂРµРґР°С‡ В«РІРїРµСЂС‘РґВ» вЂ” С‡РµРј Р±РѕР»СЊС€Рµ РїРµСЂРІРѕРµ, С‚РµРј РєРѕСЂРѕС‡Рµ РїРµСЂРІР°СЏ (СЃРёР»СЊРЅРµРµ С‚РѕР»С‡РѕРє СЃ РјРµСЃС‚Р°, РЅРёР¶Рµ СЃРєРѕСЂРѕСЃС‚СЊ РЅР° РЅРµР№).</summary>
		public static readonly float[] ForwardGearRatios = { 3.59f, 2.02f, 1.38f, 1f, 0.87f };
		/// <summary>РџРµСЂРµРґР°С‡Р° Р·Р°РґРЅРµРіРѕ С…РѕРґР°. (РћР±С‹С‡РЅРѕ РѕРґРЅРѕ РѕС‚СЂРёС†Р°С‚РµР»СЊРЅРѕРµ С‡РёСЃР»Рѕ.)</summary>
		public static readonly float[] ReverseGearRatios = { -4f };
		/// <summary>Р“Р»Р°РІРЅР°СЏ РїР°СЂР° (РєР°Рє С„РёРЅР°Р»СЊРЅС‹Р№ РјРЅРѕР¶РёС‚РµР»СЊ РєРѕ РІСЃРµРј РїРµСЂРµРґР°С‡Р°Рј). (Р‘РѕР»СЊС€Рµ вЂ” РєРѕСЂРѕС‡Рµ РІСЃСЏ РєРѕСЂРѕР±РєР°: Р±С‹СЃС‚СЂРµРµ РІС‹Р»РµС‚Р°СЋС‚ РѕР±РѕСЂРѕС‚С‹, РЅРёР¶Рµ РјР°РєСЃ. СЃРєРѕСЂРѕСЃС‚СЊ РЅР° РїРµСЂРµРґР°С‡Рµ.)</summary>
		public const float FinalGearRatio = 4.3f;
		/// <summary>РџСЂРё РєР°РєРёС… РѕР±РѕСЂРѕС‚Р°С… РјРѕС‚РѕСЂР° РєРѕСЂРѕР±РєР° С…РѕС‡РµС‚ РїРµСЂРµРєР»СЋС‡РёС‚СЊСЃСЏ РІРІРµСЂС… (РѕСЂРёРµРЅС‚РёСЂ РґР»СЏ Р°РІС‚Рѕ-Р»РѕРіРёРєРё).</summary>
		public const float UpshiftRpm = 2800f;
		/// <summary>РџСЂРё РєР°РєРёС… РѕР±РѕСЂРѕС‚Р°С… С…РѕС‡РµС‚ РїРµСЂРµРєР»СЋС‡РёС‚СЊСЃСЏ РІРЅРёР·.</summary>
		public const float DownshiftRpm = 1400f;
		/// <summary>РџР°СѓР·Р° РїРѕСЃР»Рµ РїРµСЂРµРєР»СЋС‡РµРЅРёСЏ. (Р§С‚РѕР±С‹ РєРѕСЂРѕР±РєР° РЅРµ РґС‘СЂРіР°Р»Р°СЃСЊ С‚СѓРґР°-СЃСЋРґР° РєР°Р¶РґС‹Р№ РєР°РґСЂ.)</summary>
		public const float PostShiftBan = 0.5f;
		/// <summary>Р”Р»РёС‚РµР»СЊРЅРѕСЃС‚СЊ СЃР°РјРѕРіРѕ РїРµСЂРµРєР»СЋС‡РµРЅРёСЏ РІ РёРіСЂРµ.</summary>
		public const float ShiftDuration = 0.2f;
		/// <summary>РќР°СЃРєРѕР»СЊРєРѕ СЃРёР»СЊРЅРѕ РіР°Р· РґРІРёРіР°РµС‚ РјРѕРјРµРЅС‚ РїРµСЂРµРєР»СЋС‡РµРЅРёСЏ. (Р•СЃР»Рё РІ РєРѕРґРµ РІРєР»СЋС‡РµРЅР° В«СѓРјРЅР°СЏВ» РєРѕСЂРѕР±РєР°.)</summary>
		public const float VariableShiftIntensity = 0.3f;
		/// <summary>РЎРєРѕР»СЊРєРѕ РјРѕР¶РЅРѕ РµС…Р°С‚СЊ, С‡С‚РѕР±С‹ РїРµСЂРµРєР»СЋС‡РёС‚СЊ D/N/R (РїРѕСЂРѕРі РІ РµРґРёРЅРёС†Р°С… РёР· РєРѕРґР° РєРѕСЂРѕР±РєРё).</summary>
		public const float DnrSpeedThreshold = 0.4f;
		/// <summary>РРЅРµСЂС†РёСЏ РІР°Р»Р° РєРѕСЂРѕР±РєРё. (РўР° Р¶Рµ РёРґРµСЏ: Р±РѕР»СЊС€Рµ вЂ” РїР»Р°РІРЅРµРµ РЅР°Р±РёСЂР°РµС‚/СЃР±СЂР°СЃС‹РІР°РµС‚ РѕР±РѕСЂРѕС‚С‹ РІ РјРѕРґРµР»Рё.)</summary>
		public const float Inertia = 0.01f;

		public static Transmission.TransmissionGearingProfile DefaultGearingProfile()
		{
			return new Transmission.TransmissionGearingProfile
			{
				ForwardGears = new List<float>( ForwardGearRatios ),
				ReverseGears = new List<float>( ReverseGearRatios ),
			};
		}
	}

	/// <summary>РЎС†РµРїР»РµРЅРёРµ: РєР»Р°СЃСЃ <see cref="Clutch"/>, Р·РґРµСЃСЊ Coupling.</summary>
	public static class Coupling
	{
		/// <summary>РЎ РєР°РєРёС… РѕР±РѕСЂРѕС‚РѕРІ Р°РІС‚Рѕ-СЃС†РµРїР»РµРЅРёРµ РЅР°С‡РёРЅР°РµС‚ СЃС†РµРїР»СЏС‚СЊСЃСЏ СЃ РєРѕСЂРѕР±РєРѕР№.</summary>
		public const float EngagementRpm = 1200f;
		/// <summary>РќР°СЃРєРѕР»СЊРєРѕ РіР°Р· СЃРґРІРёРіР°РµС‚ РјРѕРјРµРЅС‚ СЃС†РµРїР»РµРЅРёСЏ. (Р‘РѕР»СЊС€Рµ РіР°Р·Р° вЂ” СЂР°РЅСЊС€Рµ/Р°РіСЂРµСЃСЃРёРІРЅРµРµ Р·Р°С†РµРї.)</summary>
		public const float ThrottleEngagementOffsetRpm = 400f;
		/// <summary>Р”РёР°РїР°Р·РѕРЅ РѕР±РѕСЂРѕС‚РѕРІ, Р·Р° РєРѕС‚РѕСЂС‹Р№ СЃС†РµРїР»РµРЅРёРµ РїР»Р°РІРЅРѕ РґРѕС…РѕРґРёС‚ РѕС‚ В«РІС‹Р¶Р°С‚РѕВ» РґРѕ В«РѕС‚РїСѓС‰РµРЅРѕВ».</summary>
		public const float EngagementRange = 400f;
		/// <summary>РРЅРµСЂС†РёСЏ РґРёСЃРєРѕРІ СЃС†РµРїР»РµРЅРёСЏ. (Р’Р»РёСЏРµС‚ РЅР° РїР»Р°РІРЅРѕСЃС‚СЊ РїРµСЂРµРґР°С‡Рё РєСЂСѓС‚СЏС‰РµРіРѕ РјРѕРјРµРЅС‚Р°.)</summary>
		public const float Inertia = 0.02f;
		/// <summary>
		/// РРјРёС‚Р°С†РёСЏ В«РїРѕР»Р·СѓС‡РµСЃС‚РёВ» РђРљРџРџ РїСЂРё РїРѕС‡С‚Рё СЂР°Р·РѕРјРєРЅСѓС‚РѕРј СЃС†РµРїР»РµРЅРёРё. Р’ velox2114 <see cref="Clutch.ForwardStep"/> РЅРµ РІС‹Р·С‹РІР°РµС‚ ApplyCreepTorque вЂ”
		/// РїСЂРё РЅРёР·РєРѕРј engagement <c>outputTorqueClamp</c> РѕР±РЅСѓР»СЏРµС‚ РјРѕРјРµРЅС‚ Рё СЃ РјРµСЃС‚Р° РїРѕС‡С‚Рё РЅРµ С‚СЏРЅРµС‚.
		/// </summary>
		public const float CreepTorqueNm = 50f;
		/// <summary>РџРѕСЂРѕРі <see cref="VeloxNeoBase.TotalSpeed"/> (РґСЋР№Рј/СЃ), РЅРёР¶Рµ РєРѕС‚РѕСЂРѕРіРѕ РїРѕРґРјРµС€РёРІР°РµС‚СЃСЏ creep.</summary>
		public const float CreepSpeedLimitInchesPerSec = 150f;
	}

	// ========== РњРµР»РєРёРµ РёРЅРµСЂС†РёРё СѓР·Р»РѕРІ, РєРѕС‚РѕСЂС‹Рµ СЃРѕР·РґР°СЋС‚СЃСЏ РІРјРµСЃС‚Рµ СЃ СЃРёР»РѕРІС‹Рј Р°РіСЂРµРіР°С‚РѕРј ==========
	public static class PowertrainRuntime
	{
		/// <summary>РРЅРµСЂС†РёСЏ В«С€РµСЃС‚РµСЂС‘РЅРєРёВ» Сѓ РєРѕР»РµСЃР° РІ РјРѕРґРµР»Рё РїСЂРёРІРѕРґР°. (РћР±С‹С‡РЅРѕ РјР°Р»РµРЅСЊРєРѕРµ С‡РёСЃР»Рѕ.)</summary>
		public const float WheelPowertrainInertia = 0.01f;
		/// <summary>РРЅРµСЂС†РёСЏ РґРёС„С„РµСЂРµРЅС†РёР°Р»Р°. (Р§СѓС‚СЊ С‚СЏР¶РµР»РµРµ РєСЂСѓС‚РёС‚СЃСЏ РІСЃСЏ РѕСЃСЊ РІ РјРѕРґРµР»Рё.)</summary>
		public const float DifferentialInertia = 0.1f;
	}

	// ========== РљРѕР»РµСЃРѕ: СЂР°Р·РјРµСЂ, РїСЂСѓР¶РёРЅР°, С€РёРЅР°, СЃС†РµРїР»РµРЅРёРµ (РїРѕР·РёС†РёСЏ РєРѕР»РµСЃР° РЅР° РјР°С€РёРЅРµ вЂ” РќР• Р·РґРµСЃСЊ, РѕРЅР° РІ СЃС†РµРЅРµ РЅР° РѕР±СЉРµРєС‚Рµ) ==========
	public static class Wheel
	{
		/// <summary>Р Р°РґРёСѓСЃ РєРѕР»РµСЃР° РІ РјРµС‚СЂР°С… (С„РёР·РёРєР° Рё С†РёР»РёРЅРґСЂ С‚СЂР°СЃСЃР°). РџРѕРґРіРѕРЅСЏР№ РїРѕРґ РјРѕРґРµР»СЊ; РЅР° В«РґРѕСЃС‚Р°С‚СЊ Р»СѓС‡РѕРј РґРѕ Р·РµРјР»РёВ» РІР»РёСЏРµС‚ СЃР»Р°Р±РµРµ, С‡РµРј <see cref="RestLengthMeters"/>.</summary>
		public const float RadiusMeters = 0.35f;
		/// <summary>РЁРёСЂРёРЅР° РїСЏС‚РЅР° РєРѕРЅС‚Р°РєС‚Р° СЃ Р·РµРјР»С‘Р№ РІ РјРµС‚СЂР°С…. (РЁРёСЂРµ вЂ” РїСЂРѕС‰Рµ РЅР°Р±РёСЂР°С‚СЊ СЃС†РµРїР»РµРЅРёРµ, РЅРѕ СЌС‚Рѕ СѓРїСЂРѕС‰С‘РЅРЅР°СЏ РјРѕРґРµР»СЊ.)</summary>
		public const float WidthMeters = 0.1f;
		/// <summary>РњР°СЃСЃР° РѕРґРЅРѕРіРѕ РєРѕР»РµСЃР° РІРјРµСЃС‚Рµ СЃ РїРѕРґРІРµСЃРєРѕР№ В«РЅР° РїСЂСѓР¶РёРЅРµВ» РІ РєРі.</summary>
		public const float MassKg = 5f;
		/// <summary>
		/// Р”Р»РёРЅР° Р»СѓС‡Р° РїРѕРґРІРµСЃРєРё РІ РїРѕРєРѕРµ, **РјРµС‚СЂС‹** вЂ” РѕС‚ СЃС‚СѓРїРёС†С‹ РІРЅРёР· РґРѕ РєРѕРЅС†Р° С‚СЂР°СЃСЃРёСЂРѕРІРєРё. **Р“Р»Р°РІРЅС‹Р№ СЂС‹С‡Р°Рі В«РєРѕР»С‘СЃР° РґРѕСЃС‚Р°СЋС‚ РґРѕ Р·РµРјР»РёВ»:**
		/// РµСЃР»Рё С€РёРЅС‹ РІРёСЃСЏС‚ РІ РІРѕР·РґСѓС…Рµ вЂ” **СѓРІРµР»РёС‡РёРІР°Р№** (РЅР°РїСЂРёРјРµСЂ 0.22 в†’ 0.28 в†’ 0.35), РїРѕРєР° РІ РёРіСЂРµ РЅРµ РїРѕСЏРІРёС‚СЃСЏ СЃС‚Р°Р±РёР»СЊРЅС‹Р№ РєРѕРЅС‚Р°РєС‚.
		/// </summary>
		public const float RestLengthMeters = 0.22f;
		/// <summary>
		/// РћРїСѓСЃРєР°РµС‚ СЃС‚Р°СЂС‚ Р»СѓС‡Р° РІРґРѕР»СЊ Р»РѕРєР°Р»СЊРЅРѕРіРѕ Down **РєСѓР·РѕРІР°** (РјРµС‚СЂС‹ в†’ РґСЋР№РјС‹ РЅР° РєРѕР»РµСЃРµ = <c>LengthOffset</c>), РєР°Рє РІ cars <c>VeloXWheel</c>. Р”Р»РёРЅР° Р»СѓС‡Р° С‚РѕР»СЊРєРѕ <see cref="RestLengthMeters"/>.
		/// </summary>
		public const float TraceHubDropMeters = 0f;
		/// <summary>Р–С‘СЃС‚РєРѕСЃС‚СЊ РїСЂСѓР¶РёРЅС‹. (Р‘РѕР»СЊС€Рµ вЂ” Р¶С‘СЃС‚С‡Рµ РјР°С€РёРЅР°, СЃРёР»СЊРЅРµРµ РѕС‚СЃРєРѕРєРё.)</summary>
		public const float SpringStiffness = 20000f;
		/// <summary>Р”РµРјРїС„РµСЂ РєРѕРіРґР° РїРѕРґРІРµСЃРєР° СЂР°Р·Р¶РёРјР°РµС‚СЃСЏ (РѕС‚Р±РѕР№).</summary>
		public const float ReboundStiffness = 2200f;
		/// <summary>Р”РµРјРїС„РµСЂ РєРѕРіРґР° РїРѕРґРІРµСЃРєР° СЃР¶РёРјР°РµС‚СЃСЏ (РЅР° РєРѕС‡РєСѓ).</summary>
		public const float CompressionStiffness = 2400f;

		/// <summary>
		/// РРЅРµСЂС†РёСЏ РєРѕР»РµСЃР° РїСЂРё РІСЂР°С‰РµРЅРёРё РІРѕРєСЂСѓРі СЃРІРѕРµР№ РѕСЃРё.
		/// (РџСЂРѕСЃС‚С‹РјРё СЃР»РѕРІР°РјРё: РЅР°СЃРєРѕР»СЊРєРѕ РєРѕР»РµСЃРѕ В«С‚СЏР¶РµР»Рѕ СЂР°СЃРєСЂСѓС‚РёС‚СЊВ»; Р±РѕР»СЊС€Рµ вЂ” РјРµРґР»РµРЅРЅРµРµ РЅР°Р±РёСЂР°РµС‚ РѕР±РѕСЂРѕС‚С‹ РїСЂРё РіР°Р·Рµ.)
		/// </summary>
		public const float InertiaOverride = 1.5f;
		/// <summary>РњРЅРѕР¶РёС‚РµР»СЊ Рє Р¶С‘СЃС‚РєРѕСЃС‚Рё РїСЂСѓР¶РёРЅС‹. (1 = РєР°Рє РІ SpringStiffness; С‡СѓС‚СЊ Р±РѕР»СЊС€Рµ/РјРµРЅСЊС€Рµ вЂ” РїРѕРґРєСЂСѓС‚РёС‚СЊ Р±РµР· СЃРјРµРЅС‹ Р±РѕР»СЊС€РѕРіРѕ С‡РёСЃР»Р°.)</summary>
		public const float StiffnessOffset = 1f;
		/// <summary>РќР°СЃРєРѕР»СЊРєРѕ РґРѕСЂРѕРіР° В«Р»РёРїРєР°СЏВ» РґР»СЏ СЌС‚РѕР№ С€РёРЅС‹. (1 = РЅРѕСЂРјР°, РјРµРЅСЊС€Рµ вЂ” РєР°Рє Р»С‘Рґ, Р±РѕР»СЊС€Рµ вЂ” РєР°Рє РЅР°РєР»РµР№РєР°.)</summary>
		public const float SurfaceGrip = 1f;
		/// <summary>Р”РѕРї. СЃРѕРїСЂРѕС‚РёРІР»РµРЅРёРµ РєР°С‡РµРЅРёСЋ РѕС‚ С‚РёРїР° РїРѕРєСЂС‹С‚РёСЏ.</summary>
		public const float SurfaceResistance = 0.05f;
		/// <summary>РћР±С‰РёР№ РјРЅРѕР¶РёС‚РµР»СЊ Рє СЃРёР»Р°Рј СЃС†РµРїР»РµРЅРёСЏ С€РёРЅС‹. (Р“СЂСѓР±Рѕ: СЃРёР»СЊРЅРµРµ/СЃР»Р°Р±РµРµ С†РµРїР»СЏРµС‚СЃСЏ Р·Р° Р°СЃС„Р°Р»СЊС‚.)</summary>
		public const float GripMult = 1f;
		/// <summary>РќР° РєР°РєСѓСЋ РІРµСЂС‚РёРєР°Р»СЊРЅСѓСЋ РЅР°РіСЂСѓР·РєСѓ РІ РЅСЊСЋС‚РѕРЅР°С… СЂР°СЃСЃС‡РёС‚Р°РЅР° С€РёРЅР° РІ РјРѕРґРµР»Рё. (Р’Р»РёСЏРµС‚ РЅР° РєСЂРёРІС‹Рµ С‚СЂРµРЅРёСЏ.)</summary>
		public const float LoadRating = 5400f;
		/// <summary>РЎРѕРїСЂРѕС‚РёРІР»РµРЅРёРµ РєР°С‡РµРЅРёСЋ РєР°Рє РјР°Р»РµРЅСЊРєРёР№ РїРѕСЃС‚РѕСЏРЅРЅС‹Р№ С‚РѕСЂРјРѕР·. (Р‘РѕР»СЊС€Рµ вЂ” С‡СѓС‚СЊ СЃРёР»СЊРЅРµРµ С‚РѕСЂРјРѕР·РёС‚ СЃР°РјР° РґРѕСЂРѕРіР°.)</summary>
		public const float RollingResistanceTorque = 48f;
		/// <summary>РџРѕС‚РѕР»РѕРє СЃРёР»С‹ СЂР°Р·РіРѕРЅР°/С‚РѕСЂРјРѕР¶РµРЅРёСЏ РІРґРѕР»СЊ РґРѕСЂРѕРіРё РґРѕ В«С€РёРЅР° СЃРґР°Р»Р°СЃСЊВ». (Р‘РѕР»СЊС€Рµ вЂ” РјРѕР¶РЅРѕ СЃРёР»СЊРЅРµРµ С‚СЏРЅСѓС‚СЊ Р±РµР· РїСЂРѕР±СѓРєСЃРѕРІРєРё РІ РјРѕРґРµР»Рё.)</summary>
		public const float PeakForwardFriction = 11000f;
		/// <summary>РџРѕС‚РѕР»РѕРє Р±РѕРєРѕРІРѕР№ СЃРёР»С‹ (РїРѕРІРѕСЂРѕС‚С‹, Р·Р°РЅРѕСЃ). (Р‘РѕР»СЊС€Рµ вЂ” РєСЂСѓС‡Рµ РІР»РµР·Р°РµС‚ РІ РїРѕРІРѕСЂРѕС‚ РґРѕ СЃСЂС‹РІР°.)</summary>
		public const float PeakSideFriction = 18000f;
	}

	// ========== РџРѕСЂСЏРґРѕРє РєРѕР»С‘СЃ: РєС‚Рѕ РїРµСЂРµРґРЅРёР№ Р»РµРІС‹Р№ Рё С‚.Рґ. ==========
	public static class WheelOrder
	{
		/// <summary>
		/// Р Р°СЃРєР»Р°РґС‹РІР°РµС‚ РєРѕР»С‘СЃР° РІ РїРѕСЂСЏРґРѕРє: РїРµСЂРµРґРЅРµРµ Р»РµРІРѕРµ, РїРµСЂРµРґРЅРµРµ РїСЂР°РІРѕРµ, Р·Р°РґРЅРµРµ Р»РµРІРѕРµ, Р·Р°РґРЅРµРµ РїСЂР°РІРѕРµ.
		/// (РЎРјРѕС‚СЂРёС‚ РЅР° РїРѕР·РёС†РёСЋ РєРѕР»РµСЃР° РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ РјР°С€РёРЅС‹: Сѓ РєРѕРіРѕ X Р±РѕР»СЊС€Рµ вЂ” С‚РѕС‚ Р±Р»РёР¶Рµ Рє РїРµСЂРµРґСѓ, Сѓ РєРѕРіРѕ Y Р±РѕР»СЊС€Рµ вЂ” С‚РѕС‚ Р»РµРІРµРµ.)
		/// </summary>
		public static List<VeloxNeoWheel> SortFlFrRlRr( IEnumerable<VeloxNeoWheel> wheels )
		{
			return wheels
				.Where( w => w is not null && w.IsValid() )
				.OrderByDescending( w => w.LocalPosition.x )
				.ThenByDescending( w => w.LocalPosition.y )
				.ToList();
		}
	}
}

/// <summary>
/// РњРЅРѕР¶РёС‚РµР»Рё Рє СѓР¶Рµ РЅР°СЃС‚СЂРѕРµРЅРЅС‹Рј РІ Р°СЃСЃРµС‚Рµ <see cref="EngineStream"/> Р·РІСѓРєР°Рј (РіСѓРґРѕРє + РјРѕС‚РѕСЂРЅС‹Р№ СЃС‚СЂРёРј). Р—РЅР°С‡РµРЅРёСЏ 1 = РєР°Рє РІ СЂРµСЃСѓСЂСЃРµ; РІ HUD РґРѕ 5 = 500%.
/// </summary>
[Serializable]
public sealed class VeloxNeoVehicleSoundTuneData
{
	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ РіСѓРґРєР° (0вЂ“5). </summary>
	public float HornVolumeMult { get; set; } = 1f;

	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ РјРѕС‚РѕСЂРЅРѕРіРѕ СЃС‚СЂРёРјР° (0вЂ“5), Рє <see cref="StreamParameters.Volume"/>. </summary>
	public float EngineVolumeMult { get; set; } = 1f;

	/// <summary> РџРёС‚С‡ РјРѕС‚РѕСЂР° (0.1вЂ“5), Рє <see cref="StreamParameters.Pitch"/>. </summary>
	public float EnginePitchMult { get; set; } = 1f;

	/// <summary> В«Р РµРґР»Р°Р№РЅВ» Сѓ РѕС‚СЃРµС‡РєРё: РјРЅРѕР¶РёС‚РµР»СЊ Рє СЃРёР»Рµ Рё С‡Р°СЃС‚РѕС‚Рµ РґСЂРѕР¶Рё (0вЂ“5). </summary>
	public float RedlineMult { get; set; } = 1f;

	/// <summary> РњРЅРѕР¶РёС‚РµР»СЊ Рє <see cref="StreamParameters.WobbleFrequency"/> РїСЂРё РїРµСЂРµРіР°Р·РѕРІРєРµ РїРѕСЃР»Рµ РїРµСЂРµРґР°С‡Рё. </summary>
	public float WobbleFrequencyMult { get; set; } = 1f;

	/// <summary> РњРЅРѕР¶РёС‚РµР»СЊ Рє <see cref="StreamParameters.WobbleStrength"/>. </summary>
	public float WobbleStrengthMult { get; set; } = 1f;

	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ СЃР»РѕСЏ holostie (С…РѕР»РѕСЃС‚РѕР№), Рє РєСЂРѕСЃСЃС„РµР№РґСѓ (0вЂ“5). </summary>
	public float LayerHolostieMult { get; set; } = 1f;

	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ СЃР»РѕСЏ low_rev. </summary>
	public float LayerLowRevMult { get; set; } = 1f;

	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ СЃР»РѕСЏ mid_rev. </summary>
	public float LayerMidRevMult { get; set; } = 1f;

	/// <summary> Р“СЂРѕРјРєРѕСЃС‚СЊ СЃР»РѕСЏ high_rev. </summary>
	public float LayerHighRevMult { get; set; } = 1f;
}

/// <summary> Р”РІРёРіР°С‚РµР»СЊ, РєРѕСЂРѕР±РєР°, СЃС†РµРїР»РµРЅРёРµ Рё Р°СЌСЂРѕРґРёРЅР°РјРёРєР° вЂ” РїСЂРёРјРµРЅСЏРµС‚СЃСЏ РЅР° <see cref="VeloxNeoBase"/> / С€Р°СЃСЃРё. </summary>
[Serializable]
public sealed class VeloxNeoPowertrainTuneData
{
	// Engine
	[Property, Group( "Engine" )] public float MaxPowerKw { get; set; } = VeloxNeoTune.Motor.MaxPowerKw;
	[Property, Group( "Engine" )] public float RevLimiterRpm { get; set; } = VeloxNeoTune.Motor.RevLimiterRpm;
	[Property, Group( "Engine" )] public float EngineInertia { get; set; } = VeloxNeoTune.Motor.Inertia;
	[Property, Group( "Engine" )] public float EngineLossPercent { get; set; } = VeloxNeoTune.Motor.EngineLossPercent;
	[Property, Group( "Engine" )] public float IdleRpm { get; set; } = VeloxNeoTune.Motor.IdleRpm;

	// Transmission
	[Property, Group( "Transmission" )] public Transmission.TransmissionShiftType TransmissionType { get; set; } = Transmission.TransmissionShiftType.Automatic;
	[Property, Group( "Transmission" )] public bool IsSequential { get; set; } = false;
	[Property, Group( "Transmission" )] public float FinalGearRatio { get; set; } = VeloxNeoTune.Gearbox.FinalGearRatio;
	[Property, Group( "Transmission" )] public float ShiftDuration { get; set; } = VeloxNeoTune.Gearbox.ShiftDuration;
	[Property, Group( "Transmission" )] public float UpshiftRpm { get; set; } = VeloxNeoTune.Gearbox.UpshiftRpm;
	[Property, Group( "Transmission" )] public float DownshiftRpm { get; set; } = VeloxNeoTune.Gearbox.DownshiftRpm;

	// Clutch
	[Property, Group( "Clutch" )] public float EngagementRpm { get; set; } = VeloxNeoTune.Coupling.EngagementRpm;
	[Property, Group( "Clutch" )] public float EngagementRange { get; set; } = VeloxNeoTune.Coupling.EngagementRange;
	[Property, Group( "Clutch" )] public float ThrottleEngagementOffsetRpm { get; set; } = VeloxNeoTune.Coupling.ThrottleEngagementOffsetRpm;
	[Property, Group( "Clutch" )] public float CreepTorqueNm { get; set; } = VeloxNeoTune.Coupling.CreepTorqueNm;

	// Aerodynamics
	[Property, Group( "Aerodynamics" )] public float FrontalCd { get; set; } = VeloxNeoTune.Aero.FrontalCd;
	[Property, Group( "Aerodynamics" )] public float SideCd { get; set; } = VeloxNeoTune.Aero.SideCd;
	[Property, Group( "Aerodynamics" )] public float MaxDownforceSpeed { get; set; } = VeloxNeoTune.Aero.MaxDownforceSpeed;

	public void ApplyTo( VeloxNeoBase v )
	{
		if ( v.Engine.IsValid() )
		{
			v.Engine.SetMaxPowerKw( MaxPowerKw );
			v.Engine.SetRevLimiterRpm( RevLimiterRpm );
			v.Engine.Inertia = EngineInertia;
			v.Engine.EngineLossPercent = EngineLossPercent;
			v.Engine.IdleRPM = IdleRpm;
		}
		if ( v.Transmission.IsValid() )
		{
			v.Transmission.TransmissionType = TransmissionType;
			v.Transmission.IsSequential = IsSequential;
			v.Transmission.AllowUpshiftGearSkipping = !IsSequential;
			v.Transmission.AllowDownshiftGearSkipping = !IsSequential;
			v.Transmission.FinalGearRatio = FinalGearRatio;
			v.Transmission.ShiftDuration = ShiftDuration;
			v.Transmission.UpshiftRPM = UpshiftRpm;
			v.Transmission.DownshiftRPM = DownshiftRpm;
		}
		if ( v.Clutch.IsValid() )
		{
			v.Clutch.EngagementRPM = EngagementRpm;
			v.Clutch.EngagementRange = EngagementRange;
			v.Clutch.ThrottleEngagementOffsetRPM = ThrottleEngagementOffsetRpm;
			v.Clutch.CreepTorque = CreepTorqueNm;
		}
		if ( v is VeloxNeoChassis chassis )
		{
			chassis.FrontalCd = FrontalCd;
			chassis.SideCd = SideCd;
			chassis.MaxDownforceSpeed = MaxDownforceSpeed;
		}
	}
}

/// <summary>
/// РћРґРёРЅ РЅР°Р±РѕСЂ РЅР°СЃС‚СЂРѕРµРє РґР»СЏ РѕРґРЅРѕРіРѕ РєРѕР»РµСЃР°. (РџРѕР·РёС†РёСЏ РєРѕР»РµСЃР° РЅР° РјР°С€РёРЅРµ СЃСЋРґР° РЅРµ РІС…РѕРґРёС‚ вЂ” С‚РѕР»СЊРєРѕ В«РєР°Рє РѕРЅРѕ РєСЂСѓС‚РёС‚СЃСЏ Рё С†РµРїР»СЏРµС‚СЃСЏВ».)
/// РќР° С€Р°СЃСЃРё: РїРѕ СѓРјРѕР»С‡Р°РЅРёСЋ РѕРґРЅР° РїРµСЂРµРјРµРЅРЅР°СЏ WheelTuneAll РєРѕРїРёСЂСѓРµС‚СЃСЏ РЅР° РІСЃРµ С‡РµС‚С‹СЂРµ РєРѕР»РµСЃР°.
/// </summary>
[Serializable]
public sealed class VeloxNeoWheelTuneData
{
	/// <summary>Р Р°РґРёСѓСЃ РІ РјРµС‚СЂР°С…. (Р Р°Р·РјРµСЂ РєРѕР»РµСЃР°.)</summary>
	[Property, Group( "Suspension" )] public float Radius { get; set; } = VeloxNeoTune.Wheel.RadiusMeters;
	/// <summary>РЁРёСЂРёРЅР° РєРѕРЅС‚Р°РєС‚Р°. (РџСЏС‚РЅРѕ РЅР° РґРѕСЂРѕРіРµ.)</summary>
	[Property, Group( "Suspension" )] public float Width { get; set; } = VeloxNeoTune.Wheel.WidthMeters;
	/// <summary>РњР°СЃСЃР° РєРѕР»РµСЃР° РІ РєРі.</summary>
	[Property] public float Mass { get; set; } = VeloxNeoTune.Wheel.MassKg;
	/// <summary>Р”Р»РёРЅР° Р»СѓС‡Р° РїРѕРґРІРµСЃРєРё (Рј): **РєСЂСѓС‚Рё РІ РїРµСЂРІСѓСЋ РѕС‡РµСЂРµРґСЊ**, РµСЃР»Рё РєРѕР»С‘СЃР° РЅРµ С†РµРїР»СЏСЋС‚ Р·РµРјР»СЋ.</summary>
	[Property, Group( "Suspension" )] public float RestLength { get; set; } = VeloxNeoTune.Wheel.RestLengthMeters;
	/// <summary>РЎС‚Р°СЂС‚ Р»СѓС‡Р° РЅРёР¶Рµ РїРѕ Р»РѕРєР°Р»СЊРЅРѕРјСѓ Down РєСѓР·РѕРІР° (Рј в†’ РґСЋР№РјС‹ РЅР° РєРѕР»РµСЃРµ), РєР°Рє <c>LengthOffset</c> РІ cars.</summary>
	[Property, Group( "Suspension" )] public float TraceHubDropMeters { get; set; } = VeloxNeoTune.Wheel.TraceHubDropMeters;
	/// <summary>Р–С‘СЃС‚РєРѕСЃС‚СЊ РїСЂСѓР¶РёРЅС‹. (РњСЏРіС‡Рµ/Р¶С‘СЃС‚С‡Рµ РїРѕРґРІРµСЃРєР°.)</summary>
	[Property, Group( "Suspension" )] public float SpringStiffness { get; set; } = VeloxNeoTune.Wheel.SpringStiffness;
	/// <summary>РћС‚Р±РѕР№ Р°РјРѕСЂС‚РёР·Р°С‚РѕСЂР°. (РљР°Рє РіР°СЃРёС‚СЃСЏ СЂР°Р·Р¶Р°С‚РёРµ.)</summary>
	[Property, Group( "Suspension" )] public float ReboundStiffness { get; set; } = VeloxNeoTune.Wheel.ReboundStiffness;
	/// <summary>РЎР¶Р°С‚РёРµ Р°РјРѕСЂС‚РёР·Р°С‚РѕСЂР°. (РљР°Рє РіР°СЃРёС‚СЃСЏ РЅР°РµР·Рґ РЅР° РєРѕС‡РєСѓ.)</summary>
	[Property, Group( "Suspension" )] public float CompressionStiffness { get; set; } = VeloxNeoTune.Wheel.CompressionStiffness;
	/// <summary>РРЅРµСЂС†РёСЏ РІСЂР°С‰РµРЅРёСЏ РєРѕР»РµСЃР°. (РўСЏР¶РµР»Рѕ/Р»РµРіРєРѕ СЂР°СЃРєСЂСѓС‡РёРІР°РµС‚СЃСЏ.)</summary>
	[Property] public float Inertia { get; set; } = VeloxNeoTune.Wheel.InertiaOverride;
	/// <summary>РњРЅРѕР¶РёС‚РµР»СЊ Р¶С‘СЃС‚РєРѕСЃС‚Рё РїСЂСѓР¶РёРЅС‹. (РўРѕРЅРєР°СЏ РїРѕРґСЃС‚СЂРѕР№РєР°.)</summary>
	[Property, Range( 0.95f, 1.08f )] public float StiffnessOffset { get; set; } = VeloxNeoTune.Wheel.StiffnessOffset;

	/// <summary>РџСЂРµСЃРµС‚ С€РёРЅС‹. (Р•СЃР»Рё РїСѓСЃС‚Рѕ вЂ” РїСЂРё РїСЂРёРјРµРЅРµРЅРёРё РЅР° РєРѕР»РµСЃРѕ СЃС‚Р°СЂС‹Р№ РїСЂРµСЃРµС‚ РЅРµ Р·Р°С‚РёСЂР°РµРј.)</summary>
	[Property, Group( "Traction" )] public TirePreset Tire { get; set; }
	/// <summary>Р›РёРїРєРѕСЃС‚СЊ РґРѕСЂРѕРіРё РґР»СЏ СЌС‚РѕР№ С€РёРЅС‹.</summary>
	[Property, Group( "Traction" )] public float SurfaceGrip { get; set; } = VeloxNeoTune.Wheel.SurfaceGrip;
	/// <summary>Р”РѕРї. СЃРѕРїСЂРѕС‚РёРІР»РµРЅРёРµ РєР°С‡РµРЅРёСЋ.</summary>
	[Property, Group( "Traction" )] public float SurfaceResistance { get; set; } = VeloxNeoTune.Wheel.SurfaceResistance;
	/// <summary>РќР°СЃРєРѕР»СЊРєРѕ СЃРёР»СЊРЅРѕ С€РёРЅР° РІС†РµРїР»СЏРµС‚СЃСЏ РІ СЂР°СЃС‡С‘С‚Рµ.</summary>
	[Property, Group( "Traction" )] public float GripMult { get; set; } = VeloxNeoTune.Wheel.GripMult;
	/// <summary>РќРѕРјРёРЅР°Р»СЊРЅР°СЏ РЅР°РіСЂСѓР·РєР° РЅР° С€РёРЅСѓ (РЅСЊСЋС‚РѕРЅС‹).</summary>
	[Property, Group( "Traction" )] public float LoadRating { get; set; } = VeloxNeoTune.Wheel.LoadRating;
	/// <summary>РЎРѕРїСЂРѕС‚РёРІР»РµРЅРёРµ РєР°С‡РµРЅРёСЋ (РєР°Рє РјР°Р»РµРЅСЊРєРёР№ С‚РѕСЂРјРѕР·).</summary>
	[Property, Group( "Traction" )] public float RollingResistanceTorque { get; set; } = VeloxNeoTune.Wheel.RollingResistanceTorque;

	/// <summary>Р›РёРјРёС‚ СЃРёР»С‹ РІРїРµСЂС‘Рґ-РЅР°Р·Р°Рґ (РіР°Р·/С‚РѕСЂРјРѕР·). (Р’С‹С€Рµ вЂ” СЃРёР»СЊРЅРµРµ РјРѕР¶РЅРѕ С‚СЏРЅСѓС‚СЊ РІРґРѕР»СЊ РґРѕСЂРѕРіРё РІ РјРѕРґРµР»Рё.)</summary>
	[Property, Group( "Friction model" )] public float PeakForwardFriction { get; set; } = VeloxNeoTune.Wheel.PeakForwardFriction;
	/// <summary>Р›РёРјРёС‚ СЃРёР»С‹ РІР±РѕРє (РїРѕРІРѕСЂРѕС‚). (Р’С‹С€Рµ вЂ” РєСЂСѓС‡Рµ РїРѕРІРѕСЂРѕС‚ РґРѕ СЃСЂС‹РІР°.)</summary>
	[Property, Group( "Friction model" )] public float PeakSideFriction { get; set; } = VeloxNeoTune.Wheel.PeakSideFriction;

	/// <summary>РќР°СЃРєРѕР»СЊРєРѕ СЌС‚Рѕ РєРѕР»РµСЃРѕ СЃР»СѓС€Р°РµС‚СЃСЏ СЂСѓР»СЏ. (РџРµСЂРµРґ РѕР±С‹С‡РЅРѕ 1, Р·Р°Рґ РѕР±С‹С‡РЅРѕ 0 вЂ” Р·Р°Рґ РЅРµ РїРѕРІРѕСЂР°С‡РёРІР°РµС‚ СЂСѓР»С‘Рј.)</summary>
	[Property] public float SteerMultiplier { get; set; }

	public void ApplyTo( VeloxNeoWheel w, bool applySteerMultiplier = true )
	{
		if ( w is null || !w.IsValid() )
			return;

		w.Radius = Radius;
		w.Width = Width;
		w.Mass = Mass;
		w.RestLength = RestLength;
		w.LengthOffset = TraceHubDropMeters.MeterToInch();
		w.SpringStiffness = SpringStiffness;
		w.ReboundStiffness = ReboundStiffness;
		w.CompressionStiffness = CompressionStiffness;
		w.Inertia = Inertia;
		w.StiffnessOffset = StiffnessOffset;
		w.SurfaceGrip = SurfaceGrip;
		w.SurfaceResistance = SurfaceResistance;
		w.GripMult = GripMult;
		w.LoadRating = LoadRating;
		w.RollingResistanceTorque = RollingResistanceTorque;
		w.PeakForwardFriction = PeakForwardFriction;
		w.PeakSideFriction = PeakSideFriction;
		if ( applySteerMultiplier )
			w.SteerMultiplier = SteerMultiplier;

		if ( Tire is not null )
			w.Tire = Tire;
	}
}

/// <summary>
/// РќР°СЃС‚СЂРѕР№РєРё РєРѕР»С‘СЃ РЅР° С€Р°СЃСЃРё. (Р’СЃС‘ РѕРїРёСЃР°РЅРѕ РІ VeloxNeoTune.cs; Р·РґРµСЃСЊ С‚РѕР»СЊРєРѕ В«РєРѕРіРґР° РїСЂРёРјРµРЅРёС‚СЊВ» Рё РєР°РєРёРµ РїР°РєРµС‚С‹ РІР·СЏС‚СЊ.)
/// </summary>
public partial class VeloxNeoChassis
{
	/// <summary>Р’РєР»СЋС‡РёС‚СЊ РєРѕРїРёСЂРѕРІР°РЅРёРµ РЅР°СЃС‚СЂРѕРµРє РЅР° РєРѕР»С‘СЃР° РїСЂРё СЃС‚Р°СЂС‚Рµ. (Р’С‹РєР»СЋС‡Рё, РµСЃР»Рё С…РѕС‡РµС€СЊ РєСЂСѓС‚РёС‚СЊ С‚РѕР»СЊРєРѕ РЅР° СЃР°РјРёС… РѕР±СЉРµРєС‚Р°С… РєРѕР»С‘СЃ.)</summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public bool ApplyWheelTuneOnStart { get; set; } = true;

	/// <summary>
	/// Р’С‹РєР» = РІСЃРµ С‡РµС‚С‹СЂРµ РєРѕР»РµСЃР° Р±РµСЂСѓС‚ РЅР°СЃС‚СЂРѕР№РєРё С‚РѕР»СЊРєРѕ РёР· WheelTuneAll.
	/// Р’РєР» = РєР°Р¶РґРѕРµ СѓРіР»РѕРІРѕРµ РєРѕР»РµСЃРѕ Р±РµСЂС‘С‚ СЃРІРѕР№ Р±Р»РѕРє (FL/FR/RL/RR).
	/// </summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public bool WheelsUsePerCornerTune { get; set; }

	/// <summary>РћРґРёРЅ РЅР°Р±РѕСЂ РЅР° РІСЃРµ РєРѕР»С‘СЃР°, РїРѕРєР° РЅРµ РІРєР»СЋС‡С‘РЅ СЂРµР¶РёРј РїРѕ СѓРіР»Р°Рј.</summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneAll { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneFL { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneFR { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneRL { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneRR { get; set; } = new();

	[Property, Group( "Powertrain (VeloxNeoTune.cs)" )]
	public VeloxNeoPowertrainTuneData PowertrainTune { get; set; } = new();

	[Property, Group( "Sound (VeloxNeoTune.cs)" )]
	public VeloxNeoVehicleSoundTuneData VehicleSoundTune { get; set; } = new();

	/// <summary>РџРѕРІС‚РѕСЂРЅРѕ РїСЂРёРјРµРЅРёС‚СЊ <see cref="WheelTuneAll"/> / per-corner Рє РєРѕР»С‘СЃР°Рј (РїРѕСЃР»Рµ РїСЂР°РІРѕРє РёР· HUD Рё С‚.Рї.).</summary>
	public void ApplyWheelTuneFromInspector()
	{
		if ( PowertrainTune is not null )
			PowertrainTune.ApplyTo( this );

		if ( !ApplyWheelTuneOnStart || Wheels is null || Wheels.Count == 0 )
			return;

		var ordered = VeloxNeoTune.WheelOrder.SortFlFrRlRr( Wheels );
		if ( ordered.Count != 4 )
		{
			foreach ( var w in Wheels )
				WheelTuneAll.ApplyTo( w, applySteerMultiplier: false );
			return;
		}

		if ( !WheelsUsePerCornerTune )
		{
			// РћР±С‰РёР№ WheelTuneAll РїРѕ СѓРјРѕР»С‡Р°РЅРёСЋ РёРјРµРµС‚ SteerMultiplier=0 вЂ” РЅРµ Р·Р°С‚РёСЂР°РµРј СѓРіР»С‹ СЂСѓР»СЏ СЃ РїСЂРµС„Р°Р±Р° (РїРµСЂРµРґ/Р·Р°Рґ).
			foreach ( var w in ordered )
				WheelTuneAll.ApplyTo( w, applySteerMultiplier: false );
		}
		else
		{
			WheelTuneFL.ApplyTo( ordered[0] );
			WheelTuneFR.ApplyTo( ordered[1] );
			WheelTuneRL.ApplyTo( ordered[2] );
			WheelTuneRR.ApplyTo( ordered[3] );
		}
	}
}
