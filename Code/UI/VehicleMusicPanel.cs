using System;
using System.Linq;
using VeloxNeo.Driving;
using Sandbox;
using Sandbox.UI;

namespace Sandbox.UI;

/// <summary>
/// Плеер над панелью SPEED: работает исключительно через f4menu-web обертку.
/// </summary>
[Title( "SoundCloud HUD" )]
[Category( "UI" )]
[Icon( "music_note" )]
public sealed class VehicleMusicPanel : Component
{
	[Property] public string DefaultPlaylistUrl { get; set; } = SoundCloudPlaylistHelper.DefaultPlaylistUrl;

	/// <summary>
	/// Базовый URL f4menu-web.
	/// </summary>
	[Property] public string WebPlayerBaseUrl { get; set; } = "https://f4menu-web-production.up.railway.app";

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
	/// В игре жмёшь стрелку вниз — f4menu-web получает <c>#sbox-sctoggle=N</c> → <c>widget.toggle()</c> (play/pause).
	/// </summary>
	[Property] public bool BridgeDownArrowToToggle { get; set; } = true;

	/// <summary> LEFT/RIGHT в игре → <c>widget.prev()</c> / <c>widget.next()</c> через hash-мост. </summary>
	[Property] public bool BridgeArrowKeysToNextPrev { get; set; } = true;

	/// <summary> Колесо мыши → <c>widget.setVolume(N)</c> через hash-мост. Вне тюншопа — всегда; в тюншопе — только с раскрытым плеером (M). Свернутый плеер: колесо уходит на зум орбиты. </summary>
	[Property] public bool BridgeMouseWheelToVolume { get; set; } = true;

	/// <summary> Шаг изменения громкости за один тик колеса (0-100). </summary>
	[Property] public float VolumeWheelStep { get; set; } = 5f;

	/// <summary> Если за это время не пришёл первый кадр текстуры — прогрев по таймеру. </summary>
	[Property] public float WebWarmupFallbackSeconds { get; set; } = 3f;

	private WebPanel _web;
	private bool _visible;
	private bool _interactive;
	private bool _mouseHeld;
	private string _loadedUrl;
	private long _bridgeNonce;

	/// <summary> Прогрев WebSurface после первого кадра текстуры (или фолбэк по времени). </summary>
	private bool _webWarmupDone;
	private bool _warmupAwaitingTexture;
	private TimeSince _warmupPendingSince;
	private WebSurface _warmupTextureHookSurface;
	private WebSurface.TextureChangedDelegate _warmupTextureDelegate;

	private Sandbox.Driving.VehicleRadio _activeRadio;

	private float _currentVolume = 30f;
	private string _lastSyncTitle;
	private bool _shouldAutoplayOnWarmup;
	private bool _scWidgetReady;

	private static bool _scDebug;

	private int _lastPlayerCount = -1;

	private bool _wasInVehicle;

	[ConCmd( "scdebug", Help = "Toggle SoundCloud/scoreboard debug. Developer only." )]
	public static void ConCmdScDebug( int level = 1 )
	{
		if ( !XAdmin.IsDeveloper( Connection.Local ) )
		{
			Log.Warning( "scdebug: developer access required" );
			return;
		}

		_scDebug = level > 0;
		ScoreboardHandler.SetDebugMode( _scDebug );
		Log.Info( $"[SC] debug {(_scDebug ? "ON" : "OFF")}" );
	}

	public static bool IsScDebug => _scDebug;
	private static void ScLog( string msg ) { if ( _scDebug ) Log.Info( $"[SC] {msg}" ); }

	protected override void OnStart()
	{
		if ( Scene.IsEditor )
			return;
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor )
			return;

		var localPlayerDead = IsLocalPlayerDead();
		var currentPlayers = Scene.GetAll<Player>().Count();
		if ( _lastPlayerCount != -1 && currentPlayers > _lastPlayerCount )
		{
			BridgeClientConnected();
		}
		_lastPlayerCount = currentPlayers;

		var inVehicle = TryGetLocalChair( out var chair );
		Sandbox.Driving.VehicleRadio currentRadio = null;

		if ( inVehicle )
		{
			currentRadio = chair.GameObject.Components.GetInAncestorsOrSelf<Sandbox.Driving.VehicleRadio>();
			
			// Only allow the music panel if the local player owns the vehicle
			if ( currentRadio.IsValid() && currentRadio.GameObject.Network.Owner != Connection.Local )
			{
				inVehicle = false;
			}
		}

		// Don't start the web player (and its music) until the local player has entered a valid vehicle at least once.
		if ( _activeRadio is null && !inVehicle )
			return;

		EnsureWeb();
		if ( _web is null || !_web.IsValid() )
			return;

		if ( localPlayerDead )
		{
			TeardownWebPanelCompletely( "local player dead" );
			TuneshopTuneSession.SetOrbitMouseWheelDeferToMusicVolume( false );
			return;
		}

		if ( inVehicle )
		{
			_wasInVehicle = true;

			// Если мы сели в ДРУГУЮ машину (и у нас уже есть активное радио, но это другое) — убиваем старый веб-плеер
			if ( IsActiveRadioAlive() && _activeRadio != currentRadio )
			{
				TeardownWebPanelCompletely( "switched to another vehicle" );
				EnsureWeb();
			}

			_activeRadio = currentRadio;

			if ( !_visible )
			{
				ScLog( $"panel shown — entered vehicle ({DescribeRadio( currentRadio )})" );
				_visible = true;
				_web.Style.Display = DisplayMode.Flex;
				// Take surface out of background mode immediately so JS can run and SC widget can initialize.
				if ( _web.Surface != null )
					_web.Surface.InBackgroundMode = false;
				// RequestWarmupAfterWebLoad();  // warmup disabled for testing
				BridgeMute( false );

				if ( _scWidgetReady )
					_ = DelayedPlayIfPaused();
				else
					_shouldAutoplayOnWarmup = true;
			}
		}
		else
		{
			if ( !IsActiveRadioAlive() )
			{
				TeardownWebPanelCompletely( DescribeRadioDeadReason() );
				_wasInVehicle = false;
				TuneshopTuneSession.SetOrbitMouseWheelDeferToMusicVolume( false );
				return;
			}

			if ( _wasInVehicle )
			{
				_wasInVehicle = false;
				HideWebPanelForVehicleExit();
			}

			// WebPanel живёт в фоне для плейлиста 3D-радио; ввод (стрелки/колесо) только в салоне.
			if ( _web is not null && _web.IsValid() )
			{
				RefreshUrl();
				TickSyncFromWeb();
			}
			TuneshopTuneSession.SetOrbitMouseWheelDeferToMusicVolume( false );
			return;
		}

		RefreshUrl();

		if ( Input.Pressed( "VehicleMusicToggle" ) )
		{
			_interactive = !_interactive;
			ApplyPointer();
		}

		// TickWebWarmup();  // warmup disabled for testing — InBackgroundMode is now set immediately on entry

		if ( BridgeDownArrowToToggle && !IsPlaylistPromptOpen && Input.Keyboard.Pressed( "DOWNARROW" ) && !OtherUiBlocksMusicBridge() )
		{
			BridgeToggle( "downarrow" );
		}

		if ( BridgeArrowKeysToNextPrev && !IsPlaylistPromptOpen )
			TickArrowBridge();

		if ( BridgeMouseWheelToVolume && !IsPlaylistPromptOpen && (!TuneshopTuneSession.IsActive || _interactive) )
			TickWheelVolumeBridge();

		TickSyncFromWeb();

		TuneshopTuneSession.SetOrbitMouseWheelDeferToMusicVolume( TuneshopTuneSession.IsActive && _interactive );

		Layout();
	}

	private void TickSyncFromWeb()
	{
		var surface = _web?.Surface;
		if ( surface is null ) return;

		var title = surface.PageTitle;
		if ( string.IsNullOrEmpty( title ) ) return;
		if ( title == _lastSyncTitle ) return;
		_lastSyncTitle = title;

		if ( title == "SC_READY" )
		{
			_scWidgetReady = true;
			ScLog( "SC_READY received — widget initialized" );
			
			// Отправляем фейковый клик, чтобы обойти Chromium Autoplay Policy
			surface.TellMouseMove( new Vector2( 1, 1 ) );
			surface.TellMouseButton( MouseButtons.Left, true );
			surface.TellMouseButton( MouseButtons.Left, false );
			
			if ( !_webWarmupDone )
				RunWebWarmup( surface );
			else if ( _shouldAutoplayOnWarmup )
			{
				_shouldAutoplayOnWarmup = false;
				_ = DelayedPlayIfPaused();
			}
			return;
		}

		var radio = GetCurrentVehicleRadio();
		if ( !radio.IsValid() ) return;
		if ( radio.GameObject.Network.Owner != Connection.Local ) return;

		if ( title.StartsWith( "SC_TRACK:" ) )
		{
			try
			{
				var data = System.Text.Json.JsonSerializer.Deserialize<ScTrackData>( title.Substring( 9 ) );
				if ( data != null && !string.IsNullOrWhiteSpace( data.trackUrl ) )
				{
					ScLog( $"[SC_TRACK] Received | track={data.trackUrl} | time={data.currentTime:F2}s" );
					_currentVolume = Math.Clamp( data.volume, 0f, 100f );
					radio.OnTrackChanged( data.trackUrl, data.playlistUrl ?? "", WebPlayerBaseUrl, data.currentTime );
					radio.OnStateChanged( data.playing, _currentVolume );
				}
			}
			catch { }
		}
		else if ( title.StartsWith( "SC_STATE:" ) )
		{
			try
			{
				var data = System.Text.Json.JsonSerializer.Deserialize<ScStateData>( title.Substring( 9 ) );
				if ( data != null )
				{
					ScLog( $"[SC_STATE] | playing={data.playing} vol={data.volume:F0}" );
					_currentVolume = Math.Clamp( data.volume, 0f, 100f );
					radio.OnStateChanged( data.playing, _currentVolume );
				}
			}
			catch { }
		}
		else if ( title.StartsWith( "SC_SEEK:" ) )
		{
			try
			{
				var data = System.Text.Json.JsonSerializer.Deserialize<ScSeekData>( title.Substring( 8 ) );
				if ( data != null )
				{
					ScLog( $"[SC_SEEK] Received | time={data.currentTime:F2}s" );
					radio.OnSeekRequested( data.currentTime );
				}
			}
			catch { }
		}
		else if ( title.StartsWith( "SC_LOG:" ) )
		{
			ScLog( title.Substring( 7 ) );
		}
	}

	private sealed class ScTrackData
	{
		public string trackUrl { get; set; }
		public string playlistUrl { get; set; }
		public bool playing { get; set; }
		public float volume { get; set; }
		public float currentTime { get; set; }
	}

	private sealed class ScStateData
	{
		public bool playing { get; set; }
		public float volume { get; set; }
	}

	private sealed class ScSeekData
	{
		public float currentTime { get; set; }
	}

	protected override void OnDestroy()
	{
		UnsubscribeWarmupTextureHook();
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

	private static bool TryGetLocalChair( out BaseChair chair )
	{
		chair = null;
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return false;

		var pc = scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		if ( !pc.IsValid() )
			return false;

		chair = scene.GetAll<BaseChair>().FirstOrDefault( x =>
			x is not SurfaceSitChair
			&& x.IsOccupied
			&& x.GetOccupant() == pc
			&& x.GameObject.Components.GetInAncestorsOrSelf<Sandbox.Driving.VehicleRadio>().IsValid() );
		return chair is { IsValid: true };
	}

	private static bool IsLocalPlayerDead()
	{
		var player = Player.FindLocalPlayer();
		return player.IsValid() && player.Health <= 0f;
	}

	public bool IsMusicPanelVisible => _visible;
	public bool IsMusicPanelInteractive => _interactive;
	public bool IsPlaylistPromptOpen { get; set; }

	public float MusicHintLeft { get; private set; }
	public float MusicHintTop { get; private set; }
	public float MusicHintWidth { get; private set; }
	public float MusicPanelLeft { get; private set; }
	public float MusicPanelTop { get; private set; }
	public float MusicPanelHeight { get; private set; }

	private void Layout()
	{
		if ( _web is null )
			return;

		LayoutAboveSpeed();
	}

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

		float musicBottomY = VeloxNeoDriveTuneHud.TuneHud != 0
			? bottomRight.y - gapPx
			: speedTopY - gapPx - extraPx;
		float topPx = musicBottomY - heightPx;

		var sz = Screen.Size;
		float rightEdgePx = sz.x - RightEdgeInsetHudUnits * hudScale;
		float leftPx = rightEdgePx - widthPx;

		_web.Style.Left = leftPx * s;
		_web.Style.Top = topPx * s;
		_web.Style.Width = widthPx * s;
		_web.Style.Height = heightPx * s;
		_web.Style.Opacity = _interactive ? 1f : InactiveOpacity;

		MusicHintLeft = leftPx * s;
		MusicHintWidth = widthPx * s;
		MusicHintTop = topPx * s - 40f; 
		MusicPanelLeft = leftPx * s;
		MusicPanelTop = topPx * s;
		MusicPanelHeight = heightPx * s;
	}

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

		var isForward = Input.Down( "Forward" );
		var isBackward = Input.Down( "Backward" );
		throttle = Math.Max( isForward ? 1f : 0f, Input.GetAnalog( InputAnalog.RightTrigger ) );
		brake = Math.Max( isBackward ? 1f : 0f, Input.GetAnalog( InputAnalog.LeftTrigger ) );

		string vehicleGear = null;
		for ( var go = chair.GameObject; go.IsValid(); go = go.Parent )
		{
			if ( go.Components.TryGet<VeloxNeo.VeloxNeoBase>( out var ladaCh ) && ladaCh.IsValid() )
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

	private bool IsActiveRadioAlive()
	{
		if ( _activeRadio is null || !_activeRadio.IsValid() )
			return false;

		return _activeRadio.GameObject.IsValid();
	}

	/// <summary> Спрятать 2D UI при выходе из машины; WebPanel остаётся для фонового плейлиста и 3D-радио. </summary>
	private void HideWebPanelForVehicleExit()
	{
		ScLog( $"panel hidden — exited vehicle ({DescribeRadio( _activeRadio )}), 2D muted, web kept for 3D" );
		_visible = false;
		_interactive = false;
		IsPlaylistPromptOpen = false;

		if ( _web is { IsValid: true } )
		{
			_web.Style.Opacity = 0.001f;
			_web.Style.Left = -9999f;
			if ( _web.Surface != null )
				_web.Surface.InBackgroundMode = false;
		}

		ReleaseMouse();
		ApplyPointer();
		BridgeMute( true );
	}

	private static string DescribeRadio( Sandbox.Driving.VehicleRadio radio )
	{
		if ( radio is null || !radio.IsValid() )
			return "no radio";

		var go = radio.GameObject;
		return go.IsValid() ? go.Name : "radio (gameobject gone)";
	}

	private string DescribeRadioDeadReason()
	{
		if ( _activeRadio is null )
			return "active radio cleared — panel killed";

		if ( !_activeRadio.IsValid() )
			return $"radio component destroyed — panel killed (was {DescribeRadio( _activeRadio )})";

		if ( !_activeRadio.GameObject.IsValid() )
			return $"vehicle destroyed — panel killed (was {DescribeRadio( _activeRadio )})";

		return "active radio gone — panel killed";
	}

	private Sandbox.Driving.VehicleRadio GetCurrentVehicleRadio()
	{
		if ( !IsActiveRadioAlive() )
			_activeRadio = null;
		return _activeRadio;
	}

	private void RefreshUrl()
	{
		if ( _web is null )
			return;

		var radio = GetCurrentVehicleRadio();
		var raw = "";

		var pd = PlayerData.For( Connection.Local );
		if ( pd?.IsValid() == true && !string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl ) )
		{
			raw = pd.SoundCloudPlaylistUrl;
		}
		else if ( radio.IsValid() && !string.IsNullOrWhiteSpace( radio.CurrentPlaylistUrl ) )
		{
			raw = radio.CurrentPlaylistUrl;
		}
		else
		{
			raw = DefaultPlaylistUrl;
		}

		var url = SoundCloudPlaylistHelper.BuildWebWrapperUrl( WebPlayerBaseUrl, raw );

		if ( url == _loadedUrl )
			return;

		_loadedUrl = url;
		var initialMute = _visible ? 0 : 1;
		_web.Url = $"{url}#sbox-scmute={initialMute}";
		ResetWebWarmupState();
		// If URL changes while the panel is already visible, the warmup cycle restarts.
		// Mark autoplay so BridgePlayIfPaused fires once the new page warms up.
		if ( _visible )
			_shouldAutoplayOnWarmup = true;
	}

	private void ApplyPointer()
	{
		if ( _web is null )
			return;

		if ( _interactive )
		{
			_web.Style.PointerEvents = PointerEvents.All;
			_web.AcceptsFocus = false;
			if ( !_mouseHeld )
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_mouseHeld = true;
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
		if ( scene.GetAllComponents<Sandbox.UI.Minimap>().Any( x => x is { IsValid: true } && x.IsExpanded ) )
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
		if ( scene.GetAllComponents<Minimap>().Any( x => x is { IsValid: true } && x.IsExpanded ) )
			return true;
		return false;
	}

	private void BridgeToggle( string source )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		ScLog( $"toggle bridge fired [{source}] → #sbox-sctoggle={_bridgeNonce}" );
		_web.Url = $"{baseUrl}#sbox-sctoggle={_bridgeNonce}";
	}

	private void BridgePlay( string source )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		ScLog( $"play bridge fired [{source}] → #sbox-scplay={_bridgeNonce}" );
		_web.Url = $"{baseUrl}#sbox-scplay={_bridgeNonce}";
	}

	private void BridgePlayIfPaused()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		ScLog( $"playifpaused bridge → #sbox-scplayifpaused={_bridgeNonce}" );
		_web.Url = $"{baseUrl}#sbox-scplayifpaused={_bridgeNonce}";
	}

	private async System.Threading.Tasks.Task DelayedPlayIfPaused()
	{
		// Даем браузеру долю секунды, чтобы он успел получить и обработать предыдущий хеш (например, снятие мута)
		await System.Threading.Tasks.Task.Delay( 100 );
		BridgePlayIfPaused();
	}

	private void ResetWebWarmupState()
	{
		UnsubscribeWarmupTextureHook();
		_webWarmupDone = false;
		_warmupAwaitingTexture = true;
		_warmupPendingSince = 0;
		_scWidgetReady = false;
		_lastSyncTitle = null;
	}

	private void RequestWarmupAfterWebLoad()
	{
		if ( _webWarmupDone )
			return;
		_warmupAwaitingTexture = true;
		_warmupPendingSince = 0;
	}

	private void UnsubscribeWarmupTextureHook()
	{
		if ( _warmupTextureHookSurface is not null && _warmupTextureDelegate is not null )
			_warmupTextureHookSurface.OnTexture -= _warmupTextureDelegate;
		_warmupTextureHookSurface = null;
		_warmupTextureDelegate = null;
	}

	private void TickWebWarmup()
	{
		if ( _webWarmupDone || !_warmupAwaitingTexture || _web is null || !_web.IsValid() )
			return;

		var surface = _web.Surface;
		if ( surface is null )
			return;

		TrySubscribeWarmupTextureHook( surface );

		if ( _webWarmupDone )
			return;

		// Fallback: if OnTexture never arrived (e.g. fired before we subscribed), force warmup after timeout.
		if ( _warmupPendingSince > WebWarmupFallbackSeconds )
		{
			ScLog( $"warmup fallback fired after {_warmupPendingSince:F1}s (OnTexture never arrived)" );
			_warmupPendingSince = 0;
			RunWebWarmup( surface );
		}
	}

	private void TrySubscribeWarmupTextureHook( WebSurface surface )
	{
		if ( _warmupTextureHookSurface == surface && _warmupTextureDelegate is not null )
			return;
		UnsubscribeWarmupTextureHook();
		_warmupTextureHookSurface = surface;
		_warmupTextureDelegate = ( _, _ ) =>
		{
			if ( _webWarmupDone || !_warmupAwaitingTexture )
				return;
			var s = _web?.Surface;
			if ( s is null || !_web.IsValid() )
				return;

			ScLog( "OnTexture fired (first texture frame) — running warmup" );
			RunWebWarmup( s );
		};
		surface.OnTexture += _warmupTextureDelegate;
	}

	private void RunWebWarmup( WebSurface surface )
	{
		UnsubscribeWarmupTextureHook();
		_warmupAwaitingTexture = false;
		_webWarmupDone = true;

		surface.InBackgroundMode = false;

		ScLog( "warmup done (surface activated)" );

		// Only autoplay when SC widget is confirmed ready via SC_READY signal.
		// If widget isn't ready yet, SC_READY will trigger BridgePlayIfPaused when it arrives.
		if ( _shouldAutoplayOnWarmup && _scWidgetReady )
		{
			_shouldAutoplayOnWarmup = false;
			_ = DelayedPlayIfPaused();
		}
	}

	private void TeardownWebPanelCompletely( string reason )
	{
		ScLog( $"panel killed — {reason} ({DescribeRadio( _activeRadio )})" );
		UnsubscribeWarmupTextureHook();
		ReleaseMouse();
		_visible = false;
		_interactive = false;
		IsPlaylistPromptOpen = false;
		_web?.Delete();
		_web = null;
		_loadedUrl = null;
		_bridgeNonce = 0;
		_webWarmupDone = false;
		_warmupAwaitingTexture = false;
		_warmupPendingSince = 0;
		_scWidgetReady = false;
		_activeRadio = null;
		_wasInVehicle = false;
		_lastSyncTitle = null;
		_shouldAutoplayOnWarmup = false;
	}

	private void TickArrowBridge()
	{
		if ( _web is null || !_web.IsValid() || OtherUiBlocksMusicBridge() )
			return;

		if ( Input.Keyboard.Pressed( "LEFTARROW" ) )
		{
			BridgePrev();
		}
		else if ( Input.Keyboard.Pressed( "RIGHTARROW" ) )
		{
			BridgeNext();
		}
	}

	private void BridgeNext()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		ScLog( "→ sbox-scnext" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scnext={_bridgeNonce}";
	}

	private void BridgePrev()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		ScLog( "→ sbox-scprev" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scprev={_bridgeNonce}";
	}

	private void TickWheelVolumeBridge()
	{
		if ( OtherUiBlocksMusicBridge() )
			return;

		var wheel = Input.MouseWheel.y;
		if ( wheel == 0f )
			return;

		_currentVolume = Math.Clamp( _currentVolume + Math.Sign( wheel ) * VolumeWheelStep, 0f, 100f );
		BridgeVolume( (int)_currentVolume );
	}

	private void BridgeVolume( int vol )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scvolume={vol}&n={_bridgeNonce}";
	}

	/// <summary> Seek the SoundCloud widget to the start of the track (host hash bridge → f4menu-web). </summary>
	public void BridgeSeekToStart()
	{
		// sbox-scseek with a large negative delta: Math.max(0, currentPos + delta) = 0.
		// This uses the existing seek bridge that is already live in production f4menu-web.
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scseek=-9999999&n={_bridgeNonce}";
	}

	private void BridgeSeekToMs( int positionMs )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scseekto={positionMs}&n={_bridgeNonce}";
	}

	private void BridgeClientConnected()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		ScLog( "→ sbox-scclientconnect" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scclientconnect={_bridgeNonce}";
		BridgeMute( !_visible );
	}

	private void BridgeMute( bool mute )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scmute={(mute ? 1 : 0)}&n={_bridgeNonce}";
	}
}

