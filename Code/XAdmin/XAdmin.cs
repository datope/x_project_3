using Sandbox;
using Sandbox.UI;
using System.Linq;

namespace Sandbox;

public sealed class XAdmin : GameObjectSystem<XAdmin>
{
	public XAdmin( Scene scene ) : base( scene )
	{
	}

	public static long SuperAdminSteamId => 76561198089429852;

	public static bool IsAdmin( Connection channel )
	{
		if ( channel is null ) return false;
		if ( channel.SteamId.Value == SuperAdminSteamId ) return true;
		
		var pd = PlayerData.For( channel );
		if ( pd is not null )
		{
			return pd.Rank == "admin" || pd.Rank == "superadmin";
		}
		
		return false;
	}

	public static bool IsSuperAdmin( Connection channel )
	{
		if ( channel is null ) return false;
		if ( channel.SteamId.Value == SuperAdminSteamId ) return true;
		
		var pd = PlayerData.For( channel );
		if ( pd is not null )
		{
			return pd.Rank == "superadmin";
		}
		
		return false;
	}

	[ConCmd( "xadmin" )]
	public static void XAdminCommand( string arg1 = "" )
	{
		if ( arg1 == "open" )
		{
			if ( !IsAdmin( Connection.Local ) )
			{
				Log.Warning( "XAdmin: Access denied. You are not a superadmin." );
				return;
			}

			// Use Game.ActiveScene for static access to the scene
			var panel = Game.ActiveScene.GetAllComponents<XAdminPanel>().FirstOrDefault();
			
			if ( !panel.IsValid() )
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

	[Rpc.Host]
	public static void Ban( ulong steamId, string reason = "Banned by admin" )
	{
		if ( !XAdmin.IsAdmin( Rpc.Caller ) ) return;
		
		// For now just kick, ban needs storage
		var target = Connection.All.FirstOrDefault( x => x.SteamId.ValueUnsigned == steamId );
		if ( target is not null )
		{
			target.Kick( reason );
			Log.Info( $"XAdmin: {Rpc.Caller.DisplayName} banned {target.DisplayName} ({reason}) (placeholder)" );
		}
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

	[Rpc.Host]
	public static void Promote( ulong steamId, string rank )
	{
		if ( !XAdmin.IsSuperAdmin( Rpc.Caller ) ) return;
		
		var target = Connection.All.FirstOrDefault( x => x.SteamId.ValueUnsigned == steamId );
		if ( target is not null )
		{
			var pd = PlayerData.For( target );
			if ( pd is not null )
			{
				pd.Rank = rank;
				Log.Info( $"XAdmin: {Rpc.Caller.DisplayName} promoted {target.DisplayName} to {rank}" );
			}
		}
	}
}
