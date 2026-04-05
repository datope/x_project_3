using Sandbox;
using System.Linq;

namespace Sandbox;

public sealed class TimeComponent : GameObjectSystem<TimeComponent>, Component.ExecuteInEditor
{
	public static bool UpdateTime = true;

	private DirectionalLight _directionalLight;
	public DirectionalLight DirectionalLight
	{
		get
		{
			if ( !_directionalLight.IsValid() )
				_directionalLight = Scene.GetAll<DirectionalLight>().FirstOrDefault();
			return _directionalLight;
		}
	}

	// EDITOR ONLY
	public static float EditorSunAltitude = 0;

	/// <summary>Высота солнца над горизонтом в градусах (отрицательная ночью).</summary>
	public float SunAltitude;

	// Длительность игровых суток в минутах (из WorldTimeManager)
	private const float FULL_DAY_DURATION_MINUTES = 25.0f;

	// Параметры цвета (оставлены как в оригинале)
	private static readonly Color DaySkyColor = new( 0.678f, 0.847f, 0.902f );
	private static readonly Color NightSkyColor = new( 0.09f, 0.10f, 0.13f );
	private static readonly Color SunDayColor = new( 1.0f, 0.98f, 0.9f );
	private static readonly Color SunNightColor = new( 0.08f, 0.09f, 0.12f );
	private static readonly Color SunRiseOrSetColor = new( 1.0f, 0.5f, 0.3f );
	private static readonly Color EarlySunriseColor = new( 0.9f, 0.4f, 0.2f );
	private static readonly Color LateSunsetColor = new( 0.7f, 0.3f, 0.5f );

	// Диапазоны высоты солнца в градусах (переведены из радиан: -0.15..0.35 rad -> -8.6°..20°)
	private const float NIGHT_END = -8.6f;
	private const float SUNRISE_START = -2.9f;
	private const float SUNRISE_PEAK = 2.9f;
	private const float SUNRISE_END = 8.6f;
	private const float DAY_START = 8.6f;
	private const float DAY_PEAK = 40.0f;

	public TimeComponent( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishFixedUpdate, 1, Update, "Update" );
	}

	private void Update()
	{
		if ( !Game.IsPlaying || !UpdateTime || Scene.IsEditor )
			return;

		UpdateSunPosition();
	}

	private void UpdateSunPosition()
	{
		if ( !DirectionalLight.IsValid() )
			return;

		// Доля дня от 0 до 1
		double dayPhase = WorldTimeManager.MinutesSinceEpoch % FULL_DAY_DURATION_MINUTES;
		if ( dayPhase < 0 )
			dayPhase += FULL_DAY_DURATION_MINUTES;
		float t = (float)(dayPhase / FULL_DAY_DURATION_MINUTES); // 0..1

		float azimuth = t * 360.0f;

		float sunAltitudeDeg;
		if ( t < 0.25f ) // Ночь -> рассвет (0:00 - 6:00)
		{
			float localT = t / 0.25f; // 0..1
			sunAltitudeDeg = MathX.Lerp( NIGHT_END, 0f, localT );
		}
		else if ( t < 0.5f ) // Рассвет -> полдень (6:00 - 12:00)
		{
			float localT = (t - 0.25f) / 0.25f;
			sunAltitudeDeg = MathX.Lerp( 0f, DAY_PEAK, localT );
		}
		else if ( t < 0.75f ) // Полдень -> закат (12:00 - 18:00)
		{
			float localT = (t - 0.5f) / 0.25f;
			sunAltitudeDeg = MathX.Lerp( DAY_PEAK, 0f, localT );
		}
		else // Закат -> ночь (18:00 - 24:00)
		{
			float localT = (t - 0.75f) / 0.25f;
			sunAltitudeDeg = MathX.Lerp( 0f, NIGHT_END, localT );
		}

		SunAltitude = sunAltitudeDeg;

		ITimeListener.Post( x => x.PostSunAltitude( ref SunAltitude ) );

		sunAltitudeDeg = SunAltitude;

		if ( EditorSunAltitude != 0f )
		{
			sunAltitudeDeg = EditorSunAltitude;
		}

		// Вращаем направленный свет: азимут по Y, высота по X
		Rotation sunRot = Rotation.From( sunAltitudeDeg, azimuth, 0 );
		DirectionalLight.WorldRotation = sunRot;

		// Вычисляем цвета на основе высоты солнца
		(Color lightColor, Color skyColor) = CalculateColors( sunAltitudeDeg );

		DirectionalLight.LightColor = lightColor;
		DirectionalLight.SkyColor = skyColor;
		DirectionalLight.Shadows = sunAltitudeDeg > 2.0f; // Тени включаем при достаточной высоте

		// Передаём параметры в шейдеры (используются в procedural_sky.shader)
		Scene.RenderAttributes.Set( "SunDir", DirectionalLight.WorldRotation.Backward );
		Scene.RenderAttributes.Set( "SunColor", skyColor );
		Scene.RenderAttributes.Set( "TimeScale", WorldTimeManager.TimeScale );
	}

	private (Color lightColor, Color skyColor) CalculateColors( float sunAltitudeDeg )
	{
		if ( sunAltitudeDeg > DAY_PEAK )
			return (SunDayColor, DaySkyColor);

		if ( sunAltitudeDeg > DAY_START )
		{
			float t = InverseLerp( DAY_START, DAY_PEAK, sunAltitudeDeg );
			return (
				Color.Lerp( SunRiseOrSetColor, SunDayColor, t ),
				Color.Lerp( EarlySunriseColor, DaySkyColor, t )
			);
		}

		if ( sunAltitudeDeg > SUNRISE_END )
		{
			float t = InverseLerp( SUNRISE_END, DAY_START, sunAltitudeDeg );
			return (SunRiseOrSetColor, Color.Lerp( EarlySunriseColor, EarlySunriseColor, t ));
		}

		if ( sunAltitudeDeg > SUNRISE_PEAK )
		{
			float t = InverseLerp( SUNRISE_PEAK, SUNRISE_END, sunAltitudeDeg );
			return (SunRiseOrSetColor, Color.Lerp( LateSunsetColor, EarlySunriseColor, t ));
		}

		if ( sunAltitudeDeg > SUNRISE_START )
		{
			float t = InverseLerp( SUNRISE_START, SUNRISE_PEAK, sunAltitudeDeg );
			return (
				Color.Lerp( LateSunsetColor, SunRiseOrSetColor, t ),
				Color.Lerp( NightSkyColor, LateSunsetColor, t )
			);
		}

		if ( sunAltitudeDeg > NIGHT_END )
		{
			float t = InverseLerp( NIGHT_END, SUNRISE_START, sunAltitudeDeg );
			return (
				Color.Lerp( SunNightColor, LateSunsetColor, t ),
				Color.Lerp( NightSkyColor, NightSkyColor, t )
			);
		}

		return (SunNightColor, NightSkyColor);
	}

	private static float InverseLerp( float a, float b, float value )
	{
		if ( Math.Abs( a - b ) < 0.001f )
			return 0f;
		return Math.Clamp( (value - a) / (b - a), 0f, 1f );
	}
}
