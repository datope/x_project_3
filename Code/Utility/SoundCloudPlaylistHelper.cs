using System;
using Sandbox;

/// <summary>
/// Ссылка на плейлист SoundCloud (страница, embed или <c>w.soundcloud.com/player/?...</c>) → URL для <see cref="Sandbox.UI.WebPanel"/>.
/// </summary>
public static class SoundCloudPlaylistHelper
{
	public const string DefaultPlaylistUrl = "https://soundcloud.com/slicemane/sets/night-drive-phonk-2";

	/// <summary> Акцент плеера #07de20 (как спидометр). </summary>
	private const string PlayerQuery =
		"color=%2307de20&auto_play=false&hide_related=false&show_comments=true&show_user=true&show_reposts=false&show_teaser=true" +
		"&buying=false&sharing=false&download=false&show_playcount=false&show_artwork=true";

	public static string NormalizePlaylistInput( string value )
	{
		if ( string.IsNullOrWhiteSpace( value ) )
			return string.Empty;

		var text = value.Trim();

		if ( text.StartsWith( "<iframe", StringComparison.OrdinalIgnoreCase ) )
		{
			var src = ExtractIframeSrc( text );
			if ( !string.IsNullOrWhiteSpace( src ) )
				text = src;
		}

		if ( !Uri.TryCreate( text, UriKind.Absolute, out var uri ) )
			return string.Empty;

		if ( !IsSoundCloudHost( uri.Host ) )
			return string.Empty;

		return uri.ToString();
	}

	public static string GetLocalPlayerPlaylistOrDefault()
	{
		var playerData = PlayerData.For( Connection.Local );
		var raw = playerData?.IsValid() == true ? playerData.SoundCloudPlaylistUrl ?? "" : "";
		return string.IsNullOrWhiteSpace( raw ) ? DefaultPlaylistUrl : raw;
	}

	public static string SavePlaylistForLocalPlayer( string value )
	{
		var normalized = NormalizePlaylistInput( value );
		if ( string.IsNullOrWhiteSpace( normalized ) )
			normalized = DefaultPlaylistUrl;

		var playerData = PlayerData.For( Connection.Local );
		if ( playerData is null || !playerData.IsValid() )
			return normalized;

		if ( Networking.IsHost )
		{
			playerData.SoundCloudPlaylistUrl = normalized;
			PlayerStatsCloudSync.RequestImmediateSyncFromScene( Game.ActiveScene );
		}
		else
		{
			playerData.RpcSetSoundCloudPlaylistUrl( normalized );
		}

		return normalized;
	}

	/// <summary> Прямой HTTPS URL плеера для <see cref="Sandbox.UI.WebPanel.Url"/> (без data: HTML). </summary>
	public static string BuildPlayerUrl( string playlistOrEmbedOrPlayerUrl )
	{
		var text = playlistOrEmbedOrPlayerUrl?.Trim() ?? "";

		if ( text.StartsWith( "<iframe", StringComparison.OrdinalIgnoreCase ) )
		{
			var src = ExtractIframeSrc( text );
			if ( !string.IsNullOrWhiteSpace( src ) )
				text = src;
		}

		if ( Uri.TryCreate( text, UriKind.Absolute, out var direct ) )
		{
			if ( direct.Host.Contains( "soundcloud", StringComparison.OrdinalIgnoreCase )
				&& text.Contains( "w.soundcloud.com/player/", StringComparison.OrdinalIgnoreCase ) )
				return ApplyHudAccentColor( text );
		}

		var normalized = NormalizePlaylistInput( text );
		if ( string.IsNullOrWhiteSpace( normalized ) )
			normalized = DefaultPlaylistUrl;

		if ( normalized.Contains( "w.soundcloud.com/player/", StringComparison.OrdinalIgnoreCase ) )
			return ApplyHudAccentColor( normalized );

		return $"https://w.soundcloud.com/player/?url={Uri.EscapeDataString( normalized )}&{PlayerQuery}";
	}

	/// <summary>
	/// Страница f4menu-web: <c>?mode=soundcloud&amp;player=...</c> — iframe + Widget API + хоткеи (Space / → / N).
	/// </summary>
	public static string BuildWebWrapperUrl( string webBaseUrl, string playlistOrEmbedOrPlayerUrl )
	{
		if ( string.IsNullOrWhiteSpace( webBaseUrl ) )
			return BuildPlayerUrl( playlistOrEmbedOrPlayerUrl );

		var trimmed = webBaseUrl.TrimEnd( '/', '?' );
		var playerUrl = BuildPlayerUrl( playlistOrEmbedOrPlayerUrl );
		var sep = trimmed.Contains( '?' ) ? "&" : "?";
		return $"{trimmed}{sep}mode=soundcloud&player={Uri.EscapeDataString( playerUrl )}";
	}

	private static string ApplyHudAccentColor( string playerUrl )
	{
		if ( string.IsNullOrEmpty( playerUrl ) )
			return playerUrl;
		return playerUrl.Replace( "color=%23ff5500", "color=%2307de20", StringComparison.OrdinalIgnoreCase );
	}

	private static bool IsSoundCloudHost( string host ) =>
		host.Equals( "soundcloud.com", StringComparison.OrdinalIgnoreCase )
		|| host.EndsWith( ".soundcloud.com", StringComparison.OrdinalIgnoreCase );

	private static string ExtractIframeSrc( string html )
	{
		const string marker = "src=\"";
		var markerIndex = html.IndexOf( marker, StringComparison.OrdinalIgnoreCase );
		if ( markerIndex < 0 )
			return null;

		var start = markerIndex + marker.Length;
		var end = html.IndexOf( '"', start );
		if ( end <= start )
			return null;

		return html[start..end];
	}
}
