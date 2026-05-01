using Sandbox;
using Sandbox.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandbox;

public sealed class XAdmin : GameObjectSystem<XAdmin>
{
	public XAdmin( Scene scene ) : base( scene )
	{
	}

	public static long SuperAdminSteamId => 76561198089429852;

	private static readonly HashSet<long> DeveloperSteamIds = new()
	{
		76561198089429852,
		76561198146628824
	};

	/// <summary>
	/// Devs who temporarily masked their privileges. ConCmds still work; RPC admin checks return false.
	/// </summary>
	private static readonly HashSet<long> DisguisedDevs = new();
	private static readonly Dictionary<long, string> DisguisedOriginalRanks = new();

	public static bool IsDeveloperSteamId( long steamId ) => DeveloperSteamIds.Contains( steamId );

	public static bool CanUseDevTools( Connection channel )
	{
		return channel is not null && IsDeveloperSteamId( (long)channel.SteamId );
	}

	public static bool IsDeveloper( Connection channel )
	{
		if ( channel is null ) return false;
		var id = (long)channel.SteamId;
		return IsDeveloperSteamId( id ) && !DisguisedDevs.Contains( id );
	}

	public static bool IsAdmin( Connection channel ) => IsDeveloper( channel );

	public static bool IsSuperAdmin( Connection channel ) => IsDeveloper( channel );

	/// <summary> Disguise does NOT remove ban immunity — devs can never be banned. </summary>
	public static bool IsBanImmune( long steamId ) =>
		IsDeveloperSteamId( steamId );

	public static bool IsDisguised( long steamId ) =>
		DisguisedDevs.Contains( steamId );

	public static string GetVisibleRank( long steamId, PlayerData playerData )
	{
		if ( playerData?.IsDisguisedAdmin == true || IsDisguised( steamId ) )
			return "player";

		if ( steamId == SuperAdminSteamId )
			return "superadmin";

		if ( playerData is null || string.IsNullOrWhiteSpace( playerData.Rank ) )
			return "player";

		return playerData.Rank.ToLowerInvariant();
	}

	public static string GetVisibleRank( ulong steamId, PlayerData playerData ) =>
		GetVisibleRank( (long)steamId, playerData );

	public static void ApplyDisguiseState( PlayerData playerData )
	{
		if ( playerData is null || !playerData.IsValid() )
			return;

		var steamId = playerData.SteamId;
		if ( !IsDeveloperSteamId( steamId ) )
			return;

		if ( DisguisedDevs.Contains( steamId ) )
		{
			if ( !DisguisedOriginalRanks.ContainsKey( steamId ) )
				DisguisedOriginalRanks[steamId] = string.IsNullOrWhiteSpace( playerData.Rank ) ? "player" : playerData.Rank;

			playerData.IsDisguisedAdmin = true;
			playerData.Rank = "player";
			return;
		}

		playerData.IsDisguisedAdmin = false;
		if ( DisguisedOriginalRanks.TryGetValue( steamId, out var originalRank ) )
		{
			playerData.Rank = string.IsNullOrWhiteSpace( originalRank ) ? "player" : originalRank;
			DisguisedOriginalRanks.Remove( steamId );
		}
	}

	public static void ToggleDisguise( Connection channel )
	{
		if ( channel is null )
			return;

		var steamId = (long)channel.SteamId;
		if ( !IsDeveloperSteamId( steamId ) )
			return;

		var nowDisguised = !DisguisedDevs.Contains( steamId );
		if ( nowDisguised )
			DisguisedDevs.Add( steamId );
		else
			DisguisedDevs.Remove( steamId );

		var pd = PlayerData.For( channel );
		ApplyDisguiseState( pd );

		Log.Info( nowDisguised
			? $"XAdmin: {channel.DisplayName} disguise ON — appearing as regular player."
			: $"XAdmin: {channel.DisplayName} disguise OFF — admin privileges restored." );
	}

	[ConCmd( "xadmin_disguise" )]
	public static void XAdminDisguiseCommand()
	{
		if ( !CanUseDevTools( Connection.Local ) )
		{
			Log.Warning( "XAdmin: you are not a developer." );
			return;
		}

		ToggleDisguise( Connection.Local );
	}

	[ConCmd( "xadmin" )]
	public static void XAdminCommand( string arg1 = "" )
	{
		if ( arg1 == "open" )
		{
			if ( !CanUseDevTools( Connection.Local ) )
			{
				Log.Warning( "XAdmin: Access denied. You are not a developer." );
				return;
			}

			// Use Game.ActiveScene for static access to the scene
			var panel = Game.ActiveScene.GetAllComponents<XAdminPanel>().FirstOrDefault();
			
			if ( panel is null || !panel.IsValid() )
			{
				Log.Info( "XAdmin: UI not found, creating..." );
				
				// Try to find a screen panel to attach to
				var screenPanel = Game.ActiveScene.GetAllComponents<ScreenPanel>().FirstOrDefault();
				GameObject parent = screenPanel?.GameObject ?? new GameObject( true, "XAdmin Root" );
				
				if ( screenPanel == null )
				{
					parent.AddComponent<ScreenPanel>();
				}

				var uiGo = new GameObject( true, "XAdmin Panel" );
				uiGo.Parent = parent;
				panel = uiGo.AddComponent<XAdminPanel>();
			}

			if ( panel.IsValid() )
			{
				panel.Open();
				Log.Info( "XAdmin: Panel opened." );
			}
		}
	}
}

public static class XAdminActions
{
	public static string FormatBanDuration( TimeSpan remaining, int fallbackMinutes = 0 )
	{
		var totalMinutes = remaining > TimeSpan.Zero
			? (int)Math.Ceiling( remaining.TotalMinutes )
			: fallbackMinutes;

		if ( totalMinutes <= 0 )
			return "permanently";

		if ( totalMinutes >= 1440 )
		{
			var days = (int)Math.Ceiling( totalMinutes / 1440d );
			return days == 1 ? "1 day left" : $"{days} days left";
		}

		if ( totalMinutes >= 60 )
		{
			var hours = (int)Math.Ceiling( totalMinutes / 60d );
			return hours == 1 ? "1 hour left" : $"{hours} hours left";
		}

		return totalMinutes == 1 ? "1 minute left" : $"{totalMinutes} minutes left";
	}

	public static string BuildBanKickReason( string reason, int durationMinutes, DateTimeOffset? bannedUntilUtc = null )
	{
		var remaining = bannedUntilUtc is DateTimeOffset untilUtc ? untilUtc - DateTimeOffset.UtcNow : TimeSpan.Zero;
		if ( durationMinutes <= 0 && remaining <= TimeSpan.Zero )
			return "Your ban is permanent.";

		var cleanReason = string.IsNullOrWhiteSpace( reason ) ? "No reason provided" : reason.Trim().TrimEnd( '.', '!', '?' );
		var durationText = FormatBanDuration( remaining, durationMinutes );
		return $"{cleanReason}. {durationText}.";
	}

	[Rpc.Host]
	public static void Kick( ulong steamId, string reason = "Kicked by admin" )
	{
		if ( !XAdmin.IsAdmin( Rpc.Caller ) ) return;
		
		var target = Connection.All.FirstOrDefault( x => x.SteamId.ValueUnsigned == steamId );
		if ( target is not null )
		{
			target.Kick( reason );
			Log.Info( $"XAdmin: {Rpc.Caller.DisplayName} kicked {target.DisplayName} ({reason})" );
		}
	}

	/// <param name="durationMinutes">Timed ban; &lt;= 0 = permanent (scoreboard: 60 = 1h).</param>
	[Rpc.Host]
	public static void Ban( ulong steamId, string reason = "Banned by admin", int durationMinutes = 0 )
	{
		if ( !XAdmin.IsAdmin( Rpc.Caller ) ) return;

		var steam64 = (long)steamId;
		if ( !SteamIdRules.IsUsableSteam64Id( steam64 ) ) return;
		if ( XAdmin.IsBanImmune( steam64 ) ) return;

		var callerLabel = Rpc.Caller?.DisplayName ?? "?";

		GameTask.RunInThreadAsync( async () =>
		{
			try
			{
				var result = await PlayerBanHttp.TryUpsertBanAsync( steamId, reason ?? "", durationMinutes );
				await GameTask.MainThread();

				if ( !Networking.IsHost )
					return;

				var target = Connection.All.FirstOrDefault( x => x.SteamId.ValueUnsigned == steamId );
				if ( target is null )
					return;

				if ( result.Success )
				{
					PlayerBanHttp.CacheBan( (long)steamId, reason ?? "", durationMinutes );
					var kickReason = BuildBanKickReason( reason, durationMinutes, result.BannedUntilUtc );
					target.Kick( kickReason );
					Log.Info( $"XAdmin: {callerLabel} banned {target.DisplayName} ({kickReason})" );
				}
				else
				{
					Log.Warning( $"XAdmin: ban API failed for {target.DisplayName}; player was not kicked" );
				}
			}
			catch ( Exception e )
			{
				Log.Warning( e, "XAdminActions.Ban failed" );
			}
		} );
	}

	[Rpc.Host]
	public static void Unban( ulong steamId )
	{
		if ( !XAdmin.IsAdmin( Rpc.Caller ) ) return;

		var steam64 = (long)steamId;
		if ( !SteamIdRules.IsUsableSteam64Id( steam64 ) ) return;

		var callerLabel = Rpc.Caller?.DisplayName ?? "?";

		GameTask.RunInThreadAsync( async () =>
		{
			try
			{
				var success = await PlayerBanHttp.TryRemoveBanAsync( steamId );
				await GameTask.MainThread();

				if ( !Networking.IsHost )
					return;

				if ( success )
					Log.Info( $"XAdmin: {callerLabel} unbanned {steamId}" );
				else
					Log.Warning( $"XAdmin: unban API failed for {steamId}" );
			}
			catch ( Exception e )
			{
				Log.Warning( e, "XAdminActions.Unban failed" );
			}
		} );
	}

	/// <summary>
	/// Toggles disguise for the calling dev. Bypasses IsAdmin check intentionally
	/// so it can also be called while already disguised (to un-disguise).
	/// </summary>
	[Rpc.Host]
	public static void ToggleDisguise()
	{
		XAdmin.ToggleDisguise( Rpc.Caller );
	}

	[Rpc.Host]
	public static void Mute( ulong steamId, bool mute )
	{
		if ( !XAdmin.IsAdmin( Rpc.Caller ) ) return;
		
		var target = Connection.All.FirstOrDefault( x => x.SteamId.ValueUnsigned == steamId );
		if ( target is not null )
		{
			var pd = PlayerData.For( target );
			if ( pd is not null )
			{
				pd.IsMuted = mute;
				Log.Info( $"XAdmin: {Rpc.Caller.DisplayName} {(mute ? "muted" : "unmuted")} {target.DisplayName}" );
			}
		}
	}

}
