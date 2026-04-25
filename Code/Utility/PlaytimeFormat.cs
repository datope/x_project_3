using System;
using System.Collections.Generic;

/// <summary> Formats accumulated playtime (seconds) as days / hours / minutes; omits zero units. </summary>
public static class PlaytimeFormat
{
	public enum Locale
	{
		Ru,
		En,
		Fr
	}

	public static string Format( double totalTimeSeconds, Locale locale )
	{
		var s = Math.Max( 0, (int)Math.Floor( totalTimeSeconds ) );
		var days = s / 86400;
		var hours = (s % 86400) / 3600;
		var minutes = (s % 3600) / 60;

		return locale switch
		{
			Locale.En => FormatEn( days, hours, minutes ),
			Locale.Fr => FormatFr( days, hours, minutes ),
			_ => FormatRu( days, hours, minutes ),
		};
	}

	private static string FormatRu( int days, int hours, int minutes )
	{
		var parts = new List<string>();
		if ( days > 0 )
			parts.Add( $"{days} {RuPlural( days, "день", "дня", "дней" )}" );
		if ( hours > 0 )
			parts.Add( $"{hours} {RuPlural( hours, "час", "часа", "часов" )}" );
		if ( minutes > 0 || parts.Count == 0 )
			parts.Add( $"{minutes} {RuPlural( minutes, "минута", "минуты", "минут" )}" );
		return string.Join( " ", parts );
	}

	/// <summary> Russian plural: 1, 21…; 2–4, 22–24…; 5–20, 11–14… </summary>
	private static string RuPlural( int n, string one, string few, string many )
	{
		var n100 = n % 100;
		if ( n100 >= 11 && n100 <= 14 )
			return many;
		var n10 = n % 10;
		if ( n10 == 1 )
			return one;
		if ( n10 >= 2 && n10 <= 4 )
			return few;
		return many;
	}

	private static string FormatEn( int days, int hours, int minutes )
	{
		var parts = new List<string>();
		if ( days > 0 )
			parts.Add( $"{days} day{(days == 1 ? "" : "s")}" );
		if ( hours > 0 )
			parts.Add( $"{hours} hour{(hours == 1 ? "" : "s")}" );
		if ( minutes > 0 || parts.Count == 0 )
			parts.Add( $"{minutes} minute{(minutes == 1 ? "" : "s")}" );
		return string.Join( " ", parts );
	}

	private static string FormatFr( int days, int hours, int minutes )
	{
		var parts = new List<string>();
		if ( days > 0 )
			parts.Add( $"{days} jour{(days == 1 ? "" : "s")}" );
		if ( hours > 0 )
			parts.Add( $"{hours} heure{(hours == 1 ? "" : "s")}" );
		if ( minutes > 0 || parts.Count == 0 )
			parts.Add( $"{minutes} minute{(minutes == 1 ? "" : "s")}" );
		return string.Join( " ", parts );
	}

	/// <summary>
	/// Scoreboard single-line timer: <c>3d:22:33:44</c> if ≥24h; otherwise <c>05:30:19</c> (no <c>0d:</c>).
	/// </summary>
	public static string FormatScoreboardTimeline( double totalTimeSeconds )
	{
		var s = Math.Max( 0, (int)Math.Floor( totalTimeSeconds ) );
		var days = s / 86400;
		var h = (s % 86400) / 3600;
		var m = (s % 3600) / 60;
		var sec = s % 60;
		if ( days > 0 )
			return $"{days}d:{h:D2}:{m:D2}:{sec:D2}";
		return $"{h:D2}:{m:D2}:{sec:D2}";
	}
}
