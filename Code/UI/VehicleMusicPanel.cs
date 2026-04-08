using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Sandbox.UI;

/// <summary>
/// Плеер над панелью SPEED: прямой w.soundcloud.com или f4menu-web (<c>?mode=soundcloud</c>) — одно и то же место и размер.
/// </summary>
[Title( "SoundCloud HUD" )]
[Category( "UI" )]
[Icon( "music_note" )]
public sealed class VehicleMusicPanel : Component
{
	[Property] public string DefaultPlaylistUrl { get; set; } = SoundCloudPlaylistHelper.DefaultPlaylistUrl;

	/// <summary>
	/// Базовый URL f4menu-web (без хвоста). Если задан — плеер грузится как <c>?mode=soundcloud&amp;player=...</c> (iframe + хоткеи на сайте).
	/// Пусто — прямой URL w.soundcloud.com в WebPanel.
	/// </summary>
	[Property] public string WebPlayerBaseUrl { get; set; } = "https://f4menu-web-production.up.railway.app";

	[Property] public string ToggleKey { get; set; } = "M";

	[Property] public float WidthHudUnits { get; set; } = HudPainterExtensions.RightHudPanelWidthUnits;

	/// <summary> Высота (юниты HUD), когда плеер не в фокусе (M не нажат, клик по плееру выкл). </summary>
	[Property] public float HeightHudUnitsCollapsed { get; set; } = 120f;

	/// <summary> Высота (юниты HUD), когда плеер активен и в фокусе (после M). </summary>
	[Property] public float HeightHudUnitsFocused { get; set; } = 500f;

	[Property] public float RightEdgeInsetHudUnits { get; set; } = HudPainterExtensions.RightHudPanelRightInsetUnits;

	/// <summary> Доп. сдвиг вверх (+) или вниз (−) в юнитах HUD. </summary>
	[Property] public float ExtraVerticalOffsetHudUnits { get; set; } = 0f;

	[Property] public float InactiveOpacity { get; set; } = 0.9f;

	/// <summary>
	/// В игре жмёшь стрелку вниз — в WebPanel уходит пробел (play/pause в SoundCloud), без фокуса на вебе.
	/// </summary>
	[Property] public bool BridgeDownArrowToSpaceInWeb { get; set; } = true;

	private WebPanel _web;
	private bool _visible;
	private bool _interactive;
	private bool _mouseHeld;
	private string _loadedUrl;
	private long _bridgeNonce;

	protected override void OnStart()
	{
		if ( Scene.IsEditor )
			return;
		EnsureWeb();
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor )
			return;

		EnsureWeb();
		if ( _web is null || !_web.IsValid() )
			return;

		var inVehicle = IsLocalInVehicleSeat();

		if ( !inVehicle )
		{
			if ( _visible )
			{
				_visible = false;
				_interactive = false;
				ReleaseMouse();
				_web.Style.Display = DisplayMode.None;
				ApplyPointer();
			}
			return;
		}

		if ( !_visible )
		{
			_visible = true;
			_web.Style.Display = DisplayMode.Flex;
		}

		RefreshUrl();

		if ( !string.IsNullOrWhiteSpace( ToggleKey ) && Input.Keyboard.Pressed( ToggleKey ) )
		{
			_interactive = !_interactive;
			ApplyPointer();
		}

		if ( BridgeDownArrowToSpaceInWeb && Input.Keyboard.Pressed( "DOWNARROW" ) && !OtherUiBlocksMusicBridge() )
			InjectSpaceIntoMusicWebSurface();

		Layout();
	}

	protected override void OnDestroy()
	{
		ReleaseMouse();
		_web?.Delete();
		_web = null;
		base.OnDestroy();
	}

	private void EnsureWeb()
	{
		if ( _web is not null && _web.IsValid() )
			return;

		var screen = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
		if ( screen is null )
			return;

		_web = new WebPanel();
		_web.Parent = screen.GetPanel();
		_web.Style.Position = PositionMode.Absolute;
		_web.Style.ZIndex = 600;
		_web.Style.Display = DisplayMode.None;
		ApplyPointer();
	}

	private static bool IsLocalInVehicleSeat()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return false;

		var pc = scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !pc.IsValid() )
			return false;

		return scene.GetAll<BaseChair>().Any( x => x.IsOccupied && x.GetOccupant() == pc );
	}

	private bool UsesWebWrapper => !string.IsNullOrWhiteSpace( WebPlayerBaseUrl );

	private void Layout()
	{
		if ( _web is null )
			return;

		LayoutAboveSpeed();
	}

	/// <summary> Над панелью SPEED — и для прямого embed, и для f4menu-web. </summary>
	private void LayoutAboveSpeed()
	{
		float s = _web.ScaleFromScreen;
		if ( s <= 0f || float.IsNaN( s ) )
			s = 1f;

		_web.Style.ZIndex = 600;

		float hudScale = Hud.Scale;
		float widthPx = WidthHudUnits * hudScale;
		float heightUnits = _interactive ? HeightHudUnitsFocused : HeightHudUnitsCollapsed;
		float heightPx = heightUnits * hudScale;

		GetSpeedHudAnchorInputs( out var throttle, out var brake, out var gearRpmRowH );

		float jobRowBottomY = HudPainterExtensions.GetDefaultJobRowBottomScreenY();
		float anchorY = HudPainterExtensions.GetRightHudColumnAnchorYForJobBottomAligned( jobRowBottomY, throttle, brake );
		var bottomRight = new Vector2( Screen.Size.x - RightEdgeInsetHudUnits * hudScale, anchorY );

		float speedTopY = HudPainterExtensions.GetSpeedMainPanelTopScreenY( bottomRight, throttle, brake, gearRpmRowH );
		float gapPx = HudPainterExtensions.HudStackGapUnits * hudScale;
		float extraPx = ExtraVerticalOffsetHudUnits * hudScale;

		float musicBottomY = speedTopY - gapPx - extraPx;
		float topPx = musicBottomY - heightPx;

		var sz = Screen.Size;
		float rightEdgePx = sz.x - RightEdgeInsetHudUnits * hudScale;
		float leftPx = rightEdgePx - widthPx;

		_web.Style.Left = leftPx * s;
		_web.Style.Top = topPx * s;
		_web.Style.Width = widthPx * s;
		_web.Style.Height = heightPx * s;
		_web.Style.Opacity = _interactive ? 1f : InactiveOpacity;
	}

	/// <summary> Те же входы, что <see cref="Player.DrawSpeed"/> для выравнивания столбца. </summary>
	private void GetSpeedHudAnchorInputs( out float? throttle, out float? brake, out float gearRpmRowH )
	{
		throttle = null;
		brake = null;
		gearRpmRowH = 0f;

		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return;

		var pc = scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !pc.IsValid() )
			return;

		var chair = scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		if ( !chair.IsValid() )
			return;

		var isForward = Input.Down( "Forward" ) || Input.Down( "forward" ) || Input.Down( "moveforward" );
		var isBackward = Input.Down( "Backward" ) || Input.Down( "backward" ) || Input.Down( "back" ) || Input.Down( "moveback" );
		throttle = Math.Max( isForward ? 1f : 0f, Input.GetAnalog( InputAnalog.RightTrigger ) );
		brake = Math.Max( isBackward ? 1f : 0f, Input.GetAnalog( InputAnalog.LeftTrigger ) );

		string vehicleGear = null;
		for ( var go = chair.GameObject; go.IsValid(); go = go.Parent )
		{
			if ( go.Components.TryGet<SimDrive.DriveChassisBase>( out var simCh ) && simCh.IsValid() )
			{
				if ( simCh.Engine is { IsValid: true } && simCh.Transmission is { IsValid: true } )
					vehicleGear = simCh.Transmission.GearName;
				break;
			}

			if ( go.Components.TryGet<Lada2108.Lada2108Base>( out var ladaCh ) && ladaCh.IsValid() )
			{
				if ( ladaCh.Engine is { IsValid: true } && ladaCh.Transmission is { IsValid: true } )
					vehicleGear = ladaCh.Transmission.GearName;
				break;
			}
		}

		float scale = Hud.Scale;
		if ( vehicleGear != null )
			gearRpmRowH = 40f * scale + 4f * scale;
	}

	private void RefreshUrl()
	{
		if ( _web is null )
			return;

		var pd = PlayerData.For( Connection.Local );
		var raw = pd?.IsValid() == true && !string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl )
			? pd.SoundCloudPlaylistUrl
			: DefaultPlaylistUrl;

		var url = UsesWebWrapper
			? SoundCloudPlaylistHelper.BuildWebWrapperUrl( WebPlayerBaseUrl, raw )
			: SoundCloudPlaylistHelper.BuildPlayerUrl( raw );

		if ( url == _loadedUrl )
			return;

		_loadedUrl = url;
		_web.Url = url;
	}

	private void ApplyPointer()
	{
		if ( _web is null )
			return;

		if ( _interactive )
		{
			_web.Style.PointerEvents = PointerEvents.All;
			_web.AcceptsFocus = true;
			if ( !_mouseHeld )
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_mouseHeld = true;
				_web.Focus();
			}
		}
		else
		{
			_web.Style.PointerEvents = PointerEvents.None;
			_web.AcceptsFocus = false;
			ReleaseMouse();
		}
	}

	private void ReleaseMouse()
	{
		if ( !_mouseHeld )
			return;
		_mouseHeld = false;
		InputFocus.Clear();
		if ( !OtherUiWantsMouse() )
			Mouse.Visibility = MouseVisibility.Auto;
	}

	private static bool OtherUiWantsMouse()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return false;
		if ( scene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;
		if ( scene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;
		return false;
	}

	private bool OtherUiBlocksMusicBridge()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return true;
		if ( scene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;
		if ( scene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;
		return false;
	}

	/// <summary>
	/// Без рефлексии (whitelist): f4menu-web — фрагмент URL; прямой embed — <see cref="WebSurface.TellChar"/>.
	/// </summary>
	private void InjectSpaceIntoMusicWebSurface()
	{
		if ( _web is null || !_web.IsValid() )
			return;

		if ( UsesWebWrapper )
		{
			if ( string.IsNullOrEmpty( _loadedUrl ) )
				return;
			var baseUrl = _loadedUrl.Split( '#' )[0];
			_bridgeNonce++;
			_web.Url = $"{baseUrl}#sbox-sctoggle={_bridgeNonce}";
			return;
		}

		var surface = _web.Surface;
		if ( surface is null )
			return;
		// TellChar(uint codePoint, KeyboardModifiers) — пробел U+0020
		surface.TellChar( 32u, KeyboardModifiers.None );
	}
}
