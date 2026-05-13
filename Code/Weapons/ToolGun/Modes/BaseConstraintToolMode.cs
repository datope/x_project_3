public abstract class BaseConstraintToolMode : ToolMode
{
	protected SelectionPoint Point1;
	protected SelectionPoint Point2;
	protected int Stage = 0;

	/// <summary>
	/// Networked tool-constraint objects this mode creates in one use (for spawn limit).
	/// </summary>
	protected virtual int ConstraintNetworkedObjectCount => 2;

	public virtual bool CanConstraintToSelf => false;

	public override void OnControl()
	{
		base.OnControl();

		if ( Input.Down( "attack2" ) )
		{
			Stage = 0;
			IsValidState = false;
			return;
		}

		IsValidState = true;

		var select = TraceSelect();

		if ( !select.IsValid() )
			return;

		if ( Stage == 0 )
		{
			IsValidState = UpdateValidity( select );
		}

		if ( Stage == 1 )
		{
			IsValidState = UpdateValidity( Point1, select );
		}

		if ( !IsValidState ) return;

		if ( Input.Pressed( "attack1" ) )
		{
			if ( Stage == 0 )
			{
				Point1 = select;
				Stage++;
				ShootEffects( select );
				return;
			}

			if ( Stage == 1 )
			{
				Point2 = select;

				Create( Point1, Point2 );
				ShootEffects( select );
			}

			Stage = 0;
		}


	}

	bool UpdateValidity( SelectionPoint point1, SelectionPoint point2 )
	{
		if ( !point1.GameObject.IsValid() ) return false;
		if ( !point2.GameObject.IsValid() ) return false;

		if ( !CanConstraintToSelf )
		{
			if ( point1.GameObject == point2.GameObject )
			{
				return false;
			}
		}

		return true;
	}

	bool UpdateValidity( SelectionPoint point1 )
	{
		if ( !point1.GameObject.IsValid() ) return false;

		return true;
	}

	[Rpc.Host]
	private void Create( SelectionPoint point1, SelectionPoint point2 )
	{
		if ( !CanToolgunSelect( point1.GameObject, Rpc.Caller ) ) return;
		if ( !CanToolgunSelect( point2.GameObject, Rpc.Caller ) ) return;

		if ( !UpdateValidity( point1, point2 ) )
		{
			Log.Warning( "Tried to create invalid constraint" );
			return;
		}

		var scene = GameObject.Scene;
		if ( GameManager.IsForbiddenPlacementPosition( point1.WorldPosition(), scene, out _ )
		    || GameManager.IsForbiddenPlacementPosition( point2.WorldPosition(), scene, out _ ) )
		{
			Ownable.SendPropPlacementZoneNotice( Rpc.Caller );
			return;
		}

		if ( !Ownable.CanSpawnMoreConstraints( Rpc.Caller, GameObject.Scene, ConstraintNetworkedObjectCount ) )
		{
			Ownable.SendConstraintSpawnLimitWarning( Rpc.Caller );
			return;
		}

		CreateConstraint( point1, point2 );
	}

	protected abstract void CreateConstraint( SelectionPoint point1, SelectionPoint point2 );
}
