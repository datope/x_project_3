using Sandbox.Diagnostics;
using System;

/// <summary>
/// Holds persistent player information like deaths, kills
/// </summary>
public sealed partial class PlayerData : Component
{
	/// <summary>
	/// Unique Id per each player and bot, equal to owning Player connection Id if it's a real player.
	/// </summary>
	[Property] public Guid PlayerId { get; set; }
	[Property] public long SteamId { get; set; } = -1L;
	[Property] public string DisplayName { get; set; }

	public Connection Connection => Connection.Find( PlayerId );
	[Sync] public string CurrentMap { get; set; }

	/// <summary>
	/// Is this player data me?
	/// </summary>
	public bool IsMe => PlayerId == Connection.Local.Id;

	/// <inheritdoc cref="Connection.Ping"/>
	public float Ping => Connection?.Ping ?? 0;


	private static readonly List<PlayerData> _allCache = [];
	private static readonly Dictionary<Guid, PlayerData> _byId = [];
	private static bool _cacheDirty = true;


	public static IEnumerable<PlayerData> All
	{
		get
		{
			if ( _cacheDirty )
				RefreshCache();
			return _allCache;
		}
	}


	private static PlayerData _cachedLocal;
	public static PlayerData Local
	{
		get
		{
			if ( !_cachedLocal.IsValid() )
				_cachedLocal = For( Connection.Local );

			return _cachedLocal;
		}
	}
	public static PlayerData For( Connection connection ) => For( connection.Id );
	public static PlayerData For( Guid playerId )
	{
		if ( playerId == Guid.Empty ) return null;

		if ( _cacheDirty ) RefreshCache();

		if ( _byId.TryGetValue( playerId, out var player ) )
		{
			if ( player != null && player.IsValid() )
				return player;
			else
				_byId.Remove( playerId );
		}

		for ( int i = 0; i < _allCache.Count; i++ )
		{
			var p = _allCache[i];
			if ( p != null && p.IsValid() && p.PlayerId == playerId )
			{
				_byId[playerId] = p;
				return p;
			}
		}

		return null;
	}

	private static void RefreshCache()
	{
		_allCache.Clear();
		_byId.Clear();

		var players = Game.ActiveScene.GetAll<PlayerData>();

		foreach ( var player in players )
		{
			if ( player != null && player.IsValid() && player.PlayerId != Guid.Empty )
			{
				_allCache.Add( player );
				_byId[player.PlayerId] = player;
			}
		}
		_cachedLocal = null;
		_cacheDirty = false;
	}

	public static void MarkCacheDirty()
	{
		_cacheDirty = true;
		_cachedLocal = null;
	}
	protected override void OnStart()
	{
		if ( !IsProxy )
			_cachedLocal = this;

		MarkCacheDirty();

		if ( !IsProxy )
			LoadFromLocal();
	}

	protected override void OnFixedUpdate()
	{
		ValidateBalances();
	}
	protected override void OnDestroy()
	{
		base.OnDestroy();

		if ( PlayerId != Guid.Empty && _byId.ContainsKey( PlayerId ) )
		{
			_byId.Remove( PlayerId );
		}

		if ( _cachedLocal == this )
		{
			_cachedLocal = null;
		}

		MarkCacheDirty();
	}

	[Rpc.Broadcast]
	private void RpcAddStat( string identifier, int amount = 1 )
	{
		Sandbox.Services.Stats.Increment( identifier, amount );
	}

	/// <summary>
	/// Called on the host, calls a RPC on the player and adds a stat
	/// </summary>
	/// <param name="identifier"></param>
	/// <param name="amount"></param>
	public void AddStat( string identifier, int amount = 1 )
	{
		if ( Application.CheatsEnabled ) return;

		Assert.True( Networking.IsHost, "PlayerData.AddStat is host-only!" );

		using ( Rpc.FilterInclude( Connection ) )
		{
			RpcAddStat( identifier, amount );
		}
	}

	//[Rpc.Host]
	public void Save()
	{
		ClientSave();
		//if ( Application.IsDedicatedServer )
		//	PlayerManager.Current.Save( this );
		//else using ( Rpc.FilterInclude( Connection ) )
		//		ClientSave();

	}

	//[Rpc.Broadcast( NetFlags.HostOnly )]
	private void ClientSave()
	{
		if ( IsLoaded )
			PlayerManager.Current.Save( this );
	}

	public bool IsLoaded { get; private set; }

	internal async void LoadFromLocal()
	{
		var dto = await PlayerManager.Current.GetDto( this );

		PlayerManager.Current.Load( this, dto );
		IsLoaded = true;
		IPlayerEvent.Post( x => x.OnDataLoaded() );
		RequestSpawn();
	}

	[Rpc.Host]
	private void RequestSpawn()
	{
		NetworkManager.Current.SpawnPlayer( this );
	}

}
