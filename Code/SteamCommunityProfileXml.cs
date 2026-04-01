using System;
using System.Text.RegularExpressions;
using Sandbox;

/// <summary>
/// Steam Community <c>?xml=1</c> profile — same document as avatars (Scoreboard / F4 menu).
/// </summary>
public static class SteamCommunityProfileXml
{
	/// <summary> Same pattern as avatar fetch — only tag name differs. </summary>
	public static readonly Regex SteamPersonaNameRegex = new(
		"<steamID>\\s*<!\\[CDATA\\[(.*?)\\]\\]>\\s*</steamID>",
		RegexOptions.IgnoreCase | RegexOptions.Singleline );

	/// <summary> Same as ScoreboardHandler <c>AvatarMediumRegex</c>. </summary>
	public static readonly Regex AvatarMediumRegex = new(
		"<avatarMedium>\\s*<!\\[CDATA\\[(.*?)\\]\\]>\\s*</avatarMedium>",
		RegexOptions.IgnoreCase | RegexOptions.Singleline );

	/// <summary> CDATA sometimes has extra padding — fallback if primary fails. </summary>
	private static readonly Regex SteamPersonaNameRegexLoose = new(
		"<steamID>\\s*<!\\[CDATA\\[\\s*(.*?)\\s*\\]\\]>\\s*</steamID>",
		RegexOptions.IgnoreCase | RegexOptions.Singleline );

	public static string ProfileXmlUrl( ulong steamId ) =>
		$"https://steamcommunity.com/profiles/{steamId}/?xml=1";

	public static bool TryParsePersonaNameFromXml( string xml, out string name )
	{
		name = null;
		if ( string.IsNullOrWhiteSpace( xml ) )
			return false;

		foreach ( var rx in new[] { SteamPersonaNameRegex, SteamPersonaNameRegexLoose } )
		{
			var m = rx.Match( xml );
			if ( !m.Success )
				continue;
			var n = Regex.Replace( m.Groups[1].Value.Trim(), @"\s+", " " ).Trim();
			if ( !string.IsNullOrWhiteSpace( n ) )
			{
				name = n;
				return true;
			}
		}

		return false;
	}

	public static bool TryParseAvatarMediumUrlFromXml( string xml, out string url )
	{
		url = null;
		if ( string.IsNullOrWhiteSpace( xml ) )
			return false;
		var m = AvatarMediumRegex.Match( xml );
		if ( !m.Success )
			return false;
		url = m.Groups[1].Value.Trim();
		return !string.IsNullOrWhiteSpace( url );
	}
}
