public sealed partial class Player
{
	/// <summary>
	/// Find a player for this connection
	/// </summary>
	public static Player FindForConnection( Connection c )
	{
		return Game.ActiveScene.GetAll<Player>().Where( x => x.Network.Owner == c ).FirstOrDefault();
	}

	/// <summary>
	/// Get player from a connecction id
	/// </summary>
	/// <param name="playerId"></param>
	/// <returns></returns>
	public static Player For( Guid playerId )
	{
		return Game.ActiveScene.GetAll<Player>().FirstOrDefault( x => x.PlayerId.Equals( playerId ) );
	}

	/// <summary>
	/// Kill yourself
	/// </summary>
	[ConCmd( "kill", ConVarFlags.Server )]
	public static void KillSelf( Connection source )
	{
		var player = Player.FindForConnection( source );
		if ( player is null ) return;

		player.KillSelf();
	}

	[Rpc.Host]
	internal void KillSelf()
	{
		if ( Rpc.Caller != Network.Owner ) return;

		this.OnDamage( new DamageInfo( 5000, GameObject, null ) );
	}

	/// <summary>
	/// Give all items (sv_cheats should be 1)
	/// </summary>
	[ConCmd( "giveall", ConVarFlags.Server )]
	public static void GiveAll( Connection source )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		if ( !Application.CheatsEnabled )
		{
			source.SendLog( LogLevel.Warn, "Cheats aren't enabled!" );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		var inventory = player.GetComponent<PlayerInventory>();
		if ( !inventory.IsValid() )
			return;

		//inventory.GiveAll();
	}

	[ConCmd( "god", ConVarFlags.Server, Help = "Toggle invulnerability" )]
	public static void God( Connection source )
	{
		if ( !XAdmin.IsDeveloper( source ) ) return;

		if ( !Application.CheatsEnabled ) return;

		var player = PlayerData.For( source );
		if ( !player.IsValid() )
			return;

		player.IsGodMode = !player.IsGodMode;
		source.SendLog( LogLevel.Info, player.IsGodMode ? "Godmode enabled" : "Godmode disabled" );
	}

	[ConCmd( "collidedebug", ConVarFlags.Server, Help = "Toggle ignoring custom vehicle crash logic from other players' cars for this player." )]
	public static void CollisionDebug( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		player.IgnoreOtherPlayerVehicleCrashes = state != 0;
		source.SendLog( LogLevel.Info, player.IgnoreOtherPlayerVehicleCrashes
			? "Vehicle crash debug enabled: other players' cars will ignore custom crash logic for you."
			: "Vehicle crash debug disabled." );
	}

	[ConCmd( "carfreeze", ConVarFlags.Server, Help = "Freeze/unfreeze the vehicle you are looking at. Developer only." )]
	public static void CarFreeze( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		if ( !TryGetLookedAtVehicle( player, out var vehicle ) )
		{
			source.SendLog( LogLevel.Warn, "carfreeze: look at a vehicle first." );
			return;
		}

		var body = vehicle.Controller?.Body;
		if ( !body.IsValid() )
		{
			source.SendLog( LogLevel.Warn, "carfreeze: vehicle has no valid rigidbody." );
			return;
		}

		var frozen = state != 0;
		SetCarFreezeState( body, frozen );
		source.SendLog( LogLevel.Info, frozen ? "carfreeze: vehicle frozen." : "carfreeze: vehicle unfrozen." );
	}

	[ConCmd( "carseatdebug", ConVarFlags.Server, Help = "Freeze other players' cars and ignore custom crash logic while entering/leaving seats. Developer only." )]
	public static void CarSeatDebug( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		player.CarSeatDebugEnabled = state != 0;
		if ( !player.CarSeatDebugEnabled )
			player.IgnoreOtherPlayerVehicleSeatCrashes = false;

		source.SendLog( LogLevel.Info, player.CarSeatDebugEnabled
			? "carseatdebug: enabled."
			: "carseatdebug: disabled." );
	}

	[ConCmd( "wheelsfreeze", ConVarFlags.Server, Help = "Freeze/unfreeze wheel and steering wheel visual updates. Usage: wheelsfreeze 1 or wheelsfreeze 0. Developer only." )]
	public static void WheelsFreeze( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		var frozen = state != 0;
		VeloxNeo.VeloxNeoWheel.WheelVisualsFrozen = frozen;
		source.SendLog( LogLevel.Info, frozen
			? "wheelsfreeze: wheel and steering wheel visual updates frozen."
			: "wheelsfreeze: wheel and steering wheel visual updates unfrozen." );
	}

	[ConCmd( "taxijob_select", ConVarFlags.Server, Help = "Toggle taxi job on your current vehicle." )]
	public static void TaxiJobSelect( Connection source, int state = 1 )
	{
		var enabled = state != 0;

		var pd = PlayerData.For( source );
		var wasTruckDriver = pd is { IsValid: true } && pd.JobTitle == GameManager.TruckDriverJobTitle;
		if ( pd is { IsValid: true } )
			pd.JobTitle = enabled ? GameManager.TaxiDriverJobTitle : GameManager.RacerJobTitle;

		if ( wasTruckDriver )
			GameManager.ReplaceTruckVehicleWithLadaForHost( source, enabled );

		foreach ( var car in Game.ActiveScene.GetAllComponents<VeloxNeo.Driving.VeloxNeoCar>() )
		{
			if ( !car.IsValid() )
				continue;

			var isDriver = car.Driver?.Network.Owner?.Id == source.Id;
			var root = car.GameObject.Root;
			var ownable = root?.Components.Get<Ownable>();
			var isOwner = ownable?.Owner?.Id == source.Id
			              || root?.Network.Owner?.Id == source.Id;

			if ( !isDriver && !isOwner )
				continue;

			car.SetTaxiMode( enabled );
		}

		if ( enabled )
			GameManager.Current?.SetTaxiNewbieRouting( source, true );
		else
			GameManager.Current?.ClearTaxiRideForDriver( source.Id );

		if ( enabled )
			OnboardingFlow.NotifyTaxiJobSelected( source );
	}

	[ConCmd( "truckjob_select", ConVarFlags.Server, Help = "Toggle truck driver job and personal KamAZ." )]
	public static void TruckJobSelect( Connection source, int state = 1 )
	{
		var enabled = state != 0;
		GameManager.ApplyTruckDriverVehicleForHost( source, enabled );
	}

	[ConCmd( "taximode", ConVarFlags.Server, Help = "Toggle taxi mode on the vehicle you are looking at. Developer only." )]
	public static void TaxiMode( Connection source, int state = 1 )
	{
		if ( !XAdmin.IsDeveloper( source ) )
		{
			source.SendLog( LogLevel.Warn, "This command is only available to developers." );
			return;
		}

		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		if ( !TryGetLookedAtVehicle( player, out var vehicle ) )
		{
			source.SendLog( LogLevel.Warn, "taximode: look at a vehicle first." );
			return;
		}

		if ( vehicle is not VeloxNeo.Driving.VeloxNeoCar car )
		{
			source.SendLog( LogLevel.Warn, "taximode: this vehicle does not support taxi mode." );
			return;
		}

		var enabled = state != 0;
		car.SetTaxiMode( enabled );
		source.SendLog( LogLevel.Info, enabled ? "taximode: enabled." : "taximode: disabled." );
	}

	private static bool TryGetLookedAtVehicle( Player player, out VeloxNeo.Driving.VeloxNeoVehicle vehicle )
	{
		vehicle = null;

		var eyes = player.EyeTransform;
		var tr = Game.SceneTrace.Ray( eyes.Position, eyes.Position + eyes.Forward * 1400f )
			.IgnoreGameObject( player.GameObject )
			.WithoutTags( "player" )
			.Run();

		var go = tr.GameObject;
		while ( go.IsValid() )
		{
			if ( go.Components.TryGet<VeloxNeo.Driving.VeloxNeoVehicle>( out var found ) )
			{
				vehicle = found;
				return true;
			}

			go = go.Parent;
		}

		return false;
	}

	[Rpc.Broadcast]
	private static void SetCarFreezeState( Rigidbody body, bool frozen )
	{
		if ( !body.IsValid() )
			return;

		if ( body.IsProxy )
			return;

		if ( frozen )
		{
			body.Velocity = Vector3.Zero;
			body.AngularVelocity = Vector3.Zero;
		}

		body.MotionEnabled = !frozen;
	}

	/// <summary>
	/// Switch to another map
	/// </summary>
	[ConCmd( "map", ConVarFlags.Admin )]
	public static void ChangeMap( string mapName )
	{
		LaunchArguments.Map = mapName;

		Game.Load( Game.Ident, true );
	}

	/// <summary>
	/// Switch to another map
	/// </summary>
	[ConCmd( "undo", ConVarFlags.Server )]
	public static void RunUndo( Connection source )
	{
		var player = Player.FindForConnection( source );
		if ( !player.IsValid() )
			return;

		player.Undo.Undo();
	}
}
