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
	/// В игре жмёшь стрелку вниз — f4menu-web получает <c>#sbox-sctoggle=N</c> → <c>widget.toggle()</c> (play/pause).
	/// </summary>
	[Property] public bool BridgeDownArrowToToggle { get; set; } = true;

	/// <summary> LEFT/RIGHT в игре → <c>widget.prev()</c> / <c>widget.next()</c> через hash-мост. </summary>
	[Property] public bool BridgeArrowKeysToNextPrev { get; set; } = true;

	/// <summary> Колесо мыши → <c>widget.setVolume(N)</c> через hash-мост (работает и без interactive mode). </summary>
	[Property] public bool BridgeMouseWheelToVolume { get; set; } = true;

	/// <summary> Шаг изменения громкости за один тик колеса (0-100). </summary>
	[Property] public float VolumeWheelStep { get; set; } = 5f;

	/// <summary> Если за это время не пришёл первый кадр текстуры — прогрев по таймеру (повторный показ панели без перезагрузки). </summary>
	[Property] public float WebWarmupFallbackSeconds { get; set; } = 2f;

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

	private bool _wasInVehicleLastFrame;
	private GameObject _chairGoWhenSeated;

	private Sandbox.Driving.VehicleRadio _activeRadio;
	private string _lastKnownPlaylistUrl;

	private float _currentVolume = 30f;

	/// <summary> Оценочное состояние: играет ли музыка прямо сейчас (C#-сторона, не из виджета). </summary>
	private bool _isPlaying;

	/// <summary>
	/// Юзер явно нажал паузу и вышел из машины — не возобновлять автоматически при посадке.
	/// Сбрасывается когда юзер сам нажимает play (DOWNARROW или NEXT/PREV).
	/// </summary>
	private bool _userStoppedMusic;

	/// <summary> После первого warmup через 2 секунды дергаем тот же toggle-мост, что и DOWNARROW. </summary>
	private bool _warmupTogglePending;
	private TimeSince _warmupToggleSince;
	private const float WarmupToggleDelaySeconds = 2f;

	private static bool _scDebug;

	[ConCmd( "scdebug" )]
	public static void ConCmdScDebug( int level = 1 )
	{
		_scDebug = level > 0;
		Log.Info( $"[SC] debug {(_scDebug ? "ON" : "OFF")}" );
	}

	private static void ScLog( string msg ) { if ( _scDebug ) Log.Info( $"[SC] {msg}" ); }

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

		var inVehicle = TryGetLocalChair( out var chair );
		var wasInVehicle = _wasInVehicleLastFrame;

		if ( inVehicle )
		{
			var currentRadio = chair.GameObject.Components.GetInAncestorsOrSelf<Sandbox.Driving.VehicleRadio>();
			
			// Если мы сели в ДРУГУЮ машину (и у нас уже есть активное радио, но это другое) — убиваем старый веб-плеер
			if ( _activeRadio.IsValid() && _activeRadio != currentRadio )
			{
				TeardownWebPanelCompletely();
				EnsureWeb(); // Пересоздаем чистый плеер
			}
			
			_activeRadio = currentRadio;

			// Make this radio owned by the local player so RPCs work for him
			if ( currentRadio.IsValid() && currentRadio.GameObject.Network.Owner != Connection.Local )
			{
				currentRadio.SetOwner( Connection.Local );
			}
		}
		else
		{
			if ( _visible )
			{
				var chairDestroyed = wasInVehicle && _chairGoWhenSeated is not null && !_chairGoWhenSeated.IsValid();
				if ( chairDestroyed )
				{
					TeardownWebPanelCompletely();
				}
				else
				{
					// Оставляем 2D-плеер жить в фоне (он полностью без звука),
					// чтобы он продолжал переключать треки из плейлиста для 3D-радио.
					_visible = false;
					_interactive = false;
					IsPlaylistPromptOpen = false;
					_warmupTogglePending = false;
					_web.Style.Opacity = 0.001f;
					_web.Style.Left = -9999f;
					if ( _web.Surface != null ) _web.Surface.InBackgroundMode = false;
					ReleaseMouse();
					ApplyPointer();
				}
			}

			_chairGoWhenSeated = null;
			_wasInVehicleLastFrame = false;
			return;
		}

		_chairGoWhenSeated = chair.GameObject;
		_wasInVehicleLastFrame = true;

		var enteredVehicle = !_visible;
		if ( enteredVehicle )
		{
			_visible = true;
			_web.Style.Display = DisplayMode.Flex;
			// При входе в машину 2D-плеер должен играть громко — не нужно unmute
		}

		RefreshUrl();

		if ( enteredVehicle && !_webWarmupDone )
		{
			RequestWarmupAfterWebLoad();
			ScLog( "entered vehicle → warmup requested (no custom autoplay)" );
		}

		if ( enteredVehicle )
		{
			if ( _userStoppedMusic )
			{
				Log.Info( "[SC] entered vehicle → autoplay skipped (user stopped music)" );
			}
			else if ( _webWarmupDone )
			{
				// Если веб-панель уже была прогрета (мы просто вышли и зашли),
				// сразу отправляем команду Play, без ожидания 2 секунд, чтобы звук не прерывался.
				_isPlaying = true;
				BridgePlay( "entered_vehicle_hot" );
			}
			else
			{
				_warmupTogglePending = true;
				_warmupToggleSince = 0;
				Log.Info( $"[SC] entered vehicle → toggle scheduled in {WarmupToggleDelaySeconds:0.#}s" );
			}
		}

		if ( !string.IsNullOrWhiteSpace( ToggleKey ) && Input.Keyboard.Pressed( ToggleKey ) )
		{
			_interactive = !_interactive;
			ApplyPointer();
		}

		TickWebWarmup();
		TickWarmupToggle();

		if ( BridgeDownArrowToToggle && !IsPlaylistPromptOpen && Input.Keyboard.Pressed( "DOWNARROW" ) && !OtherUiBlocksMusicBridge() )
		{
			// Если сейчас играет — юзер явно ставит на паузу.
			if ( _isPlaying )
				_userStoppedMusic = true;
			else
				_userStoppedMusic = false;
			_warmupTogglePending = false;
			ScLog( "DOWNARROW pressed → toggle bridge requested" );
			_isPlaying = !_isPlaying;
			BridgeToggle( "downarrow" );
		}

		if ( BridgeArrowKeysToNextPrev && !IsPlaylistPromptOpen )
			TickArrowBridge();

		if ( BridgeMouseWheelToVolume && !IsPlaylistPromptOpen )
			TickWheelVolumeBridge();

		TickSyncFromWeb();

		Layout();
	}

	private string _lastSyncTitle;

	private void TickSyncFromWeb()
	{
		var surface = _web?.Surface;
		if ( surface is null ) return;

		var title = surface.PageTitle;
		if ( string.IsNullOrEmpty(title) || !title.StartsWith("SC_SYNC:") ) return;

		if ( title == _lastSyncTitle ) return;
		_lastSyncTitle = title;

		try 
		{
			var json = title.Substring(8);
			var data = System.Text.Json.JsonSerializer.Deserialize<ScSyncData>(json);
			
			var radio = GetCurrentVehicleRadio();
			if ( radio.IsValid() )
			{
				radio.SyncFromWeb( data.url, data.playing, data.time, data.volume, UsesWebWrapper ? WebPlayerBaseUrl : "https://f4menu-web-production.up.railway.app" );
			}
		}
		catch { }
	}

	public class ScSyncData
	{
		public string url { get; set; }
		public bool playing { get; set; }
		public float time { get; set; }
		public float volume { get; set; }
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

		chair = scene.GetAll<BaseChair>().FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == pc );
		return chair is { IsValid: true };
	}

	private bool UsesWebWrapper => !string.IsNullOrWhiteSpace( WebPlayerBaseUrl );

	/// <summary> Для <c>VehicleMusicHint</c>: видна ли панель плеера сейчас. </summary>
	public bool IsMusicPanelVisible => _visible;

	/// <summary> Для <c>VehicleMusicHint</c>: плеер в интерактивном (развёрнутом) режиме. </summary>
	public bool IsMusicPanelInteractive => _interactive;

	/// <summary> Для <c>VehicleMusicHint</c>: открыт ли сейчас попап ввода плейлиста. </summary>
	public bool IsPlaylistPromptOpen { get; set; }

	/// <summary> Позиция хинта (левый верхний угол, в px). Обновляется каждый кадр из Layout. </summary>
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

		MusicHintLeft = leftPx * s;
		MusicHintWidth = widthPx * s;
		MusicHintTop = topPx * s - 40f; // hint height ~34px + 6px gap
		MusicPanelLeft = leftPx * s;
		MusicPanelTop = topPx * s;
		MusicPanelHeight = heightPx * s;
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

	private Sandbox.Driving.VehicleRadio GetCurrentVehicleRadio()
	{
		if ( _activeRadio is not null && !_activeRadio.IsValid() )
			_activeRadio = null;
		return _activeRadio;
	}

	private void RefreshUrl()
	{
		if ( _web is null )
			return;

		var radio = GetCurrentVehicleRadio();
		string raw = "";

		// Приоритет всегда — то, что хранится в самой машине
		if ( radio.IsValid() && !string.IsNullOrWhiteSpace( radio.CurrentPlaylistUrl ) )
		{
			raw = radio.CurrentPlaylistUrl;
		}
		else
		{
			var pd = PlayerData.For( Connection.Local );
			raw = pd?.IsValid() == true && !string.IsNullOrWhiteSpace( pd.SoundCloudPlaylistUrl )
				? pd.SoundCloudPlaylistUrl
				: DefaultPlaylistUrl;

			if ( radio.IsValid() && !string.IsNullOrWhiteSpace( raw ) && radio.CurrentPlaylistUrl != raw )
			{
				radio.LoadSoundCloudUrl( raw, UsesWebWrapper ? WebPlayerBaseUrl : "https://f4menu-web-production.up.railway.app" );
			}
		}

		var url = UsesWebWrapper
			? SoundCloudPlaylistHelper.BuildWebWrapperUrl( WebPlayerBaseUrl, raw )
			: SoundCloudPlaylistHelper.BuildPlayerUrl( raw );

		// Важно: перезагружаем веб-плеер, если плейлист изменился
		if ( url == _loadedUrl && radio.IsValid() && radio.CurrentPlaylistUrl == _lastKnownPlaylistUrl )
			return;

		_lastKnownPlaylistUrl = radio?.CurrentPlaylistUrl ?? raw;

		Log.Info( $"[SC] RefreshUrl → Loading playlist: {raw}" );

		_isPlaying = true;
		_loadedUrl = url;
		_web.Url = url;
		ResetWebWarmupState();
		_userStoppedMusic = false;

		if ( radio.IsValid() )
		{
			radio.LoadSoundCloudUrl( raw, UsesWebWrapper ? WebPlayerBaseUrl : "https://f4menu-web-production.up.railway.app" );
			radio.SetPlaying( true );
		}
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

	/// <summary> f4menu-web: hash-мост → <c>widget.toggle()</c> (play/pause). </summary>
	private void BridgeToggle( string source )
	{
		if ( _web is null || !_web.IsValid() )
			return;
		if ( string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		ScLog( $"toggle bridge fired [{source}] → #sbox-sctoggle={_bridgeNonce} → widget.toggle()" );
		_web.Url = $"{baseUrl}#sbox-sctoggle={_bridgeNonce}";

		var radio = GetCurrentVehicleRadio();
		if ( radio.IsValid() )
		{
			radio.SetPlaying( _isPlaying );
		}
	}

	/// <summary> f4menu-web: hash-мост → <c>widget.play()</c> (явный запуск). </summary>
	private void BridgePlay( string source )
	{
		if ( _web is null || !_web.IsValid() )
			return;
		if ( string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		Log.Info( $"[SC] play bridge fired [{source}] → #sbox-scplay={_bridgeNonce} → widget.play()" );
		_web.Url = $"{baseUrl}#sbox-scplay={_bridgeNonce}";

		var radio = GetCurrentVehicleRadio();
		if ( radio.IsValid() )
		{
			radio.SetPlaying( true );
		}
	}

	/// <summary> f4menu-web: hash-мост → <c>widget.isPaused(cb)</c> → если пауза, <c>widget.toggle()</c>. </summary>
	private void BridgePlayIfPaused( string source )
	{
		if ( _web is null || !_web.IsValid() )
			return;
		if ( string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_bridgeNonce++;
		var baseUrl = _loadedUrl.Split( '#' )[0];
		Log.Info( $"[SC] play-if-paused bridge fired [{source}] → #sbox-scplayifpaused={_bridgeNonce} → isPaused→toggle()" );
		_web.Url = $"{baseUrl}#sbox-scplayifpaused={_bridgeNonce}";

		var radio = GetCurrentVehicleRadio();
		if ( radio.IsValid() )
		{
			radio.SetPlaying( true );
		}
	}

	private void ResetWebWarmupState()
	{
		UnsubscribeWarmupTextureHook();
		_webWarmupDone = false;
		_warmupAwaitingTexture = true;
		_warmupPendingSince = 0;
	}

	/// <summary> Показ панели без смены URL (после выхода из тачки warmup сброшен). </summary>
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

		// OnTexture может вызваться синхронно при подписке — не дублировать прогрев таймером.
		if ( _webWarmupDone )
			return;

		if ( _warmupPendingSince >= WebWarmupFallbackSeconds )
		{
			ScLog( $"OnTexture fallback: no texture after {WebWarmupFallbackSeconds:0.##}s — warmup by timer" );
			RunWebWarmup( surface );
		}
	}

	private void TrySubscribeWarmupTextureHook( WebSurface surface )
	{
		if ( _warmupTextureHookSurface == surface && _warmupTextureDelegate is not null )
			return;
		UnsubscribeWarmupTextureHook();
		_warmupTextureHookSurface = surface;
		// WebSurface.TextureChangedDelegate — два параметра (не Sandbox.Texture).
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
		surface.HasKeyFocus = true;
		surface.HasKeyFocus = false;

		ScLog( "warmup done (surface out of background, key focus pulsed)" );
	}

	private void TickWarmupToggle()
	{
		if ( !_warmupTogglePending )
			return;
		if ( _warmupToggleSince < WarmupToggleDelaySeconds )
			return;

		_warmupTogglePending = false;
		_userStoppedMusic = false;
		_isPlaying = !_isPlaying;
		Log.Info( $"[SC] warmup play FIRING after {WarmupToggleDelaySeconds:0.#}s → BridgePlayIfPaused" );
		BridgePlayIfPaused( "warmup" );
	}

	private void TeardownWebPanelCompletely()
	{
		UnsubscribeWarmupTextureHook();
		ReleaseMouse();
		_visible = false;
		_interactive = false;
		IsPlaylistPromptOpen = false;
		_warmupTogglePending = false;
		_isPlaying = false;
		_userStoppedMusic = false;
		_web?.Delete();
		_web = null;
		_loadedUrl = null;
		_bridgeNonce = 0;
		_webWarmupDone = false;
		_warmupAwaitingTexture = false;
		_warmupPendingSince = 0;
		_activeRadio = null;
	}

	/// <summary> LEFT/RIGHT → <c>widget.prev()</c> / <c>widget.next()</c> (однократно по нажатию). </summary>
	private void TickArrowBridge()
	{
		if ( _web is null || !_web.IsValid() || OtherUiBlocksMusicBridge() )
			return;

		if ( Input.Keyboard.Pressed( "LEFTARROW" ) )
		{
			ScLog( "LEFTARROW pressed → BridgePrev() → sbox-scprev" );
			BridgePrev();
		}
		else if ( Input.Keyboard.Pressed( "RIGHTARROW" ) )
		{
			ScLog( "RIGHTARROW pressed → BridgeNext() → sbox-scnext" );
			BridgeNext();
		}
	}

	private void BridgeNext()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_isPlaying = true;
		_userStoppedMusic = false;
		ScLog( "→ sbox-scnext → widget.next()" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scnext={_bridgeNonce}";

		var radio = GetCurrentVehicleRadio();
		if ( radio.IsValid() )
		{
			radio.SetPlaying( true );
		}
	}

	private void BridgePrev()
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		_isPlaying = true;
		_userStoppedMusic = false;
		ScLog( "→ sbox-scprev → widget.prev()" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scprev={_bridgeNonce}";

		var radio = GetCurrentVehicleRadio();
		if ( radio.IsValid() )
		{
			radio.SetPlaying( true );
		}
	}

	/// <summary> Колесо мыши в игре → <c>widget.setVolume(N)</c> через hash-мост. Работает без interactive mode. </summary>
	private void TickWheelVolumeBridge()
	{
		if ( OtherUiBlocksMusicBridge() )
			return;

		var wheel = Input.MouseWheel.y;
		if ( wheel == 0f )
			return;

		ScLog( $"MouseWheel.y={wheel:0.##} detected" );
		_currentVolume = Math.Clamp( _currentVolume + Math.Sign( wheel ) * VolumeWheelStep, 0f, 100f );
		ScLog( $"→ BridgeVolume({(int)_currentVolume}) → sbox-scvolume" );
		BridgeVolume( (int)_currentVolume );
	}

	private void BridgeVolume( int vol )
	{
		if ( _web is null || !_web.IsValid() || string.IsNullOrEmpty( _loadedUrl ) )
			return;
		ScLog( $"→ sbox-scvolume={vol} → widget.setVolume({vol})" );
		var baseUrl = _loadedUrl.Split( '#' )[0];
		_bridgeNonce++;
		_web.Url = $"{baseUrl}#sbox-scvolume={vol}&n={_bridgeNonce}";

	}
}
