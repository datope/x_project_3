using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using VeloxNeo.Driving;

namespace Sandbox.UI;

public sealed partial class ScoreboardRazor : PanelComponent
{
	[Property] public string ServerDisplayName { get; set; } = "XRacing";

	private static readonly (string Id, string Emoji)[] RatingDefs =
	{
		("love", "❤️"),
		("funny", "😂"),
		("cool", "😎"),
		("shitty", "💩"),
		("gay", "🏳️‍🌈")
	};

	private const float SyncDelaySeconds = 3f;
	private const float PendingStaleSeconds = 10f;

	private bool _isOpen;
	private bool _mouseUnlocked;

	/// <summary> Used by <see cref="ScoreboardHandler"/> so closing web scoreboard does not steal mouse while Razor board is open. </summary>
	public bool IsScoreboardOpen => _isOpen;
	private string _expandedSteamId = "";
	private readonly Dictionary<string, Dictionary<string, PendingRating>> _pendingRatings = new();
	private Panel _scoreboardScrollPanel;
	private Panel _scoreboardScrollRailPanel;
	private Panel _scoreboardScrollThumbPanel;

	private struct PendingRating
	{
		public bool IntentOn;
		public double Time;
	}

	protected override void OnStart()
	{
		if ( Scene.IsEditor )
			return;

		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0;
		Panel.Style.Top = 0;
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.ZIndex = 600;
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor )
			return;

		var wantOpen = Input.Down( "score" );
		if ( wantOpen != _isOpen )
		{
			_isOpen = wantOpen;
			if ( !_isOpen )
			{
				_mouseUnlocked = false;
				if ( Mouse.Visibility == MouseVisibility.Visible
					&& !Scene.GetAllComponents<F4MenuRazor>().Any( x => x.IsOpen ) )
				{
					Mouse.Visibility = MouseVisibility.Auto;
				}
			}
			else
			{
				_mouseUnlocked = false;
			}

			StateHasChanged();
		}

		if ( !_isOpen )
			return;

		if ( Input.Pressed( "attack2" ) )
		{
			_mouseUnlocked = true;
			Mouse.Visibility = MouseVisibility.Visible;
			StateHasChanged();
		}

		CleanupPendingRatings();
		UpdateScoreboardScrollbarThumb();
	}

	private void UpdateScoreboardScrollbarThumb()
	{
		if ( _scoreboardScrollPanel is not { IsValid: true } || _scoreboardScrollRailPanel is not { IsValid: true } || _scoreboardScrollThumbPanel is not { IsValid: true } )
			return;

		var scroll = _scoreboardScrollPanel;
		var overflowH = scroll.ScrollSize.y;
		var trackH = _scoreboardScrollRailPanel.Box.RectInner.Height * _scoreboardScrollRailPanel.ScaleFromScreen;

		if ( overflowH <= 0.5f || trackH <= 2f )
		{
			_scoreboardScrollRailPanel.Style.Opacity = 0f;
			_scoreboardScrollThumbPanel.Style.Display = DisplayMode.None;
			return;
		}

		_scoreboardScrollRailPanel.Style.Opacity = 1f;
		_scoreboardScrollThumbPanel.Style.Display = DisplayMode.Flex;

		var viewH = scroll.Box.RectInner.Height * scroll.ScaleFromScreen;
		var scrollY = Math.Abs( scroll.ScrollOffset.y );
		var t = Math.Clamp( scrollY / overflowH, 0f, 1f );
		var viewRatio = viewH / (overflowH + viewH);
		var thumbH = Math.Min( trackH, Math.Max( 8f, trackH * viewRatio ) );
		var thumbMax = Math.Max( 0f, trackH - thumbH );

		_scoreboardScrollThumbPanel.Style.Position = PositionMode.Absolute;
		_scoreboardScrollThumbPanel.Style.Left = 0;
		_scoreboardScrollThumbPanel.Style.Right = 0;
		_scoreboardScrollThumbPanel.Style.Top = t * thumbMax;
		_scoreboardScrollThumbPanel.Style.Height = thumbH;
	}

	private void OnScoreboardScrollRailMouseDown( PanelEvent e )
	{
		if ( e is not MousePanelEvent me )
			return;

		if ( _scoreboardScrollPanel is not { IsValid: true } || _scoreboardScrollRailPanel is not { IsValid: true } )
			return;

		var scroll = _scoreboardScrollPanel;
		var maxScroll = scroll.ScrollSize.y;
		var railH = _scoreboardScrollRailPanel.Box.RectInner.Height * _scoreboardScrollRailPanel.ScaleFromScreen;

		if ( maxScroll <= 0.01f || railH <= 1f )
			return;

		var fraction = Math.Clamp( me.LocalPosition.y / railH, 0f, 1f );
		var offset = scroll.ScrollOffset;
		scroll.ScrollOffset = new Vector2( offset.x, fraction * maxScroll );
		UpdateScoreboardScrollbarThumb();
	}

	private void CleanupPendingRatings()
	{
		var localRows = GetSortedRows();
		var now = RealTime.Now;
		var changed = false;

		foreach ( var row in localRows )
		{
			if ( !_pendingRatings.TryGetValue( row.SteamId, out var byType ) || byType.Count == 0 )
				continue;

			var myRatings = GetMyRatingTypes( row );
			var toRemove = new List<string>();

			foreach ( var kv in byType )
			{
				var type = kv.Key;
				var p = kv.Value;
				if ( now - p.Time <= SyncDelaySeconds )
					continue;

				var hasInBackend = myRatings.Contains( type );
				var confirmed = (p.IntentOn && hasInBackend) || (!p.IntentOn && !hasInBackend);
				if ( confirmed || now - p.Time > PendingStaleSeconds )
				{
					toRemove.Add( type );
					changed = true;
				}
			}

			foreach ( var t in toRemove )
				byType.Remove( t );

			if ( byType.Count == 0 )
				_pendingRatings.Remove( row.SteamId );
		}

		if ( changed )
			StateHasChanged();
	}

	private static HashSet<string> GetMyRatingTypes( SbRow row )
	{
		var set = new HashSet<string>( StringComparer.Ordinal );
		if ( row.Player is null )
			return set;

		var local = Connection.Local;
		if ( local is null )
			return set;

		var localStrLong = local.SteamId.Value.ToString();
		var localStrUlong = local.SteamId.ValueUnsigned.ToString();
		foreach ( var v in row.Player.Voters )
		{
			if ( string.IsNullOrEmpty( v ) || !v.Contains( ':' ) )
				continue;
			var parts = v.Split( ':', 2 );
			if ( parts[0] == localStrLong || parts[0] == localStrUlong )
				set.Add( parts[1] );
		}

		return set;
	}

	private (int Count, bool IsRatedByMe) GetRatingDisplay( SbRow row, string ratingType )
	{
		var backendCount = ratingType switch
		{
			"love" => row.Player?.RatingLove ?? 0,
			"funny" => row.Player?.RatingFunny ?? 0,
			"cool" => row.Player?.RatingCool ?? 0,
			"shitty" => row.Player?.RatingShitty ?? 0,
			"gay" => row.Player?.RatingGay ?? 0,
			_ => 0
		};

		var myRatings = GetMyRatingTypes( row );
		var hasInBackend = myRatings.Contains( ratingType );
		var now = RealTime.Now;

		if ( !_pendingRatings.TryGetValue( row.SteamId, out var byType )
			|| !byType.TryGetValue( ratingType, out var pending ) )
		{
			return (backendCount, hasInBackend);
		}

		if ( now - pending.Time < SyncDelaySeconds )
		{
			var count = backendCount;
			if ( pending.IntentOn && !hasInBackend )
				count += 1;
			if ( !pending.IntentOn && hasInBackend )
				count = Math.Max( 0, count - 1 );
			return (count, pending.IntentOn);
		}

		var displayedCount = backendCount;
		var isRatedByMe = hasInBackend;
		if ( pending.IntentOn && !hasInBackend )
		{
			displayedCount = backendCount + 1;
			isRatedByMe = true;
		}
		else if ( !pending.IntentOn && hasInBackend )
		{
			displayedCount = Math.Max( 0, backendCount - 1 );
			isRatedByMe = false;
		}

		return (displayedCount, isRatedByMe);
	}

	private void ToggleExpanded( string steamId )
	{
		_expandedSteamId = _expandedSteamId == steamId ? "" : steamId;
		StateHasChanged();
	}

	private void OpenSteamProfile( ulong steamId )
	{
		if ( steamId == 0 )
			return;
		Game.Overlay.ShowPlayer( steamId );
	}

	private void OnRatingClicked( string targetSteamId, string ratingType, SbRow row )
	{
		if ( row.IsDummy )
			return;

		var myRatings = GetMyRatingTypes( row );
		var hasInBackend = myRatings.Contains( ratingType );
		if ( !_pendingRatings.TryGetValue( targetSteamId, out var byType ) )
		{
			byType = new Dictionary<string, PendingRating>( StringComparer.Ordinal );
			_pendingRatings[targetSteamId] = byType;
		}

		var targetOn = byType.TryGetValue( ratingType, out var pending )
			? !pending.IntentOn
			: !hasInBackend;
		byType[ratingType] = new PendingRating { IntentOn = targetOn, Time = RealTime.Now };

		ScoreboardHandler.RpcGiveRating( targetSteamId, ratingType );
		StateHasChanged();
	}

	private static void HandleAdminAction( string steamId, string action )
	{
		if ( !ulong.TryParse( steamId, out var id ) )
			return;

		switch ( action )
		{
			case "kick":
				XAdminActions.Kick( id );
				break;
			case "ban_1h":
				XAdminActions.Ban( id, "Banned for 1 hour", 60 );
				break;
			case "ban_perm":
				XAdminActions.Ban( id, "Permanently banned", 0 );
				break;
			case "mute":
				var target = Connection.All.FirstOrDefault( c => c.SteamId.ValueUnsigned == id );
				if ( target is not null )
				{
					var pd = PlayerData.For( target );
					if ( pd is not null )
						XAdminActions.Mute( id, !pd.IsMuted );
				}

				break;
		}
	}

	private static string GetPlayerRank( ulong steamId, PlayerData playerData )
	{
		return XAdmin.GetVisibleRank( steamId, playerData );
	}

	private static string FormatPlaytimeRow( PlayerData p )
	{
		var t = p?.Components.Get<UTimeTracker>()?.TotalTime ?? 0d;
		return PlaytimeFormat.FormatScoreboardTimeline( t );
	}

	private static int GetSpeedKmhForPlayerData( PlayerData p )
	{
		if ( p is null || !p.IsValid() )
			return 0;
		var scene = Game.ActiveScene;
		if ( scene is null || !scene.IsValid() )
			return 0;
		// Не вызывать pl.PlayerId: геттер бьёт NRE, пока PlayerData ещё не приехал по сети.
		var player = scene.GetAllComponents<Player>()
			.FirstOrDefault( pl => pl.IsValid() && pl.PlayerData is not null && pl.PlayerData.PlayerId == p.PlayerId );
		if ( !player.IsValid() )
			return 0;
		var rec = player.GameObject.Components.Get<PlayerMaxSpeedRecord>();
		if ( !rec.IsValid() )
			return 0;
		return (int)MathF.Floor( rec.LastSampledSpeedKmh );
	}

	private static string GetCarDisplayName( string cloudId ) => cloudId switch
	{
		"lada2107" => "Lada 2107",
		"kamaz_bort" => "KamAZ",
		_ => cloudId
	};

	private static string FormatMoneyCompact( long money )
	{
		if ( money >= 1_000_000 )
			return FormattableString.Invariant( $"{money / 1_000_000.0:0.#}m$" );
		if ( money >= 1000 )
			return FormattableString.Invariant( $"{money / 1000.0:0.#}k$" );
		return FormattableString.Invariant( $"{money}$" );
	}

	/// <summary>
	/// sbdebug: каждая dummy-строка крутит «скорость/пинг» как у реальных игроков на колёсах — тот же хаос <see cref="BuildHash"/>, что ломает скролл.
	/// </summary>
	private static int GetDebugDummySimulatedSpeedKmh( int dummyIndex1Based )
	{
		var t = RealTime.Now;
		var phase = (float)( t * ( 2.5 + dummyIndex1Based * 0.12 ) );
		return (int)MathF.Floor( 40f + 180f * MathF.Sin( phase ) + dummyIndex1Based * 4f );
	}

	private static int GetDebugDummySimulatedPingMs( int dummyIndex1Based )
	{
		var t = RealTime.Now;
		var phase = (float)( t * ( 3.0 + dummyIndex1Based * 0.08 ) );
		return (int)MathF.Floor( MathF.Max( 0f, 20f + 110f * MathF.Sin( phase ) + dummyIndex1Based * 2f ) );
	}

	private IEnumerable<SbRow> GetSortedRows()
	{
		var rows = PlayerData.All
			.Where( p => p.IsValid() && p.SteamId > 0 )
			.Select( p =>
			{
				var sid = (ulong)p.SteamId;
				return new SbRow
				{
					Player = p,
					IsDummy = false,
					SteamId = sid.ToString(),
					Name = p.DisplayName ?? "Player",
					Rank = GetPlayerRank( sid, p ),
					Playtime = FormatPlaytimeRow( p ),
					CarName = string.IsNullOrWhiteSpace( p.ActiveVehicleId ) ? "—" : GetCarDisplayName( p.ActiveVehicleId ),
					ActiveStage = string.IsNullOrWhiteSpace( p.ActiveVehicleId ) ? -1 : Math.Clamp( p.ActiveTuneStage, 0, VeloxNeoDriveTuneHud.MaxTuneStage ),
					Ping = (int)p.Ping,
					IsMe = p.IsMe,
					Money = p.Money,
					JobTitle = string.IsNullOrWhiteSpace( p.JobTitle ) ? "Racer" : p.JobTitle,
					SpeedKmh = GetSpeedKmhForPlayerData( p )
				};
			} )
			.ToList();

		if ( ScoreboardHandler.IsDebugMode )
		{
			for ( var i = 1; i <= 20; i++ )
			{
				rows.Add( new SbRow
				{
					Player = null,
					IsDummy = true,
					SteamId = $"9999{i:00}",
					Name = $"Debug Player {i:00} (Dummy)",
					Rank = "player",
					Playtime = "99d:12:34:56",
					CarName = "Lada 2107",
					ActiveStage = i % 6,
					Ping = GetDebugDummySimulatedPingMs( i ),
					IsMe = false,
					Money = 10_000 + i * 100,
					JobTitle = "Racer",
					SpeedKmh = GetDebugDummySimulatedSpeedKmh( i )
				} );
			}
		}

		return rows
			.OrderByDescending( r => r.IsMe )
			.ThenByDescending( r => r.IsDummy )
			.ThenByDescending( r => r.Money );
	}

	private readonly struct SbRow
	{
		public PlayerData Player { get; init; }
		public bool IsDummy { get; init; }
		public string SteamId { get; init; }
		public string Name { get; init; }
		public string Rank { get; init; }
		public string Playtime { get; init; }
		public string CarName { get; init; }
		/// <summary> -1 = нет данных (другой игрок), 0 = Stock, 1-5 = Stage N. </summary>
		public int ActiveStage { get; init; }
		public int Ping { get; init; }
		public bool IsMe { get; init; }
		public long Money { get; init; }
		public string JobTitle { get; init; }
		public int SpeedKmh { get; init; }
	}

	protected override int BuildHash()
	{
		var h = HashCode.Combine(
			HashCode.Combine(
				_isOpen,
				_mouseUnlocked,
				_expandedSteamId,
				ScoreboardHandler.IsDebugMode,
				Networking.ServerName,
				Networking.MaxPlayers,
				ScoreboardPlayerCounts.PlayingWithRoster(),
				ScoreboardPlayerCounts.ConnectingWithoutRoster() ),
			RealTime.Now.CeilToInt() );

		foreach ( var p in PlayerData.All )
		{
			if ( !p.IsValid() )
				continue;
			var spd = GetSpeedKmhForPlayerData( p );
			var part = HashCode.Combine( h, p.SteamId, p.Money, p.RatingLove, p.RatingFunny, p.RatingCool, p.RatingShitty );
			h = HashCode.Combine( part, p.RatingGay, p.Voters?.Count ?? 0, spd, p.ActiveVehicleId, p.ActiveTuneStage );
		}

		foreach ( var kv in _pendingRatings )
		{
			h = HashCode.Combine( h, kv.Key.GetHashCode() );
			foreach ( var inner in kv.Value )
				h = HashCode.Combine( h, inner.Key.GetHashCode(), inner.Value.IntentOn, inner.Value.Time.GetHashCode() );
		}

		// sbdebug: симулируем дёрганный BuildHash как у 20 реальных игроков с меняющимся spd/ping (см. GetSpeedKmhForPlayerData в цикле выше).
		if ( ScoreboardHandler.IsDebugMode )
		{
			for ( var i = 1; i <= 20; i++ )
				h = HashCode.Combine( h, i, GetDebugDummySimulatedSpeedKmh( i ), GetDebugDummySimulatedPingMs( i ) );
		}

		return h;
	}
}
