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
			// Close on Escape if open
			if ( _isOpen && Input.EscapePressed )
			{
				Log.Info( "F4Menu: Escape pressed" );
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
					// Find the ScreenPanel in the scene
					var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
					if ( screenPanel == null )
					{
						Log.Warning( "F4MenuHandler: No ScreenPanel found in the scene!" );
						return;
					}

					Log.Info( $"F4Menu: Found ScreenPanel on {screenPanel.GameObject.Name}" );

					_panel = new WebPanel();
					_panel.Parent = screenPanel.GetPanel();
					_panel.Url = WebUrl;
					
					// Style the panel to be full screen
					_panel.Style.Width = Length.Percent( 100 );
					_panel.Style.Height = Length.Percent( 100 );
					_panel.Style.Position = PositionMode.Absolute;
					_panel.Style.ZIndex = 1000;
					_panel.Style.BackgroundColor = Color.Red.WithAlpha( 0.5f ); // Temp for debugging
					
					Log.Info( $"F4Menu: WebPanel created, Url: {WebUrl}" );
				}
				
				_panel.Style.Display = DisplayMode.Flex;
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
				Mouse.Visibility = MouseVisibility.Hidden;
			}
		}

		protected override void OnDestroy()
		{
			_panel?.Delete();
			_panel = null;
		}
	}
}
