using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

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
		private bool _closedByWebButton = false;
		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase
		};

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
		}

		protected override void OnUpdate()
		{
			if ( Input.Keyboard.Pressed( "p" ) )
				ToggleMenu();

			if ( _isOpen && Input.EscapePressed )
			{
				Input.EscapePressed = false;
				ToggleMenu();
			}

			if ( !_isOpen || _panel?.Surface == null )
				return;

			var url = _panel.Surface.Url ?? "";
			if ( url.Contains( "#sbox-close" ) )
			{
				if ( !_closedByWebButton )
				{
					_closedByWebButton = true;
					ToggleMenu();
				}
			}
			else
			{
				_closedByWebButton = false;
			}
		}

		public void ToggleMenu()
		{
			_isOpen = !_isOpen;

			if ( _isOpen )
				{
				if ( _panel == null )
				{
					var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
					if ( screenPanel == null )
					{
						_isOpen = false;
						return;
					}

					_panel = new WebPanel();
					_panel.Parent = screenPanel.GetPanel();
					_panel.Style.Width = Length.Percent( 100 );
					_panel.Style.Height = Length.Percent( 100 );
					_panel.Style.Position = PositionMode.Absolute;
					_panel.Style.Left = 0;
					_panel.Style.Top = 0;
					_panel.Style.PointerEvents = PointerEvents.All;
					_panel.Style.ZIndex = 1000;
				}

				_panel.Url = BuildMenuUrl();
				_panel.Style.Display = DisplayMode.Flex;
				Mouse.Visibility = MouseVisibility.Visible;
			}
			else
			{
				if ( _panel != null )
				{
					_panel.Style.Display = DisplayMode.None;
				}
				InputFocus.Clear();
				Mouse.Visibility = MouseVisibility.Auto;
			}
		}

		private string BuildMenuUrl()
		{
			var payload = new MenuPayload
			{
				User = CreateUserSummary(),
				Leaderboard = CreateLeaderboard()
			};

			var json = JsonSerializer.Serialize( payload, JsonOptions );
			var separator = WebUrl.Contains( '?' ) ? '&' : '?';
			return $"{WebUrl}{separator}data={Uri.EscapeDataString( json )}";
		}

		private UserSummary CreateUserSummary()
		{
			var localConnection = Connection.Local;
			var playerData = PlayerData.For( localConnection );
			var steamId = localConnection?.SteamId ?? 0;

			return new UserSummary
			{
				Name = localConnection?.DisplayName ?? "Player",
				SteamId = steamId.ToString(),
				Rank = GetPlayerRank( steamId, playerData )
			};
		}

		private List<LeaderboardEntry> CreateLeaderboard()
		{
			return PlayerData.All
				.Select( playerData =>
				{
					var tracker = playerData.Components.Get<UTimeTracker>();
					var totalTime = tracker?.TotalTime ?? 0f;

					return new LeaderboardEntry
					{
						Name = string.IsNullOrWhiteSpace( playerData.DisplayName ) ? "Unknown Player" : playerData.DisplayName,
						SteamId = playerData.SteamId > 0 ? playerData.SteamId.ToString() : "0",
						Rank = GetPlayerRank( (ulong)Math.Max( playerData.SteamId, 0 ), playerData ),
						Hours = FormatPlaytime( totalTime ),
						TotalTime = totalTime
					};
				} )
				.OrderByDescending( entry => entry.TotalTime )
				.Take( 10 )
				.ToList();
		}

		private static string GetPlayerRank( ulong steamId, PlayerData playerData )
		{
			if ( (long)steamId == XAdmin.SuperAdminSteamId )
				return "superadmin";

			if ( playerData == null || string.IsNullOrWhiteSpace( playerData.Rank ) )
				return "player";

			return playerData.Rank.ToLowerInvariant();
		}

		private static string FormatPlaytime( float totalTime )
		{
			var hours = totalTime / 3600f;
			return hours >= 10f ? $"{MathF.Round( hours ):0}h" : $"{hours:0.0}h";
		}

		protected override void OnDestroy()
		{
			_panel?.Delete();
			_panel = null;
		}

		private sealed class MenuPayload
		{
			public UserSummary User { get; init; }
			public List<LeaderboardEntry> Leaderboard { get; init; } = new();
		}

		private sealed class UserSummary
		{
			public string Name { get; init; } = "Player";
			public string SteamId { get; init; } = "0";
			public string Rank { get; init; } = "player";
		}

		private sealed class LeaderboardEntry
		{
			public string Name { get; init; } = "Unknown Player";
			public string SteamId { get; init; } = "0";
			public string Rank { get; init; } = "player";
			public string Hours { get; init; } = "0h";
			public float TotalTime { get; init; }
		}
	}
}
