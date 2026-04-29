using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Sandbox.UI
{
	[Title( "Scoreboard Handler" )]
	[Category( "UI" )]
	[Icon( "leaderboard" )]
	public sealed class ScoreboardHandler : Component
	{
		/// <summary> If false (default), Tab uses <see cref="ScoreboardRazor"/> only; web panel is not created. </summary>
		[Property] public bool UseWebScoreboard { get; set; }

		[Property] public string WebUrl { get; set; } = "https://f4menu-web-production.up.railway.app?mode=scoreboard";

		private WebPanel _panel;
		private bool _isOpen = false;
		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase
		};

		private readonly Dictionary<string, string> _avatarUrlCache = new();

		private RealTimeSince _lastUpdate = 0;
		private static bool _sbDebug = false;

		/// <summary> Dummy rows in <see cref="ScoreboardRazor"/> when scoreboard debug is on. </summary>
		public static bool IsDebugMode => _sbDebug;

		[ConCmd( "sbdebug" )]
		public static void SetSbDebug( int value )
		{
			if ( !XAdmin.IsDeveloper( Connection.Local ) )
			{
				Log.Warning( "sbdebug: developer access required" );
				return;
			}

			SetDebugMode( value > 0 );
		}

		public static void SetDebugMode( bool enabled )
		{
			_sbDebug = enabled;
			Log.Info( $"Scoreboard Debug: {(_sbDebug ? "Enabled" : "Disabled")}" );

			foreach ( var scene in Scene.All )
			{
				foreach ( var razor in scene.GetAllComponents<ScoreboardRazor>() )
				{
					if ( razor.IsValid() )
						razor.StateHasChanged();
				}
			}
		}

		protected override void OnUpdate()
		{
			if ( !UseWebScoreboard )
				return;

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
			if ( !UseWebScoreboard )
				return;

			// Инициализируем веб-скорборд сразу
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
				_panel.Url += "#clear-state";
			}
				
				// Reset mouse if it was forced by right click on scoreboard
				if ( Mouse.Visibility == MouseVisibility.Visible
					&& !Scene.GetAllComponents<F4MenuHandler>().Any( x => x._isOpen )
					&& !Scene.GetAllComponents<ScoreboardRazor>().Any( x => x.IsScoreboardOpen ) )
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
				else if ( url.Contains( "#profile=" ) )
				{
					var steamIdStr = url.Split( "#profile=" )[1];
					_panel.Surface.Url = url.Split( "#profile=" )[0];
					if ( ulong.TryParse( steamIdStr, out var steamId ) )
					{
						Game.Overlay.ShowPlayer( steamId );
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
					var target = Connection.All.FirstOrDefault( c => c.SteamId.ValueUnsigned == id );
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
			var localSteamIdStr = user.SteamId;
			
			var playerTasks = PlayerData.All.Select( async p => 
			{
				var steamId = p.SteamId > 0 ? (ulong)p.SteamId : 0;
				var myRatings = p.Voters
					.Where( v => v.Contains( ':' ) && v.Split( ':' )[0] == localSteamIdStr )
					.Select( v => v.Split( ':' )[1] )
					.ToList();

				return new PlayerEntry
				{
					Name = p.DisplayName,
					SteamId = steamId.ToString(),
					Rank = GetPlayerRank( steamId, p ),
					AvatarUrl = await GetSteamAvatarUrlAsync( steamId ),
					Playtime = FormatPlaytime( p.Components.Get<UTimeTracker>()?.TotalTime ?? 0d ),
					Kills = p.Kills,
					Deaths = p.Deaths,
					Ping = (int)p.Ping,
					IsMe = p.IsMe,
					MyRatings = myRatings,
					Ratings = new PlayerRatings
					{
						Love = p.RatingLove,
						Funny = p.RatingFunny,
						Cool = p.RatingCool,
						Shitty = p.RatingShitty,
						Gay = p.RatingGay
					}
				};
			} );

			var players = (await Task.WhenAll( playerTasks )).ToList();

			if ( _sbDebug )
			{
				players.Add( new PlayerEntry
				{
					Name = "Debug Player (Dummy)",
					SteamId = "999999",
					Rank = "player",
					AvatarUrl = "https://avatars.cloudflare.steamstatic.com/fef49e7fa7e1997310d705b2a6158ff8dc1cdfeb_medium.jpg",
					Playtime = "1337h",
					Kills = 42,
					Deaths = 0,
					Ping = 5,
					IsMe = false, // Dummy is not ME anymore
					Ratings = new PlayerRatings()
				} );
			}

			// Sorting: Local user and Dummy (999999) always on top, then by kills
			players = players.OrderByDescending( p => p.IsMe || p.SteamId == "999999" )
							 .ThenByDescending( p => p.Kills )
							 .ToList();

			var payload = new ScoreboardPayload
			{
				ServerName = Networking.ServerName,
				MaxPlayers = Networking.MaxPlayers,
				ActivePlayers = ScoreboardPlayerCounts.PlayingWithRoster(),
				ConnectingPlayers = ScoreboardPlayerCounts.ConnectingWithoutRoster(),
				User = user,
				LocalUser = new LocalUserInfo
				{
					Name = user.Name,
					SteamId = user.SteamId,
					Rank = user.Rank,
					AvatarUrl = user.AvatarUrl,
					IsAdmin = true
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
			var steamId = localConnection?.SteamId.Value ?? 0L;

			return new UserSummary
			{
				Name = localConnection?.DisplayName ?? "Player",
				SteamId = steamId.ToString(),
				Rank = GetPlayerRank( (ulong)steamId, playerData ),
				AvatarUrl = await GetSteamAvatarUrlAsync( (ulong)steamId )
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
				Log.Warning( $"Scoreboard: failed to load Steam avatar for {steamId}: {exception.Message}" );
				_avatarUrlCache[cacheKey] = string.Empty;
				return string.Empty;
			}
		}

		[Rpc.Broadcast]
		public static void RpcGiveRating( string steamId, string ratingType )
		{
			if ( !ulong.TryParse( steamId, out var id ) )
				return;
			var caller = Rpc.Caller;
			var voterSteamId = caller is null ? 0L : (long)caller.SteamId;
			if ( voterSteamId == 0L )
			{
				Log.Warning( "Scoreboard RpcGiveRating: Rpc.Caller missing (voter 0)" );
				return;
			}

			var player = PlayerData.All.FirstOrDefault( p => p.SteamId == (long)id );
			if ( player.IsValid() )
				player.ApplyRatingToggle( ratingType, voterSteamId );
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
			public int ActivePlayers { get; init; }
			public int ConnectingPlayers { get; init; }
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
			public List<string> MyRatings { get; init; } = new();
			public PlayerRatings Ratings { get; init; }
		}

		private sealed class PlayerRatings
		{
			public int Love { get; init; }
			public int Funny { get; init; }
			public int Cool { get; init; }
			public int Shitty { get; init; }
			public int Gay { get; init; }
		}
	}
}
