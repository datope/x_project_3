using System;
using System.Text.Json;

namespace Sandbox;

/// <summary>
/// Represents a license plate assigned to a vehicle, with metadata for realism and persistence.
/// </summary>
public record class CarLicense
{
	[Property] public string PlateNumber { get; set; }
	[Property] public string Country { get; set; }
	[Property] public string Region { get; set; }

	/// <summary>
	/// Returns a display string for UI or debugging.
	/// </summary>
	public override string ToString() => $"{PlateNumber} ({Country}{(string.IsNullOrEmpty( Region ) ? "" : ", " + Region)})";
}

/// <summary>
/// Data-driven license plate format definition for each country.
/// </summary>
public class LicensePlateFormat
{
	public string Country { get; set; }
	public List<string> Patterns { get; set; } = []; // e.g. "AAA-123", "AB 12 CDE"
	public List<string> ForbiddenWords { get; set; } = []; // e.g. offensive words
	public List<string> Regions { get; set; } = []; // e.g. states, provinces
	public List<string> ClassSymbols { get; set; } = []; // e.g. states, provinces
}

/// <summary>
/// License plate generator supporting multiple countries and formats.
/// </summary>
public class LicensePlateGenerator : GameObjectSystem<LicensePlateGenerator>
{
	private static readonly Dictionary<string, LicensePlateFormat> _formats = [];
	private static HashSet<string> _usedPlates = [];
	private static Random _random = new();


	private static readonly char[] RussianAllowedLetters = ['A', 'B', 'E', 'K', 'M', 'H', 'O', 'P', 'C', 'T', 'Y', 'X'];
	private static readonly char[] JapaneseClassSymbols = [
		'あ', 'い', 'う', 'え', 'お',
		'か', 'き', 'く', 'け', 'こ',
		'さ', 'し', 'す', 'せ', 'そ',
		'た', 'ち', 'つ', 'て', 'と',
		'な', 'に', 'ぬ', 'ね', 'の',
		'は', 'ひ', 'ふ', 'へ', 'ほ',
		'ま', 'み', 'む', 'め', 'も',
		'や', 'ゆ', 'よ',
		'ら', 'り', 'る', 'れ', 'ろ',
		'わ', 'を', 'ん'
	];

	public LicensePlateGenerator( Scene scene ) : base( scene )
	{
		LoadFormats();
	}

	/// <summary>
	/// Loads formats from static class instead of JSON.
	/// </summary>
	public static void LoadFormats()
	{
		_formats.Clear();
		foreach ( var f in LicensePlateFormats.All )
			_formats[f.Country] = f;
	}

	/// <summary>
	/// Generates a CarLicense for the given country, ensuring uniqueness and realism.
	/// </summary>
	public static CarLicense Generate( string country )
	{
		if ( !_formats.TryGetValue( country, out var format ) )
			format = _formats["Japan"];

		for ( int attempt = 0; attempt < 1000; attempt++ )
		{
			var pattern = format.Patterns[_random.Next( format.Patterns.Count )];
			var plate = GenerateFromPattern( pattern, format, out var region );
			if ( IsValid( plate, format ) && _usedPlates.Add( plate ) )
			{
				return new() { PlateNumber = plate, Country = format.Country, Region = region };
			}
		}
		return null;
	}

	/// <summary>
	/// Generates a plate string from a pattern, extracting region if present.
	/// </summary>

	private static char GenerateLetter( char patternChar, string country )
	{
		if ( country == "Russia" )
			return RussianAllowedLetters[_random.Next( RussianAllowedLetters.Length )];
		else if ( country == "Japan" && patternChar == 'A' )
			return JapaneseClassSymbols[_random.Next( JapaneseClassSymbols.Length )];

		// Default: Latin alphabet
		return (char)('A' + _random.Next( 0, 26 ));
	}

	private static string GenerateFromPattern( string pattern, LicensePlateFormat format, out string region )
	{
		var result = "";
		region = "";

		foreach ( var c in pattern )
		{
			if ( c == 'A' )
				result += GenerateLetter( c, format.Country );
			else if ( c == '1' )
				result += _random.Next( 0, 10 ).ToString();
			else if ( c == '-' || c == '・' )
				result += c;
			else if ( c == ' ' )
				result += " ";
			else
				result += c;
		}
		region = format.Regions[_random.Next( format.Regions.Count )];

		if ( format.Country == "Japan" )
			region += Game.Random.Int( 100, 500 );
		return result;
	}
	/// <summary>
	/// Checks for forbidden words and other rules.
	/// </summary>
	private static bool IsValid( string plate, LicensePlateFormat format )
	{
		foreach ( var word in format.ForbiddenWords )
			if ( plate.Contains( word, StringComparison.OrdinalIgnoreCase ) )
				return false;
		return true;
	}
}
