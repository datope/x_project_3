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

		TruckDebugTick();

		if ( !ShouldKeepTruckJobBoardHost() )
		{
			DestroyTruckJobBoardHost();
			return;
		}

		EnsureTruckJobBoardHost();
	}

	private static bool ShouldKeepTruckJobBoardHost()
	{
		if ( Application.IsDedicatedServer )
			return HasAnyTruckDriverHost();

		var localPlayerData = PlayerData.For( Connection.Local );
		return localPlayerData is { IsValid: true } && localPlayerData.JobTitle == TruckDriverJobTitle;
	}

	private static bool HasAnyTruckDriverHost()
	{
		foreach ( var pd in PlayerData.All )
		{
			if ( pd.IsValid() && pd.JobTitle == TruckDriverJobTitle )
				return true;
		}

		return false;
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
		var hudParent = FindTruckJobBoardHudParent();
		if ( hudParent.IsValid() )
			_truckJobBoardObject.Parent = hudParent;
		_truckJobBoardObject.AddComponent<TruckJobBoard>();
		if ( Networking.IsActive )
		{
			_truckJobBoardObject.NetworkSpawn( true, null );
			_truckJobBoardObject.Network.SetOwnerTransfer( OwnerTransfer.Fixed );
		}
	}

	private void DestroyTruckJobBoardHost()
	{
		if ( _truckJobBoardObject.IsValid() )
		{
			_truckJobBoardObject.Destroy();
			_truckJobBoardObject = null;
		}

		foreach ( var s in Sandbox.Scene.All.Where( x => x is { IsValid: true } && !x.IsEditor ) )
		{
			foreach ( var board in s.GetAllComponents<TruckJobBoard>() )
			{
				if ( board.IsValid() )
					board.GameObject.Destroy();
			}
		}
	}

	private static GameObject FindTruckJobBoardHudParent()
	{
		foreach ( var scene in Sandbox.Scene.All.Where( x => x is { IsValid: true } ) )
		{
			var screenPanel = scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x.IsValid() );
			if ( screenPanel.IsValid() )
				return screenPanel.GameObject;
		}

		return null;
	}
}
