
using System;

namespace Sandbox;


public sealed partial class ChatManager : GameObjectSystem, Component.INetworkListener
{
	public ChatManager( Scene scene ) : base( scene )
	{
	}

	public interface IEvents : ISceneEvent<IEvents>
	{
		public void OnMessage( ulong steamid, string nick, string message ) { }
	}

	[ConCmd( "say" )]
	public static void Say( string message )
	{
		Chat.IMessageListener.Post( x => x.OnMessageSend( message ) );
		AddTextInternal( message );
	}

	[Rpc.Broadcast]
	public static void AddTextInternal( string message )
	{
		if ( string.IsNullOrWhiteSpace( message ) ) return;
		ulong steamid = (ulong)Rpc.Caller.SteamId;
		string nick = Rpc.Caller.DisplayName;
		message = message.Truncate( 300 );
		Chat.AddMessage( Chat.MessageType.Player, message, steamid, nick );
		IEvents.Post( x => x.OnMessage( steamid, nick, message ) );
	}


	[Rpc.Broadcast( NetFlags.HostOnly )]
	public static void AddText( string name, string message )
	{
		Chat.AddMessage( Chat.MessageType.Player, message.Truncate( 300 ), 0, name );
	}

	void Component.INetworkListener.OnConnected( Connection channel )
	{
		BroadcastSystemMessage( $"{channel.DisplayName} has joined the game" );
	}

	void Component.INetworkListener.OnDisconnected( Connection channel )
	{
		BroadcastSystemMessage( $"{channel.DisplayName} has left the game" );
	}

	[Rpc.Broadcast]
	private static void BroadcastSystemMessage( string message )
	{
		if ( Application.IsHeadless ) return;
		Chat.AddMessage( Chat.MessageType.System, message );
	}
}
