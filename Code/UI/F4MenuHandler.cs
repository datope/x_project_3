using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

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
		private readonly Dictionary<string, string> _avatarUrlCache = new();
		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase
		};
		/// <summary> Web F4 panel (Railway). <see cref="F4MenuRazor"/> owns <c>fmenu</c> for the Razor UI. </summary>
		[ConCmd( "fmenu_web" )]
		public static void FMenuWebCommand( int state = 1 )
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

		// Добавляем OnStart для мгновенной инициализации
		protected override void OnStart()
		{
			if ( Scene.IsEditor ) return;
			
			// Инициализируем панель сразу, но оставляем скрытой
			EnsurePanelCreated();
			if ( _panel != null )
			{
				_panel.Style.Display = DisplayMode.None;
				// Do not call RefreshMenuUrlAsync here: menu is closed; building the URL would JsonSerializer.Serialize for no effect and can spam hotload/GameMenu JsonTypeInfo warnings.
			}
		}

		// Выносим создание панели в отдельный метод, чтобы не дублировать код
		private void EnsurePanelCreated()
		{
			if ( _panel != null ) return;

			var screenPanel = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault();
			if ( screenPanel == null ) return;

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

		public void ToggleMenu()
		{
			_isOpen = !_isOpen;

			if ( _isOpen )
			{
				EnsurePanelCreated();
				if ( _panel == null )
				{
					_isOpen = false;
					return;
				}

				_panel.Style.Display = DisplayMode.Flex;
				Mouse.Visibility = MouseVisibility.Visible;
				_ = RefreshMenuUrlAsync();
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

		private async Task RefreshMenuUrlAsync()
		{
			if ( _panel == null || !_isOpen )
				return;

			var payload = new MenuPayload
			{
				User = await CreateUserSummaryAsync(),
				Leaderboard = await CreateLeaderboardAsync()
			};

			var json = JsonSerializer.Serialize( payload, JsonOptions );
			var separator = WebUrl.Contains( '?' ) ? '&' : '?';
			var menuUrl = $"{WebUrl}{separator}data={Uri.EscapeDataString( json )}";

			if ( !_isOpen || _panel == null )
				return;

			_panel.Url = menuUrl;
		}

		private async Task<UserSummary> CreateUserSummaryAsync()
		{
			var localConnection = Connection.Local;
			var playerData = PlayerData.For( localConnection );
			var steamId = localConnection?.SteamId.Value ?? 0L;

			return new UserSummary
			{
				Name = localConnection?.DisplayName ?? "Player",
				SteamId = steamId.ToString(),
				Rank = GetPlayerRank( (ulong)steamId, playerData ),
				AvatarUrl = await GetSteamAvatarUrlAsync( (ulong)steamId )
			};
		}

		private async Task<List<LeaderboardEntry>> CreateLeaderboardAsync()
		{
			var topPlayers = PlayerData.All
				.Select( playerData => new
				{
					PlayerData = playerData,
					TotalTime = playerData.Components.Get<UTimeTracker>()?.TotalTime ?? 0d
				} )
				.OrderByDescending( entry => entry.TotalTime )
				.Take( 10 )
				.ToList();

			var leaderboardTasks = topPlayers.Select( async entry =>
			{
				var playerData = entry.PlayerData;
				var steamId = playerData.SteamId > 0 ? (ulong)playerData.SteamId : 0;

				return new LeaderboardEntry
				{
					Name = string.IsNullOrWhiteSpace( playerData.DisplayName ) ? "Unknown Player" : playerData.DisplayName,
					SteamId = steamId.ToString(),
					Rank = GetPlayerRank( steamId, playerData ),
					Hours = FormatPlaytime( entry.TotalTime ),
					AvatarUrl = await GetSteamAvatarUrlAsync( steamId ),
					TotalTime = entry.TotalTime
				};
			} );

			return (await Task.WhenAll( leaderboardTasks )).ToList();
		}

		private static string GetPlayerRank( ulong steamId, PlayerData playerData )
		{
			if ( (long)steamId == XAdmin.SuperAdminSteamId )
				return "superadmin";

			if ( playerData == null || string.IsNullOrWhiteSpace( playerData.Rank ) )
				return "player";

			return playerData.Rank.ToLowerInvariant();
		}

		private static string FormatPlaytime( double totalTime ) =>
			PlaytimeFormat.Format( totalTime, PlaytimeFormat.Locale.En );

		private async Task<string> GetSteamAvatarUrlAsync( ulong steamId )
		{
			if ( steamId == 0 )
				return string.Empty;

			var cacheKey = steamId.ToString();
			if ( _avatarUrlCache.TryGetValue( cacheKey, out var cachedUrl ) )
				return cachedUrl;

			try
			{
				var profileXml = await Http.RequestStringAsync( SteamCommunityProfileXml.ProfileXmlUrl( steamId ) );
				var avatarUrl = SteamCommunityProfileXml.TryParseAvatarMediumUrlFromXml( profileXml, out var u ) ? u : string.Empty;
				_avatarUrlCache[cacheKey] = avatarUrl;
				return avatarUrl;
			}
			catch ( Exception exception )
			{
				Log.Warning( $"F4Menu: failed to load Steam avatar for {steamId}: {exception.Message}" );
				_avatarUrlCache[cacheKey] = string.Empty;
				return string.Empty;
			}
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
			public string AvatarUrl { get; init; } = string.Empty;
		}

		private sealed class LeaderboardEntry
		{
			public string Name { get; init; } = "Unknown Player";
			public string SteamId { get; init; } = "0";
			public string Rank { get; init; } = "player";
			public string Hours { get; init; } = "0h";
			public string AvatarUrl { get; init; } = string.Empty;
			public double TotalTime { get; init; }
		}
	}
}
