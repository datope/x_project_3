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
		public bool _isOpen = false;

		[ConCmd( "fmenu" )]
		public static void FMenuCommand( int state = 1 )
		{
			var handler = Scene.All
				.SelectMany( scene => scene.GetAllComponents<F4MenuHandler>() )
				.FirstOrDefault();
			if ( handler.IsValid() )
			{
				if ( (state == 1 && !handler._isOpen) || (state == 0 && handler._isOpen) )
				{
					handler.ToggleMenu();
				}
			}
			else
			{
				Log.Error( "fmenu: F4MenuHandler not found in any active scene!" );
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
			if ( Input.Pressed( "F4Menu" ) )
			{
				ConsoleSystem.Run( _isOpen ? "fmenu 0" : "fmenu 1" );
			}

			if ( _isOpen && Input.EscapePressed )
			{
				ConsoleSystem.Run( "fmenu 0" );
			}

			// Detect close button click from the web page via URL hash
			if ( _isOpen && _panel != null && _panel.Surface != null )
			{
				var url = _panel.Surface.Url ?? "";
				if ( url.Contains( "#sbox-close" ) )
				{
					ConsoleSystem.Run( "fmenu 0" );
				}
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
						return;
					}

					Log.Info( $"F4Menu: Found ScreenPanel on {screenPanel.GameObject.Name}" );

					_panel = new WebPanel();
					_panel.Parent = screenPanel.GetPanel();
					_panel.AcceptsFocus = true;
					_panel.Url = WebUrl;
					
					_panel.Style.Width = Length.Percent( 100 );
					_panel.Style.Height = Length.Percent( 100 );
					_panel.Style.Position = PositionMode.Absolute;
					_panel.Style.Left = 0;
					_panel.Style.Top = 0;
					_panel.Style.PointerEvents = PointerEvents.All;
					_panel.Style.ZIndex = 1000;
					
					Log.Info( $"F4Menu: WebPanel created, Url: {WebUrl}" );
				}
				else
				{
					// Reset URL in case it had the close hash from last time
					_panel.Url = WebUrl;
				}
				
				_panel.Style.Display = DisplayMode.Flex;
				InputFocus.Set( _panel );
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
					Log.Info( "F4Menu: Menu set to hidden" );
				}
				InputFocus.Clear();
				Mouse.Visibility = MouseVisibility.Auto;
			}
		}

		protected override void OnDestroy()
		{
			_panel?.Delete();
			_panel = null;
		}
	}
}
