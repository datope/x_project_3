using System;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Sandbox.UI;

[Title( "Vehicle Music Panel" )]
[Category( "UI" )]
[Icon( "music_note" )]
public sealed class VehicleMusicPanel : Component
{
	[Group( "SoundCloud Widget" )]
	[Property, Description( "Дефолтный плейлист сервера. Если игрок не указал свой URL в F4, используется он." )]
	public string SoundCloudEmbedUrl { get; set; } = SoundCloudPlaylistHelper.DefaultPlaylistUrl;

	[Group( "SoundCloud Widget" )]
	[Property, Description( "Кнопка для включения мышки и управления плеером" )]
	public string ToggleKey { get; set; } = "M";

	[Group( "Widget Size & Position" )]
	[Property] public float WidgetWidth { get; set; } = 250f;
	[Group( "Widget Size & Position" )]
	[Property] public float WidgetHeight { get; set; } = 350f;
	[Group( "Widget Size & Position" )]
	[Property, Description( "Отступ от левого края экрана" )]
	public float LeftOffset { get; set; } = 24f;
	[Group( "Widget Size & Position" )]
	[Property, Description( "Отступ от верхнего края экрана" )]
	public float TopOffset { get; set; } = 24f;
	[Group( "Widget Size & Position" )]
	[Property, Description( "Сколько пикселей плеера остается видно после сворачивания" )]
	public float CollapsedPeekWidth { get; set; } = 20f;

	[Group( "Widget Visuals" )]
	[Property, Description( "Непрозрачность когда мышка отключена (чтобы не мешало обзору)" )]
	public float InactiveOpacity { get; set; } = 0.6f;

	private Panel _container;
	private WebPanel _panel;
	private ClickPanel _collapseHandle;
	private Label _collapseHandleLabel;
	private bool _isVisible;
	private bool _isInteractive;
	private bool _isCollapsed;
	private bool _forcedMouse;
	private string _currentEmbedUrl;

	private const float CollapseHandleWidth = 20f;
	private const float CollapseHandleHeight = 56f;

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor )
			return;

		var shouldShow = IsLocalPlayerInSeat();

		if ( shouldShow || _container != null || _panel != null )
		{
			EnsurePanelCreated();
			RefreshPlaylistUrl();
		}

		if ( !shouldShow )
		{
			if ( !_isVisible )
				return;

			TryPausePlayback();
			_isVisible = false;
			_isInteractive = false;
			ReleaseMouseAndFocus();
			HidePanel();
			return;
		}
		if ( _container is null || _panel is null )
			return;

		if ( !_isVisible )
		{
			_isVisible = true;
			ShowPanel();
		}

		if ( !string.IsNullOrWhiteSpace( ToggleKey ) && Input.Keyboard.Pressed( ToggleKey ) )
		{
			_isInteractive = !_isInteractive;
			UpdateInteractionState();
		}

		LayoutPanel();
	}

	protected override void OnDestroy()
	{
		ReleaseMouseAndFocus();
		_container?.Delete();
		_collapseHandle?.Delete();
		_container = null;
		_panel = null;
		_collapseHandle = null;
		_collapseHandleLabel = null;
		base.OnDestroy();
	}

	private void EnsurePanelCreated()
	{
		if ( _container != null && _panel != null && _panel.IsValid() )
			return;

		var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
		if ( screenPanel is null )
			return;

		_container = new Panel();
		_container.Parent = screenPanel.GetPanel();
		_container.Style.Position = PositionMode.Absolute;
		_container.Style.ZIndex = 150;

		_panel = _container.AddChild<WebPanel>();
		_panel.Style.Position = PositionMode.Absolute;
		_panel.Style.Width = Length.Percent( 100 );
		_panel.Style.Height = Length.Percent( 100 );
		_currentEmbedUrl = GetDesiredWidgetUrl();
		_panel.Url = _currentEmbedUrl;

		_collapseHandle = new ClickPanel();
		_collapseHandle.Parent = screenPanel.GetPanel();
		_collapseHandle.Style.Position = PositionMode.Absolute;
		_collapseHandle.Style.ZIndex = 151;
		_collapseHandle.Style.BackgroundColor = new Color( 0.05f, 0.08f, 0.12f, 0.92f );
		_collapseHandle.Style.BorderTopLeftRadius = 8f;
		_collapseHandle.Style.BorderBottomLeftRadius = 8f;
		_collapseHandle.Style.BorderTopRightRadius = 8f;
		_collapseHandle.Style.BorderBottomRightRadius = 8f;
		_collapseHandle.Style.PointerEvents = PointerEvents.All;
		_collapseHandle.Clicked = ToggleCollapsed;

		_collapseHandleLabel = _collapseHandle.AddChild<Label>();
		_collapseHandleLabel.Text = "‹";
		_collapseHandleLabel.Style.Position = PositionMode.Absolute;
		_collapseHandleLabel.Style.Left = 6f;
		_collapseHandleLabel.Style.Top = 18f;
		_collapseHandleLabel.Style.FontColor = Color.White;

		UpdateInteractionState();
		_container.Style.Display = DisplayMode.None;
		_collapseHandle.Style.Display = DisplayMode.None;
	}

	private void LayoutPanel()
	{
		if ( _container is null || _collapseHandle is null )
			return;

		float uiScale = _container.ScaleFromScreen;
		float screenWidth = WidgetWidth;
		float screenHeight = WidgetHeight;
		float screenLeft = _isCollapsed
			? -screenWidth + Math.Max( CollapsedPeekWidth, CollapseHandleWidth )
			: LeftOffset;
		float screenTop = TopOffset;

		_container.Style.Left = screenLeft * uiScale;
		_container.Style.Top = screenTop * uiScale;
		_container.Style.Width = screenWidth * uiScale;
		_container.Style.Height = screenHeight * uiScale;
		_container.Style.Opacity = _isInteractive ? 1.0f : InactiveOpacity;

		float handleWidth = CollapseHandleWidth * uiScale;
		float handleHeight = CollapseHandleHeight * uiScale;
		float handleLeft = (screenLeft + screenWidth - CollapseHandleWidth) * uiScale;
		float handleTop = (screenTop + 10f) * uiScale;

		_collapseHandle.Style.Left = handleLeft;
		_collapseHandle.Style.Top = handleTop;
		_collapseHandle.Style.Width = handleWidth;
		_collapseHandle.Style.Height = handleHeight;
		_collapseHandleLabel.Text = _isCollapsed ? "›" : "‹";
	}

	private bool IsLocalPlayerInSeat()
	{
		var activeScene = Game.ActiveScene;
		if ( activeScene is null || !activeScene.IsValid() )
			return false;

		var localController = activeScene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		return localController.IsValid()
			&& activeScene.GetAll<BaseChair>().Any( x => x.IsOccupied && x.GetOccupant() == localController );
	}

	private void ShowPanel()
	{
		if ( _container is null || _collapseHandle is null )
			return;

		_container.Style.Display = DisplayMode.Flex;
		_collapseHandle.Style.Display = DisplayMode.Flex;
	}

	private void HidePanel()
	{
		if ( _container is null || _collapseHandle is null )
			return;

		_container.Style.Display = DisplayMode.None;
		_collapseHandle.Style.Display = DisplayMode.None;
	}

	private void RefreshPlaylistUrl()
	{
		if ( _panel is null )
			return;

		var desiredUrl = GetDesiredWidgetUrl();
		if ( string.Equals( desiredUrl, _currentEmbedUrl, StringComparison.Ordinal ) )
			return;

		_currentEmbedUrl = desiredUrl;
		_panel.Url = desiredUrl;
	}

	private string GetDesiredWidgetUrl()
	{
		var playerData = PlayerData.For( Connection.Local );
		var preferredUrl = playerData?.IsValid() == true && !string.IsNullOrWhiteSpace( playerData.SoundCloudPlaylistUrl )
			? playerData.SoundCloudPlaylistUrl
			: SoundCloudEmbedUrl;

		return SoundCloudPlaylistHelper.BuildWidgetPageUrl( preferredUrl );
	}

	private void TryPausePlayback()
	{
		// TODO: pausing the SoundCloud widget without reloading it is possible,
		// but needs proper widget control instead of the old TellKey(string) API.
	}

	private void UpdateInteractionState()
	{
		if ( _container is null || _panel is null || _collapseHandle is null )
			return;

		_collapseHandle.Style.PointerEvents = PointerEvents.All;
		_collapseHandle.AcceptsFocus = false;

		if ( _isInteractive )
		{
			_container.Style.PointerEvents = PointerEvents.All;
			_panel.Style.PointerEvents = PointerEvents.All;
			_container.AcceptsFocus = true;
			_panel.AcceptsFocus = true;

			if ( !_forcedMouse )
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_forcedMouse = true;
				_panel.Focus();
			}
			return;
		}

		_container.Style.PointerEvents = PointerEvents.None;
		_panel.Style.PointerEvents = PointerEvents.None;
		_container.AcceptsFocus = false;
		_panel.AcceptsFocus = false;
		ReleaseMouseAndFocus();
	}

	private void ReleaseMouseAndFocus()
	{
		if ( !_forcedMouse )
			return;

		_forcedMouse = false;
		InputFocus.Clear();
		if ( !OtherUiWantsMouse() )
			Mouse.Visibility = MouseVisibility.Auto;
	}

	private static bool OtherUiWantsMouse()
	{
		var activeScene = Game.ActiveScene;
		if ( activeScene is null || !activeScene.IsValid() )
			return false;

		if ( activeScene.GetAllComponents<F4MenuHandler>().Any( x => x is { IsValid: true } && x._isOpen ) )
			return true;

		if ( activeScene.GetAllComponents<ScoreboardRazor>().Any( x => x is { IsValid: true } && x.IsScoreboardOpen ) )
			return true;

		return false;
	}

	private void ToggleCollapsed()
	{
		_isCollapsed = !_isCollapsed;
		LayoutPanel();
	}

	private sealed class ClickPanel : Panel
	{
		public Action Clicked { get; set; }

		protected override void OnMouseDown( MousePanelEvent e )
		{
			e.StopPropagation();
			Clicked?.Invoke();
		}
	}
}
