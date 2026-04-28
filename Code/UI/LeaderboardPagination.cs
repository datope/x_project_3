using System.Collections.Generic;

namespace Sandbox.UI;

/// <summary>
/// Compact leaderboard pagination: first page, current ±1, last page; <c>-1</c> = gap (ellipsis).
/// </summary>
public static class LeaderboardPagination
{
	/// <param name="currentPage0">Active page, 0-based.</param>
	/// <param name="totalPages">Total page count (≥1).</param>
	public static List<int> GetPageIndicesWithEllipsis( int currentPage0, int totalPages )
	{
		if ( totalPages <= 1 )
			return new List<int>();

		var visible = new SortedSet<int> { 0 };
		var last = totalPages - 1;
		for ( var i = currentPage0 - 1; i <= currentPage0 + 1; i++ )
		{
			if ( i >= 0 && i < totalPages )
				visible.Add( i );
		}

		visible.Add( last );

		var result = new List<int>();
		int? prev = null;
		foreach ( var p in visible )
		{
			if ( prev.HasValue && p > prev.Value + 1 )
				result.Add( -1 );
			result.Add( p );
			prev = p;
		}

		return result;
	}
}
