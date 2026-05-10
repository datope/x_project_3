using Sandbox;

public sealed partial class GameManager
{
	private static readonly Vector3 TruckJobPointScale = new( 0.06f, 0.06f, 0.06f );
	private const float TruckJobSpriteLocalZ = 170f;

	private static readonly TruckUnloadingPoint[] TruckUnloadingPoints =
	{
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[0] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[1] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[2] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[3] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[4] ),
		new( TruckJobPointCatalog.UnloadingPoints[5].Id, TruckJobPointCatalog.UnloadingPoints[5].DisplayName, TruckJobPointCatalog.UnloadingPoints[5].Position, new Vector3( 0.06f, 0.06f, 0.02f ), TruckJobSpriteLocalZ, 540f ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[6] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[7] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[8] ),
		FromCatalog( TruckJobPointCatalog.UnloadingPoints[9] )
	};

	private GameObject _truckUnloadDebugRoot;
	private GameObject _truckUnloadRuntimeRoot;

	private readonly record struct TruckUnloadingPoint( string Id, string DisplayName, Vector3 Position, Vector3 Scale, float SpriteLocalZ, float SpriteWorldHeight );

	private static TruckUnloadingPoint FromCatalog( TruckJobPointCatalog.RoutePoint point )
		=> new( point.Id, point.DisplayName, point.Position, TruckJobPointScale, TruckJobSpriteLocalZ, 180f );

	private void SetTruckUnloadDebugEnabled( bool enabled )
	{
		ClearTruckUnloadDebug();

		if ( !enabled || !Networking.IsHost || Scene is null || !Scene.IsValid || Scene.IsEditor )
			return;

		_truckUnloadDebugRoot = new GameObject( true, "TruckUnloadObjects Debug" );
		_truckUnloadDebugRoot.Tags.Add( "truck" );
		_truckUnloadDebugRoot.NetworkSpawn( true, null );

		foreach ( var point in TruckUnloadingPoints )
			CreateTruckUnloadingPointObject( point, _truckUnloadDebugRoot, debugOnly: true );
	}

	private void ClearTruckUnloadDebug()
	{
		if ( _truckUnloadDebugRoot.IsValid() )
			_truckUnloadDebugRoot.Destroy();

		_truckUnloadDebugRoot = null;
	}

	private void EnsureTruckUnloadingPointsHost()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;
		if ( Scene is null || !Scene.IsValid || Scene.IsEditor )
			return;
		if ( _truckUnloadRuntimeRoot.IsValid() )
			return;

		_truckUnloadRuntimeRoot = new GameObject( true, "TruckUnloadObjects Runtime" );
		_truckUnloadRuntimeRoot.Tags.Add( "truck" );
		_truckUnloadRuntimeRoot.NetworkSpawn( true, null );

		foreach ( var point in TruckUnloadingPoints )
			CreateTruckUnloadingPointObject( point, _truckUnloadRuntimeRoot, debugOnly: false );
	}

	private void DestroyTruckUnloadingPointsHost()
	{
		if ( _truckUnloadRuntimeRoot.IsValid() )
			_truckUnloadRuntimeRoot.Destroy();

		_truckUnloadRuntimeRoot = null;
	}

	private static GameObject CreateTruckUnloadingPointObject( TruckUnloadingPoint point, GameObject parent, bool debugOnly )
	{
		var go = new GameObject( true, point.Id );
		go.WorldPosition = point.Position;
		go.WorldRotation = Rotation.Identity;
		go.WorldScale = point.Scale;
		go.Tags.Add( "truck" );

		if ( parent.IsValid() )
			go.Parent = parent;

		var marker = go.Components.Create<TruckJobPointMarker>();
		marker.PointId = point.Id;
		marker.DisplayName = point.DisplayName;
		marker.PointKind = TruckJobPointKind.Unloading;
		marker.DebugOnly = debugOnly;
		marker.EnableRuntimeMinimapIcon = true;
		marker.CylinderMaterialPath = "models/map/trucker.vmat";
		marker.SpritePath = "models/sprites/trucker.png";
		marker.ModelPath = "models/map/cylinder_wide.vmdl";
		marker.ModelScale = 8f;
		marker.SpriteLocalZ = point.SpriteLocalZ;
		marker.SpriteWorldSize = 180f;
		marker.SpriteWorldHeight = point.SpriteWorldHeight;
		marker.TriggerRadius = 175f;
		marker.TriggerHalfHeight = 900f;
		marker.MaxRenderDistance = 11800f;

		go.NetworkSpawn( true, null );
		return go;
	}
}
