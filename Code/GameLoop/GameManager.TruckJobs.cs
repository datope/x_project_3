using Sandbox;
using System.Linq;

public sealed partial class GameManager
{
	private GameObject _truckJobBoardObject;

	/// <summary>
	/// Вызывается из <see cref="Listen(Stage,int,System.Action,string)"/> — гарантирует, что на хосте есть один
	/// <see cref="TruckJobBoard"/>. Сам <c>OnUpdate</c> доски крутит таймауты заказов.
	/// </summary>
	private void TruckJobBoardRuntimeTick()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;
		if ( Scene is null || !Scene.IsValid || Scene.IsEditor )
			return;

		EnsureTruckJobBoardHost();
	}

	private void EnsureTruckJobBoardHost()
	{
		foreach ( var s in Sandbox.Scene.All.Where( x => x is { IsValid: true } && !x.IsEditor ) )
		{
			var board = s.GetAllComponents<TruckJobBoard>().FirstOrDefault( x => x.IsValid() );
			if ( board.IsValid() )
			{
				if ( !_truckJobBoardObject.IsValid() )
					_truckJobBoardObject = board.GameObject;
				return;
			}
		}

		_truckJobBoardObject = new GameObject( true, "TruckJobBoard" );
		_truckJobBoardObject.AddComponent<TruckJobBoard>();
		if ( Networking.IsActive )
		{
			_truckJobBoardObject.NetworkSpawn( true, null );
			_truckJobBoardObject.Network.SetOwnerTransfer( OwnerTransfer.Fixed );
		}
	}
}
