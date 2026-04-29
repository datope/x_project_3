using Sandbox;

namespace Sandbox.UI;

/// <summary>
/// Header counts aligned with roster rows. Engine <see cref="Connection.IsConnecting"/> is often unreliable;
/// a <see cref="PlayerData"/> row with <see cref="PlayerData.SteamId"/> &gt; 0 marks someone who belongs in the list.
/// </summary>
internal static class ScoreboardPlayerCounts
{
	internal static bool IsRosterPlayer( PlayerData p ) =>
		p is { IsValid: true } && p.SteamId > 0;

	internal static int PlayingWithRoster()
	{
		var n = 0;
		foreach ( var p in PlayerData.All )
		{
			if ( IsRosterPlayer( p ) )
				n++;
		}
		return n;
	}

	internal static int ConnectingWithoutRoster()
	{
		var localId = Connection.Local?.Id ?? default;

		var n = 0;
		foreach ( var c in Connection.All )
		{
			if ( c is null )
				continue;
			if ( localId != default && c.Id == localId )
				continue;

			var pd = PlayerData.For( c );
			if ( IsRosterPlayer( pd ) )
				continue;

			n++;
		}

		return n;
	}
}
