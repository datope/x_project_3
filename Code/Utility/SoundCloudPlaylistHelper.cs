using System;
using System.Text;

public static class SoundCloudPlaylistHelper
{
	public const string DefaultPlaylistUrl = "https://soundcloud.com/slicemane/sets/night-drive-phonk";

	private const string DefaultEmbedOptions =
		"&color=%23ff5500&auto_play=false&hide_related=false&show_comments=true&show_user=true&show_reposts=false&show_teaser=true&visual=true";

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

	public static string BuildEmbedUrl( string value )
	{
		var normalized = NormalizePlaylistInput( value );
		if ( string.IsNullOrWhiteSpace( normalized ) )
			normalized = DefaultPlaylistUrl;

		if ( normalized.Contains( "w.soundcloud.com/player/", StringComparison.OrdinalIgnoreCase ) )
			return normalized;

		return $"https://w.soundcloud.com/player/?url={Uri.EscapeDataString( normalized )}{DefaultEmbedOptions}";
	}

	public static string BuildWidgetPageUrl( string value )
	{
		var embedUrl = BuildEmbedUrl( value );
		var html = $$"""
<!doctype html>
<html>
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<style>
html,body{
	margin:0;
	padding:0;
	width:100%;
	height:100%;
	background:transparent;
	overflow:hidden;
	font-family:Arial,sans-serif;
}
body{
	display:flex;
}
.shell{
	display:flex;
	width:100%;
	height:100%;
	background:rgba(10,18,28,.94);
	border:1px solid rgba(255,255,255,.08);
	border-radius:10px;
	overflow:hidden;
	box-sizing:border-box;
}
.player-wrap{
	flex:1 1 auto;
	min-width:0;
	height:100%;
}
#sc-widget{
	width:100%;
	height:100%;
	border:0;
	display:block;
}
.volume-wrap{
	width:44px;
	flex:0 0 44px;
	border-left:1px solid rgba(255,255,255,.08);
	background:rgba(0,0,0,.22);
	display:flex;
	align-items:center;
	justify-content:center;
}
.volume-stack{
	display:flex;
	flex-direction:column;
	align-items:center;
	justify-content:center;
	gap:10px;
	height:100%;
}
.volume-label{
	font-size:10px;
	font-weight:700;
	letter-spacing:1px;
	color:#97a2ad;
}
.range-shell{
	width:20px;
	height:120px;
	display:flex;
	align-items:center;
	justify-content:center;
}
#volume{
	width:120px;
	margin:0;
	transform:rotate(-90deg);
	accent-color:#ff5500;
}
</style>
</head>
<body>
<div class="shell">
	<div class="player-wrap">
		<iframe id="sc-widget" scrolling="no" frameborder="no" allow="autoplay" src="{{embedUrl}}"></iframe>
	</div>
	<div class="volume-wrap">
		<div class="volume-stack">
			<div class="volume-label">VOL</div>
			<div class="range-shell">
				<input id="volume" type="range" min="0" max="100" step="1" value="65" />
			</div>
		</div>
	</div>
</div>
<script src="https://w.soundcloud.com/player/api.js"></script>
<script>
const storageKey = "xproject.soundcloud.volume";
const iframe = document.getElementById("sc-widget");
const slider = document.getElementById("volume");
const widget = SC.Widget(iframe);
let lastVolume = parseInt(localStorage.getItem(storageKey) || "65", 10);
if (Number.isNaN(lastVolume)) lastVolume = 65;
slider.value = String(lastVolume);
function applyVolume(){
	const value = parseInt(slider.value || "65", 10);
	if (Number.isNaN(value)) return;
	try { widget.setVolume(value); } catch (e) {}
}
widget.bind(SC.Widget.Events.READY, function(){
	applyVolume();
});
widget.bind(SC.Widget.Events.PLAY, function(){
	applyVolume();
});
slider.addEventListener("input", function(){
	localStorage.setItem(storageKey, slider.value);
	applyVolume();
});
</script>
</body>
</html>
""";

		return $"data:text/html;base64,{Convert.ToBase64String( Encoding.UTF8.GetBytes( html ) )}";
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
