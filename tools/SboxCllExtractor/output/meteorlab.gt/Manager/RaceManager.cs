using Sandbox.Diagnostics;
using System;

namespace Sandbox;

public sealed class RaceManager : GameObjectSystem
{
	public RaceManager( Scene scene ) : base( scene )
	{
	}

	public static NetDictionary<Guid, string> PlayerRace { get; } = [];


	//[Rpc.Host]
	public static void StartRace( string ident )
	{
		var caller = Connection.Local;
		var callerId = caller.Id;
		Assert.False( PlayerRace.ContainsKey( callerId ), $"WTF BRO?? {caller} cheater!!!" );

		PlayerRace[callerId] = ident;
	}



	//[Rpc.Host]
	public static void FinishRace( string ident, ulong reward )
	{
		var caller = Connection.Local;
		var callerId = caller.Id;
		Assert.True( PlayerRace.TryGetValue( callerId, out var race ) && race == ident, $"WTF BRO?? {race} is not {ident}. {caller} cheater!!!" );

		var data = PlayerData.For( caller );

		if ( data.IsValid() )
		{
			data.WalletBalance += reward;
			Log.Info( $"[RaceTrack] {ident} Finish {data.SteamId}({data.DisplayName}) Reward: ${reward}" );
		}
		PlayerRace.Remove( callerId );
	}


	//[Rpc.Host]
	public static void FailRace( string ident )
	{
		var caller = Connection.Local;
		var callerId = caller.Id;
		Assert.True( PlayerRace.TryGetValue( callerId, out var race ) && race == ident, $"WTF BRO?? {race} is not {ident}. {caller} cheater!!!" );

		var data = PlayerData.For( caller );

		if ( data.IsValid() )
		{
			Log.Info( $"[RaceTrack] {ident} Fail {data.SteamId}({data.DisplayName})" );
		}
		PlayerRace.Remove( callerId );
	}


}
