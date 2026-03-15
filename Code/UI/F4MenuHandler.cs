using Sandbox;
using Sandbox.UI;
using System.Linq;

namespace Sandbox.UI
{
	[Title( "F4 Menu Handler" )]
	[Category( "UI" )]
	[Icon( "menu" )]
	public sealed class F4MenuHandler : Component
	{
		[Property] public string WebUrl { get; set; } = "https://f4menu-web-production.up.railway.app";

		private WebPanel _panel;
		private Panel _closeButton;
		public bool _isOpen = false;

		[ConCmd( "fmenu" )]
		public static void FMenuCommand( int state = 1 )
		{
			var handler = Game.ActiveScene?.GetAllComponents<F4MenuHandler>().FirstOrDefault();
			if ( handler.IsValid() )
			{
				if ( (state == 1 && !handler._isOpen) || (state == 0 && handler._isOpen) )
				{
					handler.ToggleMenu();
				}
			}
			else
			{
				Log.Error( "fmenu: F4MenuHandler not found in Game.ActiveScene!" );
			}
		}

		protected override void OnAwake()
		{
			Log.Info( "F4MenuHandler: Awake" );
		}

		protected override void OnStart()
		{
			Log.Info( "F4MenuHandler: Started" );
		}

		protected override void OnUpdate()
		{
			if ( _isOpen && Input.EscapePressed )
			{
				ToggleMenu();
			}
		}

		public void HandleInput()
		{
			if ( Input.Pressed( "F4Menu" ) )
			{
				Log.Info( "F4Menu: F4 pressed (HandleInput)" );
				ToggleMenu();
			}
		}

		public void ToggleMenu()
		{
			_isOpen = !_isOpen;
			Log.Info( $"F4Menu: ToggleMenu called, _isOpen = {_isOpen}" );

			if ( _isOpen )
			{
				if ( _panel == null )
				{
					Log.Info( "F4Menu: Creating WebPanel..." );
					var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
					if ( screenPanel == null )
					{
						Log.Warning( "F4MenuHandler: No ScreenPanel found in the scene!" );
						_isOpen = false;
						return;
					}

					var root = screenPanel.GetPanel();

					// WebPanel — 80% x 80%, centered (10% margin on each side)
					_panel = new WebPanel();
					_panel.Parent = root;
					_panel.Url = WebUrl;
					_panel.Style.Position = PositionMode.Absolute;
					_panel.Style.Left = Length.Percent( 10 );
					_panel.Style.Top = Length.Percent( 10 );
					_panel.Style.Width = Length.Percent( 80 );
					_panel.Style.Height = Length.Percent( 80 );
					_panel.Style.ZIndex = 1000;

					// Close button — pinned to top-right corner of the web panel
					_closeButton = new Panel();
					_closeButton.Parent = root;
					_closeButton.Style.Position = PositionMode.Absolute;
					_closeButton.Style.Top = Length.Percent( 10 );
					_closeButton.Style.Right = Length.Percent( 10 );
					_closeButton.Style.Width = Length.Pixels( 44 );
					_closeButton.Style.Height = Length.Pixels( 44 );
					_closeButton.Style.ZIndex = 1001;
					_closeButton.Style.BackgroundColor = new Color( 0.12f, 0.12f, 0.14f, 0.95f );
					_closeButton.Style.BorderRadius = 8;
					_closeButton.Style.AlignItems = Align.Center;
					_closeButton.Style.JustifyContent = Justify.Center;
					_closeButton.Style.Cursor = "pointer";

					var closeLabel = new Label();
					closeLabel.Parent = _closeButton;
					closeLabel.Text = "✕";
					closeLabel.Style.FontSize = 22;
					closeLabel.Style.FontColor = Color.White;

					_closeButton.AddEventListener( "onclick", () => ToggleMenu() );

					Log.Info( $"F4Menu: WebPanel created, Url: {WebUrl}" );
				}

				_panel.Style.Display = DisplayMode.Flex;
				_closeButton.Style.Display = DisplayMode.Flex;
				_panel.Focus();
				Mouse.Visibility = MouseVisibility.Visible;
				Log.Info( "F4Menu: Menu set to visible" );
			}
			else
			{
				if ( _panel != null )
				{
					_panel.Style.Display = DisplayMode.None;
					_panel.Blur();
				}
				if ( _closeButton != null )
				{
					_closeButton.Style.Display = DisplayMode.None;
				}
				Mouse.Visibility = MouseVisibility.Hidden;
				Log.Info( "F4Menu: Menu set to hidden" );
			}
		}

		protected override void OnDestroy()
		{
			_panel?.Delete();
			_panel = null;
			_closeButton?.Delete();
			_closeButton = null;
		}
	}
}
