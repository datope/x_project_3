public sealed partial class Player
{
	[Property] public Guid PlayerId { get; set; }
	public bool IsLocalPlayer => !IsProxy;
	public string Name => Connection?.DisplayName ?? "Unknown";
	public PlayerData Data => PlayerData.For( Connection );
	public Connection Connection => Connection.Find( PlayerId );

	private static readonly List<Player> _allCache = [];
	private static readonly Dictionary<Guid, Player> _byId = [];
	private static bool _cacheDirty = true;

	public static IEnumerable<Player> All
	{
		get
		{
			if ( _cacheDirty )
				RefreshCache();
			return _allCache;
		}
	}


	private static Player _cachedLocal;
	public static Player Local
	{
		get
		{
			if ( !_cachedLocal.IsValid() || !_cachedLocal.IsLocalPlayer )
				_cachedLocal = For( Connection.Local );

			return _cachedLocal;
		}
	}
	public static Player For( Connection connection ) => For( connection.Id );
	public static Player For( Guid playerId )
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

		var players = Game.ActiveScene.Components.GetAll<Player>( FindMode.EverythingInSelfAndDescendants );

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
		base.OnStart();

		if ( IsLocalPlayer )
		{
			_cachedLocal = this;
		}

		MarkCacheDirty();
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
}
