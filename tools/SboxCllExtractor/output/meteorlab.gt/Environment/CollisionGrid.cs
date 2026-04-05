namespace Sandbox;

public sealed class CollisionGrid : Component
{
	private GameObject _mapRoot;

	// Константы для сетки
	private const float PartitionGridSpaceSize = 256.0f * 39.37f;

	// Данные для моделей
	private List<Collider> _allModels = [];
	private List<BBox> _modelBounds = [];
	private GridCell[,] _modelPartitionGrid;
	private Vector2 _modelGridMin;
	private Vector2 _modelGridMax;
	private int _modelGridSpacesX;
	private int _modelGridSpacesY;

	// Состояние для моделей
	private int _lastCameraCellXModel = -1;
	private int _lastCameraCellYModel = -1;
	private readonly HashSet<int> _lastEnabledModelIndices = [];

	public struct GridCell
	{
		public List<int> ObjectIndices;
	}

	protected override void OnStart()
	{
		if ( Application.IsHeadless )
			return;
		_mapRoot = GameObject;
		// Сбор и инициализация моделей
		FindAndCollectModels();
		BuildModelPartitionGrid();
	}



	private void FindAndCollectModels()
	{
		_allModels.Clear();
		_modelBounds.Clear();

		// Собираем все модели из _mapRoot и его детей
		CollectModelsRecursive( _mapRoot );

	}

	private void CollectModelsRecursive( GameObject parent )
	{
		foreach ( var child in parent.Children )
		{
			var modelRenderer = child.Components.Get<Collider>();
			if ( modelRenderer != null )
			{
				_allModels.Add( modelRenderer );
				// Получаем мировые границы модели
				var bounds = modelRenderer.LocalBounds;
				var worldTransform = child.WorldTransform;
				var worldBounds = bounds.Transform( worldTransform );
				_modelBounds.Add( worldBounds );
			}

			// Рекурсивно обрабатываем детей
			CollectModelsRecursive( child );
		}
	}

	private void BuildModelPartitionGrid()
	{
		if ( _allModels.Count == 0 )
			return;

		// Расчет границ сетки для моделей на основе их Bounds
		CalculateModelGridBounds( out _modelGridMin, out _modelGridMax );

		// Расчет размеров сетки
		_modelGridSpacesX = (int)Math.Ceiling( (_modelGridMax.x - _modelGridMin.x) / PartitionGridSpaceSize );
		_modelGridSpacesY = (int)Math.Ceiling( (_modelGridMax.y - _modelGridMin.y) / PartitionGridSpaceSize );

		// Инициализация сетки
		_modelPartitionGrid = new GridCell[_modelGridSpacesX, _modelGridSpacesY];
		InitializeGrid( _modelPartitionGrid, _modelGridSpacesX, _modelGridSpacesY );

		// Размещение моделей в ячейках сетки на основе их Bounds
		for ( int i = 0; i < _allModels.Count; i++ )
		{
			var bounds = _modelBounds[i];

			// Получаем минимальную и максимальную точки Bounds
			var min = bounds.Mins;
			var max = bounds.Maxs;

			// Определяем ячейки, которые пересекает Bounds
			var (minCellX, minCellY) = GetCellForPosition( min, _modelGridMin );
			var (maxCellX, maxCellY) = GetCellForPosition( max, _modelGridMin );

			// Добавляем модель во все ячейки, которые она пересекает
			for ( int x = minCellX; x <= maxCellX; x++ )
			{
				if ( x < 0 || x >= _modelGridSpacesX ) continue;

				for ( int y = minCellY; y <= maxCellY; y++ )
				{
					if ( y < 0 || y >= _modelGridSpacesY ) continue;

					_modelPartitionGrid[x, y].ObjectIndices.Add( i );
				}
			}
		}

		// Отключаем все модели изначально
		foreach ( var model in _allModels )
		{
			model.Enabled = false;
		}
	}

	private void CalculateModelGridBounds( out Vector2 min, out Vector2 max )
	{
		min = new Vector2( float.MaxValue, float.MaxValue );
		max = new Vector2( float.MinValue, float.MinValue );

		foreach ( var bounds in _modelBounds )
		{
			var mins = bounds.Mins;
			var maxs = bounds.Maxs;

			min.x = Math.Min( mins.x, min.x );
			min.y = Math.Min( mins.y, min.y );
			max.x = Math.Max( maxs.x, max.x );
			max.y = Math.Max( maxs.y, max.y );
		}
	}

	private void InitializeGrid( GridCell[,] grid, int sizeX, int sizeY )
	{
		for ( int x = 0; x < sizeX; x++ )
		{
			for ( int y = 0; y < sizeY; y++ )
			{
				grid[x, y] = new GridCell { ObjectIndices = new List<int>() };
			}
		}
	}

	protected override void OnFixedUpdate()
	{

		if ( Application.IsHeadless )
			return;

		if ( _allModels.Count == 0 || _modelPartitionGrid == null )
			return;

		var cameraPos = Scene.Camera.WorldPosition;


		// Обновление моделей
		UpdateModels( cameraPos );
	}

	private void UpdateModels( Vector3 cameraPos )
	{
		var (cameraCellX, cameraCellY) = GetCellForPosition( cameraPos, _modelGridMin );

		// Проверяем, нужно ли обновлять модели
		bool cameraCellChanged = cameraCellX != _lastCameraCellXModel || cameraCellY != _lastCameraCellYModel;

		if ( !PositionInGridBounds( cameraPos, _modelGridMin, _modelGridMax ) || !cameraCellChanged )
			return;

		// Обновляем модели для текущей ячейки камеры
		UpdateModelsForCell( cameraCellX, cameraCellY );

		_lastCameraCellXModel = cameraCellX;
		_lastCameraCellYModel = cameraCellY;
	}
	private void UpdateModelsForCell( int centerX, int centerY )
	{
		// Отключаем ранее включенные модели
		foreach ( var modelIndex in _lastEnabledModelIndices )
		{
			if ( modelIndex >= 0 && modelIndex < _allModels.Count )
			{
				_allModels[modelIndex].Enabled = false;
			}
		}
		_lastEnabledModelIndices.Clear();

		// Включаем модели в области 3x3 вокруг камеры
		EnableObjectsInArea( _modelPartitionGrid, _lastEnabledModelIndices,
			centerX, centerY, _modelGridSpacesX, _modelGridSpacesY );
	}

	private void EnableObjectsInArea( GridCell[,] grid,
		HashSet<int> enabledIndices, int centerX, int centerY, int gridSizeX, int gridSizeY )
	{
		// Определяем границы области (3x3)
		int minX = Math.Max( 0, centerX - 1 );
		int maxX = Math.Min( gridSizeX - 1, centerX + 1 );
		int minY = Math.Max( 0, centerY - 1 );
		int maxY = Math.Min( gridSizeY - 1, centerY + 1 );

		// Включаем объекты в области
		for ( int x = minX; x <= maxX; x++ )
		{
			for ( int y = minY; y <= maxY; y++ )
			{
				foreach ( var objectIndex in grid[x, y].ObjectIndices )
				{
					if ( objectIndex >= 0 && objectIndex < _allModels.Count )
					{
						_allModels[objectIndex].Enabled = true;
						enabledIndices.Add( objectIndex );
					}
				}
			}
		}
	}

	private (int x, int y) GetCellForPosition( Vector3 position, Vector2 gridMin )
	{
		int xCell = (int)Math.Floor( (position.x - gridMin.x) / PartitionGridSpaceSize );
		int yCell = (int)Math.Floor( (position.y - gridMin.y) / PartitionGridSpaceSize );
		return (xCell, yCell);
	}

	private bool PositionInGridBounds( Vector3 position, Vector2 gridMin, Vector2 gridMax )
	{
		return position.x >= gridMin.x && position.x <= gridMax.x &&
			   position.y >= gridMin.y && position.y <= gridMax.y;
	}
}
