using Sandbox;
using Sandbox.Network;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Removes player-spawned removable props that enter forbidden spheres (spawn points + MapObjects hierarchy world positions).
/// Toolgun constraints cannot attach endpoints inside those spheres (<see cref="BaseConstraintToolMode"/> RPC host path).
/// Does not affect vehicles tagged <see cref="XCarLadaTag"/> or <see cref="XCarKamazTag"/>, or truck job cargo (<see cref="GameManager.TruckCargoTag"/>).
/// </summary>
public sealed partial class GameManager
{
	private const float MetersToInches = 39.3700787f;
	private const float ForbiddenPlacementRadiusMeters = 20f;
	private const float ForbiddenPlacementRadius = ForbiddenPlacementRadiusMeters * MetersToInches;
	private const float PlacementZoneSweepIntervalSeconds = 0.1f;
	private const float PlacementZoneDebugIntervalSeconds = 1f;

	private static bool _degriefDebug;
	private float _placementZoneSweepAccumulator;
	private float _placementZoneDebugAccumulator;

	private GameObject _cachedMapObjectsRoot;

	private readonly List<Vector3> _forbiddenPlacementCenters = new();
	private readonly HashSet<Guid> _placementZoneNoticeSent = new();

	[ConCmd( "degriefdebug", ConVarFlags.Server, Help = "Toggle degrief prop placement zone debug. Admin only." )]
	public static void DegriefDebug( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsAdmin( source ) )
		{
			source?.SendLog( LogLevel.Warn, "degriefdebug: admin access required" );
			return;
		}

		_degriefDebug = state != 0;
		source?.SendLog( LogLevel.Info, $"Degrief debug {(_degriefDebug ? "enabled" : "disabled")}. Radius={ForbiddenPlacementRadius:0.##} units ({ForbiddenPlacementRadiusMeters:0.#}m)" );
		Log.Info( $"[Degrief] debug {(_degriefDebug ? "ON" : "OFF")} by {source?.DisplayName ?? "server"} radius={ForbiddenPlacementRadius:0.##} units ({ForbiddenPlacementRadiusMeters:0.#}m)" );
	}

	private void PropPlacementForbiddenZoneTick()
	{
		if ( !Networking.IsHost )
			return;

		_placementZoneSweepAccumulator += Time.Delta;
		_placementZoneDebugAccumulator += Time.Delta;
		if ( _placementZoneSweepAccumulator < PlacementZoneSweepIntervalSeconds )
			return;

		_placementZoneSweepAccumulator = 0;
		SweepPropsInForbiddenZones();
	}

	private void SweepPropsInForbiddenZones()
	{
		var scene = Scene;
		if ( scene is null || !scene.IsValid )
			return;

		_forbiddenPlacementCenters.Clear();

		var spawnPointCount = 0;
		foreach ( var sp in scene.GetAllComponents<SpawnPoint>() )
		{
			if ( !sp.IsValid() )
				continue;

			spawnPointCount++;
			_forbiddenPlacementCenters.Add( sp.Transform.World.Position );
		}

		var mapObjectCenterCount = 0;
		var mapRoot = FindMapObjectsRoot();
		if ( mapRoot.IsValid() )
			mapObjectCenterCount = CollectMapObjectsHierarchyWorldPositions( mapRoot, _forbiddenPlacementCenters );

		if ( _forbiddenPlacementCenters.Count == 0 )
		{
			DebugDegriefSummary( scene, spawnPointCount, mapObjectCenterCount, ownableCount: 0, removableCount: 0, checkedCount: 0, deletedCount: 0, closestDistance: null );
			return;
		}

		_placementZoneNoticeSent.Clear();

		var ownableCount = 0;
		var removableCount = 0;
		var checkedCount = 0;
		var deletedCount = 0;
		float? closestDistance = null;

		foreach ( var ownable in scene.GetAllComponents<Ownable>() )
		{
			ownableCount++;

			if ( !ownable.IsValid() || !ownable.GameObject.IsValid() )
				continue;

			var go = ownable.GameObject;
			if ( !go.Tags.Contains( "removable" ) )
				continue;

			if ( go.Tags.Contains( Ownable.ToolConstraintTag ) )
				continue;

			removableCount++;

			if ( go.Tags.Contains( XCarLadaTag ) || go.Tags.Contains( XCarKamazTag ) )
				continue;

			if ( go.Tags.Contains( TruckCargoTag ) )
				continue;

			var owner = ownable.Owner;
			if ( owner is not null && Sandbox.XAdmin.IsDeveloper( owner ) )
				continue;

			var pos = go.WorldPosition;
			var nearestDistance = GetNearestForbiddenSphereDistance( pos );
			if ( nearestDistance is not null )
				closestDistance = closestDistance is null ? nearestDistance : MathF.Min( closestDistance.Value, nearestDistance.Value );

			checkedCount++;
			if ( nearestDistance is null || nearestDistance > ForbiddenPlacementRadius )
				continue;

			if ( owner is not null && _placementZoneNoticeSent.Add( owner.Id ) )
				Ownable.SendPropPlacementZoneNotice( owner );

			Log.Warning( $"[Degrief] deleting prop='{go.Name}' owner='{owner?.DisplayName ?? "none"}' scene='{scene.Source}' pos={pos} dist={nearestDistance.Value:0.##}/{ForbiddenPlacementRadius:0.##}" );
			go.Destroy();
			deletedCount++;
		}

		DebugDegriefSummary( scene, spawnPointCount, mapObjectCenterCount, ownableCount, removableCount, checkedCount, deletedCount, closestDistance );
	}

	private float? GetNearestForbiddenSphereDistance( Vector3 position )
	{
		float? nearest = null;

		foreach ( var c in _forbiddenPlacementCenters )
		{
			var distSqr = (position - c).LengthSquared;
			if ( nearest is null || distSqr < nearest.Value )
				nearest = distSqr;
		}

		return nearest is null ? null : MathF.Sqrt( nearest.Value );
	}

	public static bool IsForbiddenPlacementPosition( Vector3 position, Scene scene, out float nearestDistance )
	{
		nearestDistance = float.MaxValue;

		if ( scene is null || !scene.IsValid )
			return false;

		var centers = new List<Vector3>();
		foreach ( var sp in scene.GetAllComponents<SpawnPoint>() )
		{
			if ( sp.IsValid() )
				centers.Add( sp.Transform.World.Position );
		}

		var mapRoot = FindMapObjectsRoot( scene );
		if ( mapRoot.IsValid() )
			CollectMapObjectsHierarchyWorldPositions( mapRoot, centers );

		if ( centers.Count == 0 )
			return false;

		foreach ( var center in centers )
		{
			var distance = Vector3.DistanceBetween( position, center );
			if ( distance < nearestDistance )
				nearestDistance = distance;
		}

		return nearestDistance <= ForbiddenPlacementRadius;
	}

	private static void DebugDegriefSpawnBlocked( string phase, string ident, Connection spawner, Vector3 position, float distance )
	{
		if ( !_degriefDebug )
			return;

		Log.Warning( $"[Degrief] blocked spawn phase='{phase}' ident='{ident}' owner='{spawner?.DisplayName ?? "none"}' pos={position} dist={distance:0.##}/{ForbiddenPlacementRadius:0.##}" );
	}

	private GameObject FindMapObjectsRoot()
	{
		if ( _cachedMapObjectsRoot.IsValid() )
			return _cachedMapObjectsRoot;

		_cachedMapObjectsRoot = Scene.GetAllObjects( true ).FirstOrDefault( o => o.Name == "MapObjects" );
		return _cachedMapObjectsRoot;
	}

	private static GameObject FindMapObjectsRoot( Scene scene )
	{
		if ( scene is null || !scene.IsValid )
			return null;

		return scene.GetAllObjects( true ).FirstOrDefault( o => o.Name == "MapObjects" );
	}

	/// <summary>
	/// Uses each object's resolved world position (same idea as editor world coords), not the parent's local origin.
	/// </summary>
	private static int CollectMapObjectsHierarchyWorldPositions( GameObject root, List<Vector3> centers )
	{
		if ( !root.IsValid() )
			return 0;

		centers.Add( root.WorldPosition );
		var count = 1;

		foreach ( var child in root.Children )
			count += CollectMapObjectsHierarchyWorldPositions( child, centers );

		return count;
	}

	private void DebugDegriefSummary( Scene scene, int spawnPointCount, int mapObjectCenterCount, int ownableCount, int removableCount, int checkedCount, int deletedCount, float? closestDistance )
	{
		if ( !_degriefDebug )
			return;

		if ( _placementZoneDebugAccumulator < PlacementZoneDebugIntervalSeconds && deletedCount == 0 )
			return;

		_placementZoneDebugAccumulator = 0;
		Log.Info( $"[Degrief] scene='{scene.Source}' radius={ForbiddenPlacementRadius:0.##}u ({ForbiddenPlacementRadiusMeters:0.#}m) centers={_forbiddenPlacementCenters.Count} spawnpoints={spawnPointCount} mapobjects={mapObjectCenterCount} ownables={ownableCount} removable={removableCount} checked={checkedCount} deleted={deletedCount} closest={(closestDistance is null ? "none" : closestDistance.Value.ToString( "0.##" ))}" );
	}
}
