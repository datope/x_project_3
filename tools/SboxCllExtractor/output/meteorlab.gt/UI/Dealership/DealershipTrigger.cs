using Sandbox.Driving;

namespace Sandbox.Dealership;

public sealed class DealershipTrigger : BaseGameTrigger
{
	[Property] GameObject DealershipPrefab { get; set; }
	private static GameObject DealershipObject;

	private static bool InDealership;

	protected override void OnPlayerEnter( Player player )
	{
		if ( InDealership )
		{
			InDealership = false;
			return;
		}

		ModalRequest.Create( "Dealership", "Would you like to enter the Dealership?", yes => Request( yes, player ) );
	}

	protected override void OnPlayerExit( Player player )
	{
		ModalRequest.Close();
	}

	private void Request( bool yes, Player player )
	{
		if ( !yes )
			return;

		if ( !player.IsValid() )
			return;

		DealershipObject?.Destroy();
		DealershipObject = DealershipPrefab.Clone();
		DealershipObject.WorldTransform = WorldTransform.WithScale( 1 ).Add( Vector3.Down * 10000, true );

		EnterDealership( player );
	}

	public static void EnterDealership( Player player )
	{
		if ( !DealershipObject.IsValid() )
			return;

		UI.Hud.Singleton.GameObject.Enabled = false;
		UI.Hud.Visible = false;
		player.GameObject.Enabled = false;

		InDealership = true;
	}

	public static void LeaveDealership()
	{
		UI.Hud.Singleton.GameObject.Enabled = true;
		UI.Hud.Visible = true;

		if ( Player.Local.IsValid() )
			Player.Local.GameObject.Enabled = true;

		DealershipObject?.Destroy();
	}
}
