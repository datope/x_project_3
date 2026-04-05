namespace Sandbox;

public sealed class LightOptimizationSystem : Component
{
	private const float PartitionGridSpaceSize = 256.0f * 39.37f;
	private List<GameObject> _allLights = [];
	private GridCell[,] _partitionGrid;
	private Vector2 _gridMin;
	private Vector2 _gridMax;
	private int _gridSpacesX;
	private int _gridSpacesY;

	private int _lastCameraCellX = -1;
	private int _lastCameraCellY = -1;
	private bool _lastIsNightValue = false;
	private readonly HashSet<int> _lastEnabledLightIndices = [];

	public struct GridCell
	{
		public List<int> LightIndices;
	}


	protected override void OnStart()
	{
		FindAndCollectLights();
		BuildPartitionGrid();
	}

	private void FindAndCollectLights()
	{
		_allLights = GameObject.Children;
	}

	private void BuildPartitionGrid()
	{
		if ( _allLights.Count == 0 )
			return;

		// Calculate grid bounds
		float minX = float.MaxValue;
		float minY = float.MaxValue;
		float maxX = float.MinValue;
		float maxY = float.MinValue;

		foreach ( var light in _allLights )
		{
			var pos = light.WorldPosition;
			minX = Math.Min( pos.x, minX );
			minY = Math.Min( pos.y, minY );
			maxX = Math.Max( pos.x, maxX );
			maxY = Math.Max( pos.y, maxY );
		}

		_gridMin = new Vector2( minX, minY );
		_gridMax = new Vector2( maxX, maxY );

		// Calculate grid dimensions
		_gridSpacesX = (int)Math.Ceiling( (_gridMax.x - _gridMin.x) / PartitionGridSpaceSize );
		_gridSpacesY = (int)Math.Ceiling( (_gridMax.y - _gridMin.y) / PartitionGridSpaceSize );

		// Initialize grid
		_partitionGrid = new GridCell[_gridSpacesX, _gridSpacesY];
		for ( int x = 0; x < _gridSpacesX; x++ )
		{
			for ( int y = 0; y < _gridSpacesY; y++ )
			{
				_partitionGrid[x, y] = new GridCell { LightIndices = new List<int>() };
			}
		}

		// Place lights in grid cells
		for ( int i = 0; i < _allLights.Count; i++ )
		{
			var pos = _allLights[i].WorldPosition;
			var (cellX, cellY) = GetCellForPosition( pos );

			if ( cellX >= 0 && cellX < _gridSpacesX && cellY >= 0 && cellY < _gridSpacesY )
			{
				_partitionGrid[cellX, cellY].LightIndices.Add( i );
			}
		}

		// Disable all lights initially
		foreach ( var light in _allLights )
		{
			light.Enabled = false;
		}

		// Debug info
		int largestCellCount = 0;
		int totalLightsInGrid = 0;

		for ( int x = 0; x < _gridSpacesX; x++ )
		{
			for ( int y = 0; y < _gridSpacesY; y++ )
			{
				var count = _partitionGrid[x, y].LightIndices.Count;
				largestCellCount = Math.Max( largestCellCount, count );
				totalLightsInGrid += count;
			}
		}

	}

	protected override void OnUpdate()
	{
		if ( _allLights.Count == 0 || _partitionGrid == null || !Scene.Camera.IsValid() || TimeComponent.Current is null )
			return;

		var cameraPos = Scene.Camera.WorldPosition;
		var (cameraCellX, cameraCellY) = GetCellForPosition( cameraPos );

		bool isNight = TimeComponent.Current.SunAltitude < 0.2f;

		// Check if we need to update lights
		bool cameraCellChanged = cameraCellX != _lastCameraCellX || cameraCellY != _lastCameraCellY;
		bool timeChanged = isNight != _lastIsNightValue;

		if ( !PositionInGridBounds( cameraPos ) || (!cameraCellChanged && !timeChanged) )
			return;

		// Update lights for current camera cell
		UpdateLightsForCell( cameraCellX, cameraCellY, isNight );

		_lastCameraCellX = cameraCellX;
		_lastCameraCellY = cameraCellY;
		_lastIsNightValue = isNight;
	}

	private void UpdateLightsForCell( int centerX, int centerY, bool enable )
	{
		// Disable previously enabled lights
		foreach ( var lightIndex in _lastEnabledLightIndices )
		{
			if ( lightIndex >= 0 && lightIndex < _allLights.Count )
			{
				_allLights[lightIndex].Enabled = false;
			}
		}
		_lastEnabledLightIndices.Clear();

		if ( !enable )
			return;

		// Calculate range bounds
		int minX = Math.Max( 0, centerX - 1 );
		int maxX = Math.Min( _gridSpacesX - 1, centerX + 1 );
		int minY = Math.Max( 0, centerY - 1 );
		int maxY = Math.Min( _gridSpacesY - 1, centerY + 1 );

		// Enable lights in 3x3 area around camera
		for ( int x = minX; x <= maxX; x++ )
		{
			for ( int y = minY; y <= maxY; y++ )
			{
				foreach ( var lightIndex in _partitionGrid[x, y].LightIndices )
				{
					if ( lightIndex >= 0 && lightIndex < _allLights.Count )
					{
						_allLights[lightIndex].Enabled = true;
						_lastEnabledLightIndices.Add( lightIndex );
					}
				}
			}
		}
	}

	private (int x, int y) GetCellForPosition( Vector3 position )
	{
		int xCell = (int)Math.Floor( (position.x - _gridMin.x) / PartitionGridSpaceSize );
		int yCell = (int)Math.Floor( (position.y - _gridMin.y) / PartitionGridSpaceSize );
		return (xCell, yCell);
	}

	private bool PositionInGridBounds( Vector3 position )
	{
		return position.x >= _gridMin.x && position.x <= _gridMax.x &&
			   position.y >= _gridMin.y && position.y <= _gridMax.y;
	}
}
