using System.Threading;

namespace Sandbox;

public sealed class TeleportManager : Singleton<TeleportManager>
{
	private static readonly List<Package> _maps = [];
	public static IReadOnlyList<Package> Maps => _maps;

	public static Package CurrentPackage;
	public static GameObject CurrentMap;
	public static TeleportPoint CurrentSpawn => CurrentMap.Components.Get<TeleportPoint>( FindMode.EverythingInSelfAndDescendants );

	[Property]
	private readonly List<string> Targets = [
		"meteorlab.daikoku",
		"meteorlab.akina",
		"meteorlab.odawara",
		"meteorlab.alpine",
		"meteorlab.chayka",
		"meteorlab.blackcatcountry",
		"meteorlab.hakone",
		"meteorlab.topanga",
		"meteorlab.lemans",
		"meteorlab.nsuka",
		"meteorlab.okutama",
	];

	protected override async Task OnLoad()
	{
		LoadingScreen.Title = "Fetching Maps";
		await FetchMaps();

	}

	private async Task FetchMaps()
	{

		var tasks = Targets.Select( item => Package.FetchAsync( item, false ) ).ToList();
		var results = await Task.WhenAll( tasks );
		var newMaps = results.Where( x => x != null ).ToList();

		_maps.Clear();
		foreach ( var map in newMaps )
		{
			_maps.Add( map );
		}

		ITeleportListener.Post( x => x.OnMapsFetch() );
	}


	public static bool IsMounted( Package package )
	{
		return package.IsMounted();
	}

	public static async Task<GameObject> DownloadMap( Package package )
	{
		var needDownload = !IsMounted( package );

		if ( needDownload )
			ITeleportListener.Post( x => x.OnDownload( package ) );

		await package.MountAsync();

		if ( needDownload )
			ITeleportListener.Post( x => x.OnDownloaded( package ) );

		return GameObject.GetPrefab( package.PrimaryAsset );
	}

	[Rpc.Broadcast]
	public static void PlayerTeleport( Package package )
	{
		if ( package.IsMounted() )
			return;

		if ( Player.Local.CurrentSeat.IsValid() )
		{
			Player.Local.CurrentSeat.AskToLeave( Player.Local.Controller );
		}
	}

	public static async Task TeleportToMap( Package package )
	{
		if ( package is null )
			throw new System.Exception( $"package is null" );

		string reason = "";
		bool canTeleport = true;
		ITeleportListener.Post( x =>
		{
			if ( canTeleport )
				canTeleport = x.CanTeleport( package, ref reason );
		} );

		if ( !canTeleport )
		{
			Notification.Sound( "Teleport Blocked!", reason, NotificationType.Error );
			return;
		}

		var map = await DownloadMap( package );

		if ( !map.IsValid() )
			throw new System.Exception( $"Bad map {package.FullIdent}" );

		var road = map.Clone();
		road.Flags = road.Flags.WithFlag( GameObjectFlags.NotNetworked, true );

		if ( !road.Components.TryGet<TeleportPoint>( out var point, FindMode.EverythingInSelfAndDescendants ) )
		{
			road?.Destroy();
			throw new System.Exception( $"No Teleport Point in map {package.FullIdent}" );
		}

		ITeleportListener.Post( x => x.OnPreTeleport( package ) );


		CurrentMap?.Destroy();
		CurrentMap = road;
		CurrentPackage = package;
		TransformPlayerToCurrentMap();
		ITeleportListener.Post( x => x.OnPostTeleport( package ) );
	}

	public static void TransformPlayerToCurrentMap()
	{
		if ( !Player.Local.IsValid() )
			return;

		if ( Player.Local.IsDriver )
		{
			Player.Local.CurrentVehicle.EjectPassengers();
			var controller = Player.Local.CurrentVehicle.Controller;
			controller.Body.MotionEnabled = false;
			Player.Local.CurrentVehicle.WorldTransform = CurrentSpawn.WorldTransform.WithScale( 1 ).Add( Vector3.Up * 50f, false );
			controller.Transform.ClearInterpolation();
			controller.Body.ClearForces();
			controller.Body.Velocity = 0;
			controller.Body.AngularVelocity = 0;
			controller.Invoke( 0.3f, () =>
			{
				if ( controller.IsValid() )
					controller.Body.MotionEnabled = true;
			} );
		}
		else
		{
			Player.Local.GameObject.SetParent( null );
			Player.Local.WorldPosition = CurrentSpawn.WorldPosition;
			Player.Local.Transform.ClearInterpolation();
		}
		UI.Minimap.Singleton.MapImagePath = $"minimap/{CurrentPackage.Ident}.png";
		UI.Minimap.Singleton.Size = CurrentMap.Components.Get<MinimapRenderer>( FindMode.EverythingInSelfAndDescendants ).Size;
		UI.Minimap.Singleton.WorldTransform = CurrentMap.Components.Get<MinimapRenderer>( FindMode.EverythingInSelfAndDescendants ).WorldTransform;
		Player.Local.CurrentMap = CurrentPackage.FullIdent;
	}
	public static void TransformPlayerToPoint( GameObject point )
	{
		if ( Player.Local.IsValid() && Player.Local.IsDriver )
		{
			Player.Local.CurrentVehicle.EjectPassengers();
			var controller = Player.Local.CurrentVehicle.Controller;
			controller.Body.MotionEnabled = false;
			Player.Local.CurrentVehicle.WorldTransform = point.WorldTransform.WithScale( 1 ).Add( Vector3.Up * 50f, false );
			controller.Transform.ClearInterpolation();
			controller.Body.ClearForces();
			controller.Body.Velocity = 0;
			controller.Body.AngularVelocity = 0;
			controller.Invoke( 0.3f, () =>
			{
				if ( controller.IsValid() )
					controller.Body.MotionEnabled = true;
			} );
		}
		else
		{
			if ( Player.Local.IsValid() )
			{
				Player.Local.GameObject.SetParent( null );
				Player.Local.WorldPosition = point.WorldPosition;
				Player.Local.Transform.ClearInterpolation();
			}
		}
		UI.Minimap.Singleton.MapImagePath = "minimap/miami.png";
		UI.Minimap.Singleton.Size = 250000;
		UI.Minimap.Singleton.WorldTransform = global::Transform.Zero;
	}
}
