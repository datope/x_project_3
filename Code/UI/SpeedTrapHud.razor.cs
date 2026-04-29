using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sandbox.UI;

[Title( "Speed trap readout" )]
[Category( "UI" )]
public sealed partial class SpeedTrapHud : PanelComponent
{
	// ─── Public contract ──────────────────────────────────────────────────────

	public sealed class ShowArgs
	{
		public float   SpeedKmh     { get; init; }
		public bool    IsNewPb      { get; init; }
		public float?  PrevBestKmh  { get; init; }
		public string  TrapId       { get; init; } = "";
		public string  TrapLabel    { get; init; } = "Speed Trap";
		public long    LocalSteamId { get; init; }
	}

	public sealed class LbRow
	{
		public long    SteamId   { get; init; }
		public int    Place     { get; init; }
		public string Name      { get; init; } = "";
		public float  Kmh       { get; init; }
		public bool   IsLocal   { get; init; }
		public bool   IsTop1    { get; init; }
		public bool   GapAbove  { get; init; }
	}

	// ─── Singleton ────────────────────────────────────────────────────────────

	private static SpeedTrapHud _instance;

	[Property, Group( "Display" )] public float ShowSeconds { get; set; } = 4.5f;

	// ─── State ────────────────────────────────────────────────────────────────

	private bool        _visible;
	private float       _hideAfter;
	private ShowArgs    _args          = new();
	private List<LbRow> _lbRows        = new();
	private int         _nameRevision  = -1;
	private int         _statsRevision = -1;
	private bool        _usingApiRows;

	// ─── Static entry point ───────────────────────────────────────────────────

	public static void Show( ShowArgs args, bool refreshImmediately = true )
	{
		if ( _instance is not { IsValid: true } || !Game.IsPlaying )
			return;

		_instance._args          = args;
		_instance._lbRows        = new List<LbRow>();
		_instance._nameRevision  = SteamPersonaCache.Revision;
		_instance._statsRevision = PlayerStatsHttp.Revision;
		_instance._usingApiRows  = false;
		_instance._visible       = true;
		_instance._hideAfter     = (float)Time.Now + _instance.ShowSeconds;
		if ( refreshImmediately )
			_instance.RefreshRowsFromApi();
	}

	public static void RefreshLeaderboard( ShowArgs args )
	{
		if ( _instance is not { IsValid: true } || !Game.IsPlaying )
			return;
		if ( !_instance._visible || args.TrapId != _instance._args.TrapId || Math.Abs( args.SpeedKmh - _instance._args.SpeedKmh ) > 0.001f )
			return;
		_instance.RefreshRowsFromApi();
	}

	private void RefreshRowsFromApi()
	{
		if ( string.IsNullOrWhiteSpace( _args.TrapId ) )
			return;

		_ = RefreshRowsFromApiAsync( _args );
	}

	private async Task RefreshRowsFromApiAsync( ShowArgs args )
	{
		var page = await LeaderboardsHttp.GetPageAsync( "speedtrap", args.TrapId, 0, 3, args.LocalSteamId );
		await GameTask.MainThread();

		if ( !_visible || args.TrapId != _args.TrapId || Math.Abs( args.SpeedKmh - _args.SpeedKmh ) > 0.001f )
			return;

		if ( page is null )
			return;

		_lbRows = BuildVisibleRowsFromPage( args, page );
		_nameRevision = SteamPersonaCache.Revision;
		_statsRevision = PlayerStatsHttp.Revision;
		_usingApiRows = true;
	}

	private static List<LbRow> BuildVisibleRowsFromPage( ShowArgs args, LeaderboardsHttp.LeaderboardPage page )
	{
		var rows = page.Rows.Select( row =>
		{
			SteamPersonaCache.EnsureFetched( row.SteamId );
			return new LbRow
			{
				SteamId = row.SteamId,
				Place = row.Place,
				Name = ResolveName( row.SteamId, row.DisplayName ),
				Kmh = (float)row.Value,
				IsLocal = row.SteamId == args.LocalSteamId,
				IsTop1 = row.Place == 1,
			};
		} ).ToList();

		if ( page.SelfRow is not null && rows.All( row => !row.IsLocal ) )
		{
			SteamPersonaCache.EnsureFetched( page.SelfRow.SteamId );
			rows.Add( new LbRow
			{
				SteamId = page.SelfRow.SteamId,
				Place = page.SelfRow.Place,
				Name = ResolveName( page.SelfRow.SteamId, page.SelfRow.DisplayName ),
				Kmh = (float)page.SelfRow.Value,
				IsLocal = true,
				IsTop1 = page.SelfRow.Place == 1,
				GapAbove = page.SelfRow.Place > 4,
			} );
		}

		return rows;
	}

	// ─── Leaderboard builder ──────────────────────────────────────────────────

	private static List<LbRow> BuildVisibleRows( ShowArgs args )
	{
		if ( string.IsNullOrWhiteSpace( args.TrapId ) )
			return new List<LbRow>();

		// Collect everyone from snapshot who has an entry for this trap
		var entries = new List<(long steamId, float kmh)>();
		foreach ( var kv in PlayerStatsHttp.LastSnapshot )
		{
			if ( kv.Value?.SpeedtrapRecords is not { } rec )
				continue;
			if ( !rec.TryGetValue( args.TrapId, out var st ) || st is not { } || st.SpeedKmh <= 0f )
				continue;
			entries.Add( (kv.Key, st.SpeedKmh) );

			// Ensure async name fetch for every player in this trap's leaderboard
			SteamPersonaCache.EnsureFetched( kv.Key );
		}

		// Ensure local player appears and reflects the current (potentially new) speed
		if ( args.LocalSteamId != 0L )
		{
			var localIdx = entries.FindIndex( e => e.steamId == args.LocalSteamId );
			if ( localIdx >= 0 )
			{
				if ( args.SpeedKmh > entries[localIdx].kmh )
					entries[localIdx] = (args.LocalSteamId, args.SpeedKmh);
			}
			else if ( args.SpeedKmh > 0f )
			{
				entries.Add( (args.LocalSteamId, args.SpeedKmh) );
				SteamPersonaCache.EnsureFetched( args.LocalSteamId );
			}
		}

		if ( entries.Count == 0 )
			return new List<LbRow>();

		entries.Sort( (a, b) => b.kmh.CompareTo( a.kmh ) );

		var all = entries.Select( (e, i) => new LbRow
		{
			SteamId = e.steamId,
			Place   = i + 1,
			Name    = ResolveName( e.steamId ),
			Kmh     = e.kmh,
			IsLocal = e.steamId == args.LocalSteamId,
			IsTop1  = i == 0,
		} ).ToList();

		var localPlace = all.FirstOrDefault( r => r.IsLocal )?.Place ?? 0;
		if ( localPlace == 0 )
			return all.Take( 3 ).ToList();

		return SelectVisibleRows( all, localPlace );
	}

	private static string ResolveName( long id, string fallback = "" )
	{
		foreach ( var pd in PlayerData.All )
		{
			if ( pd is { IsValid: true } && pd.SteamId == id && !string.IsNullOrWhiteSpace( pd.DisplayName ) )
				return pd.DisplayName;
		}

		var cached = SteamPersonaCache.Resolve( id );
		if ( !string.IsNullOrWhiteSpace( cached ) && !cached.StartsWith( "#" ) )
			return cached;

		return string.IsNullOrWhiteSpace( fallback ) ? cached : fallback;
	}

	private static List<LbRow> SelectVisibleRows( List<LbRow> all, int localPlace )
	{
		// Top-3 only if player is in positions 1–2; rank 3+ gets context (above, me, below)
		if ( localPlace <= 2 )
			return all.Take( 3 ).ToList();

		var result = new List<LbRow>();
		var top1   = all[0];
		var above  = all[localPlace - 2];
		var me     = all[localPlace - 1];
		var below  = localPlace < all.Count ? all[localPlace] : null;

		result.Add( top1 );

		var gapAbove = above.Place > top1.Place + 1;
		result.Add( new LbRow
		{
			SteamId  = above.SteamId,
			Place    = above.Place,
			Name     = above.Name,
			Kmh      = above.Kmh,
			IsLocal  = above.IsLocal,
			IsTop1   = above.IsTop1,
			GapAbove = gapAbove,
		} );

		result.Add( me );
		if ( below is not null )
			result.Add( below );

		return result;
	}

	// ─── Lifecycle ────────────────────────────────────────────────────────────

	protected override void OnStart()
	{
		_instance = this;
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _instance == this )
			_instance = null;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left     = 0f;
		Panel.Style.Top      = 22f * Hud.Scale;
		Panel.Style.ZIndex   = 115;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		SetClass( "hide", hideHud || !_visible );

		if ( _visible && Time.Now >= (double)_hideAfter )
		{
			_visible = false;
			return;
		}

		if ( _visible && SteamPersonaCache.Revision != _nameRevision )
		{
			_lbRows       = RefreshRowNames( _lbRows );
			_nameRevision = SteamPersonaCache.Revision;
		}

		if ( _visible && !_usingApiRows && PlayerStatsHttp.Revision != _statsRevision )
		{
			_statsRevision = PlayerStatsHttp.Revision;
		}
	}

	private static List<LbRow> RefreshRowNames( IEnumerable<LbRow> rows ) =>
		rows.Select( row => new LbRow
		{
			SteamId = row.SteamId,
			Place = row.Place,
			Name = row.SteamId > 0 ? ResolveName( row.SteamId, row.Name ) : row.Name,
			Kmh = row.Kmh,
			IsLocal = row.IsLocal,
			IsTop1 = row.IsTop1,
			GapAbove = row.GapAbove,
		} ).ToList();

	// ─── Helpers for razor ────────────────────────────────────────────────────

	private string SpeedText => $"{(int)_args.SpeedKmh}";
	private string TrapLabel => _args.TrapLabel;
	private bool   IsNewPb   => _args.IsNewPb;
	private string DeltaText =>
		_args.PrevBestKmh.HasValue
			? $"{_args.PrevBestKmh.Value - _args.SpeedKmh:0.0} km/h lower than PB"
			: "";
	private bool   ShowDelta => !_args.IsNewPb && _args.PrevBestKmh.HasValue;
	private bool   HasLb     => _lbRows.Count > 0;

	private static string FormatKmh( float k ) => $"{k:0.0}";

	protected override int BuildHash() => HashCode.Combine(
		_visible,
		_hideAfter,
		_args.SpeedKmh,
		_args.IsNewPb,
		_args.TrapLabel,
		_lbRows.Count,
		_nameRevision,
		_statsRevision
	);
}
