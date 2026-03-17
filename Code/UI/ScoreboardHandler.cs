using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Sandbox.UI
{
	[Title( "Scoreboard Handler" )]
	[Category( "UI" )]
	[Icon( "leaderboard" )]
	public sealed class ScoreboardHandler : Component
	{
		[Property] public string WebUrl { get; set; } = "https://f4menu-web-production.up.railway.app?mode=scoreboard";

		private WebPanel _panel;
		private bool _isOpen = false;
		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase
		};

		private readonly Dictionary<string, string> _avatarUrlCache = new();
		private static readonly Regex AvatarMediumRegex = new( "<avatarMedium>\\s*<!\\[CDATA\\[(.*?)\\]\\]>\\s*</avatarMedium>", RegexOptions.IgnoreCase | RegexOptions.Singleline );

		private RealTimeSince _lastUpdate = 0;

		protected override void OnUpdate()
		{
			bool shouldBeOpen = Input.Down( "score" );

			if ( shouldBeOpen != _isOpen )
			{
				_isOpen = shouldBeOpen;
				ToggleScoreboard();
			}

			if ( _isOpen && _panel != null )
			{
				UpdateScoreboardData();

				if ( _lastUpdate > 1f )
				{
					_lastUpdate = 0;
					_ = RefreshScoreboardUrlAsync();
				}
			}
		}

		// Enable mouse on right click when scoreboard is open
		protected override void OnStart()
		{
			if ( Scene.IsEditor ) return;

			// Инициализируем скорборд сразу
			EnsurePanelCreated();
			if ( _panel != null )
			{
				_panel.Style.Display = DisplayMode.None;
				_ = RefreshScoreboardUrlAsync();
			}
		}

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
			_panel.Style.PointerEvents = PointerEvents.None; // Default to none, will enable when mouse is visible
			_panel.Style.ZIndex = 500; // Lower than F4 menu
		}

		private void ToggleScoreboard()
		{
			if ( _isOpen )
			{
				EnsurePanelCreated();
				if ( _panel == null )
				{
					_isOpen = false;
					return;
				}

				_panel.Style.Display = DisplayMode.Flex;
				_ = RefreshScoreboardUrlAsync();
			}
			else
			{
				if ( _panel != null )
				{
					_panel.Style.Display = DisplayMode.None;
				}
				
				// Reset mouse if it was forced by right click on scoreboard
				if ( Mouse.Visibility == MouseVisibility.Visible && !Scene.GetAllComponents<F4MenuHandler>().Any( x => x._isOpen ) )
				{
					Mouse.Visibility = MouseVisibility.Auto;
					_panel.Style.PointerEvents = PointerEvents.None;
				}
			}
		}

		private void UpdateScoreboardData()
		{
			if ( Input.Pressed( "attack2" ) ) // Right click to enable mouse
			{
				Mouse.Visibility = MouseVisibility.Visible;
				_panel.Style.PointerEvents = PointerEvents.All;
			}

			if ( _panel?.Surface?.Url != null )
			{
				var url = _panel.Surface.Url;
				if ( url.Contains( "#rating=" ) )
				{
					var data = url.Split( "#rating=" )[1];
					_panel.Surface.Url = url.Split( "#rating=" )[0]; // Clear hash to prevent repeated calls

					var parts = data.Split( '|' );
					if ( parts.Length == 2 )
					{
						RpcGiveRating( parts[0], parts[1] );
					}
				}
				else if ( url.Contains( "#admin=" ) )
				{
					var data = url.Split( "#admin=" )[1];
					_panel.Surface.Url = url.Split( "#admin=" )[0];

					var parts = data.Split( '|' );
					if ( parts.Length == 2 )
					{
						HandleAdminAction( parts[0], parts[1] );
					}
				}
			}
		}

		private void HandleAdminAction( string steamId, string action )
		{
			if ( !ulong.TryParse( steamId, out var id ) ) return;

			switch ( action )
			{
				case "kick":
					XAdminActions.Kick( id );
					break;
				case "ban_1h":
					XAdminActions.Ban( id, "Banned for 1 hour" );
					break;
				case "ban_perm":
					XAdminActions.Ban( id, "Permanently banned" );
					break;
				case "mute":
					var target = Connection.All.FirstOrDefault( c => c.SteamId == id );
					if ( target != null )
					{
						var pd = PlayerData.For( target );
						if ( pd != null ) XAdminActions.Mute( id, !pd.IsMuted );
					}
					break;
			}
		}

		private async Task RefreshScoreboardUrlAsync()
		{
			var user = await CreateUserSummaryAsync();
			
			var playerTasks = PlayerData.All.Select( async p => 
			{
				var steamId = p.SteamId > 0 ? (ulong)p.SteamId : 0;
				return new PlayerEntry
				{
					Name = p.DisplayName,
					SteamId = steamId.ToString(),
					Rank = GetPlayerRank( steamId, p ),
					AvatarUrl = await GetSteamAvatarUrlAsync( steamId ),
					Playtime = FormatPlaytime( p.Components.Get<UTimeTracker>()?.TotalTime ?? 0f ),
					Kills = p.Kills,
					Deaths = p.Deaths,
					Ping = (int)p.Ping,
					IsMe = p.IsMe,
					Ratings = new PlayerRatings
					{
						Friendly = p.RatingFriendly,
						Pro = p.RatingPro,
						Creative = p.RatingCreative,
						Heart = p.RatingHeart,
						Smile = p.RatingSmile,
						Moon = p.RatingMoon,
						Circle = p.RatingCircle,
						Up = p.RatingUp,
						Square = p.RatingSquare,
						Gmod9 = p.RatingGmod9,
						Orange = p.RatingOrange,
						Info = p.RatingInfo,
						Person = p.RatingPerson,
						Warning = p.RatingWarning,
						Gmod9Pink = p.RatingGmod9Pink
					}
				};
			} );

			var players = (await Task.WhenAll( playerTasks )).ToList();

			var payload = new ScoreboardPayload
			{
				ServerName = Networking.ServerName,
				MaxPlayers = Networking.MaxPlayers,
				User = user,
				LocalUser = new LocalUserInfo
				{
					Name = user.Name,
					SteamId = user.SteamId,
					Rank = user.Rank,
					AvatarUrl = user.AvatarUrl,
					IsAdmin = user.Rank == "admin" || user.Rank == "superadmin"
				},
				Players = players
			};

			var json = JsonSerializer.Serialize( payload, JsonOptions );
			var separator = WebUrl.Contains( '?' ) ? '&' : '?';
			var scoreboardUrl = $"{WebUrl}{separator}data={Uri.EscapeDataString( json )}";

			if ( !_isOpen || _panel == null )
				return;

			_panel.Url = scoreboardUrl;
		}

		private async Task<UserSummary> CreateUserSummaryAsync()
		{
			var localConnection = Connection.Local;
			var playerData = PlayerData.For( localConnection );
			var steamId = localConnection?.SteamId ?? 0;

			return new UserSummary
			{
				Name = localConnection?.DisplayName ?? "Player",
				SteamId = steamId.ToString(),
				Rank = GetPlayerRank( steamId, playerData ),
				AvatarUrl = await GetSteamAvatarUrlAsync( steamId )
			};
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

		private async Task<string> GetSteamAvatarUrlAsync( ulong steamId )
		{
			if ( steamId == 0 )
				return string.Empty;

			var cacheKey = steamId.ToString();
			if ( _avatarUrlCache.TryGetValue( cacheKey, out var cachedUrl ) )
				return cachedUrl;

			try
			{
				var profileXml = await Http.RequestStringAsync( $"https://steamcommunity.com/profiles/{steamId}/?xml=1" );
				var match = AvatarMediumRegex.Match( profileXml ?? string.Empty );
				var avatarUrl = match.Success ? match.Groups[1].Value.Trim() : string.Empty;
				_avatarUrlCache[cacheKey] = avatarUrl;
				return avatarUrl;
			}
			catch ( Exception exception )
			{
				Log.Warning( $"Scoreboard: failed to load Steam avatar for {steamId}: {exception.Message}" );
				_avatarUrlCache[cacheKey] = string.Empty;
				return string.Empty;
			}
		}

		[Rpc.Broadcast]
		public static void RpcGiveRating( string steamId, string ratingType )
		{
			if ( !ulong.TryParse( steamId, out var id ) ) return;
			var player = PlayerData.All.FirstOrDefault( p => p.SteamId == (long)id );
			if ( player.IsValid() )
			{
				player.GiveRating( ratingType );
			}
		}

		protected override void OnDestroy()
		{
			_panel?.Delete();
			_panel = null;
		}

		private sealed class ScoreboardPayload
		{
			public string ServerName { get; init; }
			public int MaxPlayers { get; init; }
			public UserSummary User { get; init; }
			public LocalUserInfo LocalUser { get; init; }
			public List<PlayerEntry> Players { get; init; } = new();
		}

		private sealed class UserSummary
		{
			public string Name { get; init; } = "Player";
			public string SteamId { get; init; } = "0";
			public string Rank { get; init; } = "player";
			public string AvatarUrl { get; init; } = string.Empty;
		}

		private sealed class LocalUserInfo
		{
			public string Name { get; init; } = "Player";
			public string SteamId { get; init; } = "0";
			public string Rank { get; init; } = "player";
			public string AvatarUrl { get; init; } = string.Empty;
			public bool IsAdmin { get; init; }
		}

		private sealed class PlayerEntry
		{
			public string Name { get; init; }
			public string SteamId { get; init; }
			public string Rank { get; init; }
			public string AvatarUrl { get; init; }
			public string Playtime { get; init; }
			public int Kills { get; init; }
			public int Deaths { get; init; }
			public int Ping { get; init; }
			public bool IsMe { get; init; }
			public PlayerRatings Ratings { get; init; }
		}

		private sealed class PlayerRatings
		{
			public int Friendly { get; init; }
			public int Pro { get; init; }
			public int Creative { get; init; }
			public int Heart { get; init; }
			public int Smile { get; init; }
			public int Moon { get; init; }
			public int Circle { get; init; }
			public int Up { get; init; }
			public int Square { get; init; }
			public int Gmod9 { get; init; }
			public int Orange { get; init; }
			public int Info { get; init; }
			public int Person { get; init; }
			public int Warning { get; init; }
			public int Gmod9Pink { get; init; }
		}
	}
}
