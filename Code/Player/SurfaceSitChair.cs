using Sandbox;
using Sandbox.Citizen;

public sealed class SurfaceSitChair : BaseChair
{
	private bool _hadOccupant;

	public override void UpdatePlayerAnimator( PlayerController player, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( player, renderer );

		renderer.Set( "holdtype", (int)CitizenAnimationHelper.HoldTypes.None );
		renderer.Set( "attack_hold", 0f );
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost )
			return;

		if ( GetOccupant().IsValid() )
		{
			_hadOccupant = true;
			return;
		}

		if ( _hadOccupant )
			GameObject.Destroy();
	}

	public override void OnParentDestroy()
	{
		var occupant = GetOccupant();
		if ( occupant.IsValid() )
			Eject( occupant );

		GameObject.Destroy();
	}
}
