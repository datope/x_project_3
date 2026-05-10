using Sandbox;
using System.Text.Json.Serialization;

/// <summary>
/// Tracks which connection spawned this object
/// </summary>
public sealed class Ownable : Component, IPhysgunEvent, IToolgunEvent
{
	public const int SpawnLimitPerPlayer = 5;
	public const int ConstraintSpawnLimitPerPlayer = 10;

	/// <summary>
	/// Toolgun constraint helpers (weld, rope, hydraulic, etc.) — counted separately from removable props.
	/// </summary>
	public const string ToolConstraintTag = "tool_constraint";

	[Sync( SyncFlags.FromHost )]
	private Guid _ownerId { get; set; }

	/// <summary>
	/// I would fucking love to be able to Sync these..
	/// And it would just do this exact behaviour. Why not?
	/// </summary>
	[Property, ReadOnly, JsonIgnore]
	public Connection Owner
	{
		get => Connection.All.FirstOrDefault( c => c.Id == _ownerId );
		set => _ownerId = value?.Id ?? Guid.Empty;
	}

	public static Ownable Set( GameObject go, Connection owner )
	{
		var ownable = go.GetOrAddComponent<Ownable>();
		ownable.Owner = owner;
		return ownable;
	}

	public static void MarkAsPlayerToolConstraint( GameObject go, Connection owner )
	{
		go.Tags.Add( ToolConstraintTag );
		Set( go, owner );
	}

	/// <summary>
	/// When enabled, players can only physgun/toolgun objects they own.
	/// Developers are always exempt. On by default.
	/// </summary>
	[Title( "Prop Protection" )]
	[ConVar( "sb.ownership_checks", ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting, Help = "Enforce ownership, players can only interact with their own props." )]
	public static bool OwnershipChecks { get; set; } = true;

	bool CallerHasAccess( Connection caller ) => HasAccess( caller, Owner );

	public static int CountSpawnedFor( Connection owner, Scene scene = null )
	{
		if ( owner is null )
			return 0;

		var ownerId = owner.Id;
		var count = 0;

		foreach ( var currentScene in Scene.All )
		{
			if ( currentScene is null || !currentScene.IsValid )
				continue;

			count += CountSpawnedForScene( ownerId, currentScene );
		}

		return count;
	}

	private static int CountSpawnedForScene( Guid ownerId, Scene scene )
	{
		var count = 0;

		foreach ( var ownable in scene.GetAllComponents<Ownable>() )
		{
			if ( !ownable.IsValid() || !ownable.GameObject.IsValid() )
				continue;

			if ( !ownable.GameObject.Tags.Contains( "removable" ) )
				continue;

			if ( ownable.GameObject.Tags.Contains( GameManager.TruckCargoTag ) )
				continue;

			// Tags can match parents — constraint nodes are parented under removable props but must not count toward prop limit.
			if ( ownable.GameObject.Tags.Contains( ToolConstraintTag ) )
				continue;

			if ( ownable.GameObject.Tags.Contains( GameManager.XCarLadaTag ) || ownable.GameObject.Tags.Contains( GameManager.XCarKamazTag ) )
				continue;

			if ( ownable.Owner?.Id == ownerId )
				count++;
		}

		return count;
	}

	public static int CountConstraintSpawnedFor( Connection owner, Scene scene = null )
	{
		if ( owner is null )
			return 0;

		var ownerId = owner.Id;
		var count = 0;

		foreach ( var currentScene in Scene.All )
		{
			if ( currentScene is null || !currentScene.IsValid )
				continue;

			count += CountConstraintSpawnedForScene( ownerId, currentScene );
		}

		return count;
	}

	private static int CountConstraintSpawnedForScene( Guid ownerId, Scene scene )
	{
		var count = 0;

		foreach ( var ownable in scene.GetAllComponents<Ownable>() )
		{
			if ( !ownable.IsValid() || !ownable.GameObject.IsValid() )
				continue;

			if ( !ownable.GameObject.Tags.Contains( ToolConstraintTag ) )
				continue;

			if ( ownable.GameObject.Tags.Contains( GameManager.XCarLadaTag ) || ownable.GameObject.Tags.Contains( GameManager.XCarKamazTag ) )
				continue;

			if ( ownable.Owner?.Id == ownerId )
				count++;
		}

		return count;
	}

	public static bool CanSpawnMore( Connection owner, Scene scene = null, int amount = 1 )
	{
		if ( owner is null )
			return false;

		if ( Sandbox.XAdmin.IsDeveloper( owner ) )
			return true;

		amount = Math.Max( 1, amount );
		return CountSpawnedFor( owner, scene ) + amount <= SpawnLimitPerPlayer;
	}

	public static bool CanSpawnMoreConstraints( Connection owner, Scene scene = null, int amount = 1 )
	{
		if ( owner is null )
			return false;

		if ( Sandbox.XAdmin.IsDeveloper( owner ) )
			return true;

		amount = Math.Max( 1, amount );
		return CountConstraintSpawnedFor( owner, scene ) + amount <= ConstraintSpawnLimitPerPlayer;
	}

	public static void SendSpawnLimitWarning( Connection owner )
	{
		SendLimitNotice( owner, $"Spawn limit reached: maximum {SpawnLimitPerPlayer} items." );
	}

	public static void SendConstraintSpawnLimitWarning( Connection owner )
	{
		SendLimitNotice( owner, $"Spawn limit reached: maximum {ConstraintSpawnLimitPerPlayer} constraint items." );
	}

	public static void SendCloudSpawnLimitWarning( Connection owner )
	{
		SendLimitNotice( owner, "Wait for the previous item to finish loading." );
	}

	public static void SendPropPlacementZoneNotice( Connection owner )
	{
		SendLimitNotice( owner, "You cannot place your stuff here." );
	}

	private static void SendLimitNotice( Connection owner, string message )
	{
		if ( owner is null )
			return;

		using ( Rpc.FilterInclude( owner ) )
		{
			ShowLimitNotice( message );
		}
	}

	[Rpc.Broadcast]
	private static void ShowLimitNotice( string message )
	{
		if ( Application.IsDedicatedServer )
			return;

		Sandbox.UI.Notices.AddNotice( "!", Color.Yellow, message, 5f );
		Sound.Play( "sounds/ui/popup.open.sound" );
	}

	public static bool HasAccess( Connection caller, Connection owner )
	{
		if ( !OwnershipChecks ) return true;
		if ( caller is null ) return false;
		if ( Sandbox.XAdmin.IsDeveloper( caller ) ) return true;
		if ( owner is null ) return true;
		return owner == caller;
	}

	public static bool HasAccessToObject( Connection caller, GameObject target )
	{
		if ( !OwnershipChecks ) return true;
		if ( caller is null ) return false;
		if ( Sandbox.XAdmin.IsDeveloper( caller ) ) return true;
		if ( !target.IsValid() ) return false;

		var ownable = FindInSelfOrAncestors( target );
		if ( ownable.IsValid() )
			return HasAccess( caller, ownable.Owner );

		for ( var current = target; current.IsValid(); current = current.Parent )
		{
			var net = current.Network;
			if ( !net.Active )
				continue;

			if ( net.Owner is { } owner )
				return owner == caller;

			if ( net.CreatorId != Guid.Empty )
				return net.CreatorId == caller.Id;
		}

		return true;
	}

	public static Ownable FindInSelfOrAncestors( GameObject target )
	{
		for ( var current = target; current.IsValid(); current = current.Parent )
		{
			if ( current.Components.TryGet<Ownable>( out var ownable ) )
				return ownable;
		}

		return null;
	}

	void IPhysgunEvent.OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( !CallerHasAccess( e.Grabber ) )
			e.Cancelled = true;
	}

	void IToolgunEvent.OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( !CallerHasAccess( e.User ) )
			e.Cancelled = true;
	}
}
