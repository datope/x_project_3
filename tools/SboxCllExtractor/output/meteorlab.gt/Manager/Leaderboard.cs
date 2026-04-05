using Sandbox.Driving;
using System.Threading;
using System.Threading.Tasks;
using static Sandbox.Services.Leaderboards;

namespace Sandbox;

public static class Leaderboard
{
	private static readonly HashSet<long> _hided = [];
	private static CancellationTokenSource _cts;

	private static Board2.Entry[] Filter( Board2 board, bool ascending = true )
	{
		var filtered = board.Entries.Where( x => !_hided.Contains( x.SteamId ) );

		return ascending
			? [.. filtered.OrderBy( x => x.Value ).ThenByDescending( x => x.Timestamp )]
			: [.. filtered.OrderByDescending( x => x.Value ).ThenByDescending( x => x.Timestamp )];
	}

	private static CancellationToken ResetToken()
	{
		_cts?.Cancel();
		_cts = new CancellationTokenSource();
		return _cts.Token;
	}

	private static async Task<Board2.Entry[]> FetchBoard(
		string stat,
		Action<Board2> configure,
		int maxEntries = 50,
		bool centerOnMe = false,
		bool ascending = true,
		CancellationToken cancellationToken = default )
	{
		var board = GetFromStat( stat );
		configure( board );
		board.MaxEntries = maxEntries;

		if ( centerOnMe )
			board.CenterOnMe();

		await board.Refresh( cancellationToken );
		return Filter( board, ascending );
	}

	public static Task<Board2.Entry[]> GetTotalDriftPoints( int maxEntries = 50, bool centerOnMe = false ) =>
		FetchBoard( "total_drift_points", b => b.SetAggregationSum(), maxEntries, centerOnMe, ascending: false );

	public static Task<Board2.Entry[]> GetMaxDriftPoints( int maxEntries = 50, bool centerOnMe = false ) =>
		FetchBoard( "total_drift_points", b => b.SetAggregationMax(), maxEntries, centerOnMe, ascending: false );

	public static Task<Board2.Entry[]> GetTotalDriftTime( int maxEntries = 50, bool centerOnMe = false ) =>
		FetchBoard( "total_drift_time", b => b.SetAggregationSum(), maxEntries, centerOnMe, ascending: false );

	public static Task<Board2.Entry[]> GetMaxDriftTime( int maxEntries = 50, bool centerOnMe = false ) =>
		FetchBoard( "total_drift_time", b => b.SetAggregationMax(), maxEntries, centerOnMe, ascending: false );

	public static Task<Board2.Entry[]> GetWinInfoByBestTimeByCar( RaceTrack track, int maxEntries = 50, string filter = "", bool centerOnMe = false )
	{
		var token = ResetToken();
		var stat = string.IsNullOrEmpty( filter )
			? track.WinIdent
			: $"{track.WinIdent}_{filter.ToAppropriateName()}";

		return FetchBoard( stat, b =>
		{
			b.SetAggregationMin();
			b.SetSortAscending();
		}, maxEntries, centerOnMe, ascending: true, cancellationToken: token );
	}

	public static Task<Board2.Entry[]> GetRaceFailCount( RaceTrack track, int maxEntries = 50, bool centerOnMe = false ) =>
		FetchBoard( track.FailIdent, b => b.SetAggregationSum(), maxEntries, centerOnMe, ascending: false );
}
