using Sandbox;
using System;

namespace Sandbox;

public class WeatherManager : GameObjectSystem
{
	public WeatherManager( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishFixedUpdate, 2, Update, "Update" ); // Порядок 2 после WorldTimeManager
	}

	public static WeatherType CurrentWeather { get; private set; } = WeatherType.Sunny;
	private static int _lastWeatherSegment = -1;
	private const double WeatherDurationMinutes = 30.0; // Интервал смены погоды

	private static readonly Dictionary<(Season, TimeOfDay), List<(WeatherType, float)>> _weatherChances = new()
	{
		// Spring
		[(Season.Spring, TimeOfDay.Morning)] = [(WeatherType.Sunny, 0.6f), (WeatherType.Cloudy, 0.3f), (WeatherType.Rainy, 0.1f)],
		[(Season.Spring, TimeOfDay.Day)] = [(WeatherType.Sunny, 0.5f), (WeatherType.Cloudy, 0.3f), (WeatherType.Rainy, 0.2f)],
		[(Season.Spring, TimeOfDay.Evening)] = [(WeatherType.Cloudy, 0.4f), (WeatherType.Rainy, 0.3f), (WeatherType.Sunny, 0.3f)],
		[(Season.Spring, TimeOfDay.Night)] = [(WeatherType.Cloudy, 0.5f), (WeatherType.Rainy, 0.2f), (WeatherType.Sunny, 0.3f)],

		// Summer
		[(Season.Summer, TimeOfDay.Morning)] = [(WeatherType.Sunny, 0.7f), (WeatherType.Cloudy, 0.2f), (WeatherType.Rainy, 0.1f)],
		[(Season.Summer, TimeOfDay.Day)] = [(WeatherType.Sunny, 0.7f), (WeatherType.Cloudy, 0.2f), (WeatherType.Rainy, 0.1f)],
		[(Season.Summer, TimeOfDay.Evening)] = [(WeatherType.Sunny, 0.6f), (WeatherType.Cloudy, 0.3f), (WeatherType.Rainy, 0.1f)],
		[(Season.Summer, TimeOfDay.Night)] = [(WeatherType.Sunny, 0.6f), (WeatherType.Cloudy, 0.3f), (WeatherType.Rainy, 0.1f)],

		// Autumn
		[(Season.Autumn, TimeOfDay.Morning)] = [(WeatherType.Cloudy, 0.5f), (WeatherType.Rainy, 0.3f), (WeatherType.Sunny, 0.2f)],
		[(Season.Autumn, TimeOfDay.Day)] = [(WeatherType.Cloudy, 0.4f), (WeatherType.Rainy, 0.4f), (WeatherType.Sunny, 0.2f)],
		[(Season.Autumn, TimeOfDay.Evening)] = [(WeatherType.Cloudy, 0.5f), (WeatherType.Rainy, 0.4f), (WeatherType.Sunny, 0.1f)],
		[(Season.Autumn, TimeOfDay.Night)] = [(WeatherType.Cloudy, 0.6f), (WeatherType.Rainy, 0.3f), (WeatherType.Sunny, 0.1f)],

		// Winter
		[(Season.Winter, TimeOfDay.Morning)] = [(WeatherType.Cloudy, 0.5f), (WeatherType.Snow, 0.3f), (WeatherType.Sunny, 0.2f)],
		[(Season.Winter, TimeOfDay.Day)] = [(WeatherType.Cloudy, 0.4f), (WeatherType.Snow, 0.4f), (WeatherType.Sunny, 0.2f)],
		[(Season.Winter, TimeOfDay.Evening)] = [(WeatherType.Cloudy, 0.5f), (WeatherType.Snow, 0.4f), (WeatherType.Sunny, 0.1f)],
		[(Season.Winter, TimeOfDay.Night)] = [(WeatherType.Cloudy, 0.6f), (WeatherType.Snow, 0.3f), (WeatherType.Sunny, 0.1f)],
	};

	private static void Update()
	{
		var minutesSinceEpoch = WorldTimeManager.MinutesSinceEpoch;
		var weatherSegment = (int)(minutesSinceEpoch / WeatherDurationMinutes);

		if ( _lastWeatherSegment == weatherSegment )
			return;

		_lastWeatherSegment = weatherSegment;

		var season = WorldTimeManager.CurrentSeason;
		var timeOfDay = WorldTimeManager.CurrentTimeOfDay;

		if ( !_weatherChances.TryGetValue( (season, timeOfDay), out var chances ) )
		{
			CurrentWeather = WeatherType.Sunny;
			return;
		}

		var random = new Random( weatherSegment );
		CurrentWeather = SelectWeather( chances, random );
	}

	private static WeatherType SelectWeather( List<(WeatherType, float)> chances, Random random )
	{
		var totalWeight = chances.Sum( x => x.Item2 );
		var randomValue = (float)random.NextDouble() * totalWeight;

		foreach ( var (weather, weight) in chances )
		{
			if ( randomValue < weight )
				return weather;
			randomValue -= weight;
		}

		return chances.Last().Item1;
	}

	internal static void ChangeWeather( WeatherType type )
	{
		CurrentWeather = type;
		_lastWeatherSegment = -1; // Сброс для принудительного обновления
	}
}
