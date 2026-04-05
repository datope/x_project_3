using Sandbox.Driving;

public sealed class MinimapIcon : Component, IMinimapIcon
{
	[Property, ImageAssetPath] public string IconPath { get; set; }
	[Property] public Color Color { get; set; } = Color.White;
	[Property] public string Name { get; set; }

	public bool IgnoreOpacity => false;

	protected override void OnEnabled()
	{
		IMinimapElement.Register( this );
	}
	protected override void OnDisabled()
	{
		IMinimapElement.Unregister( this );
	}

	public bool IsVisible()
	{
		return true;
	}


	protected override void DrawGizmos()
	{

		if ( !IsVisible() )
			return;
		Gizmo.Draw.IgnoreDepth = true;
		Gizmo.Draw.Sprite( Vector3.Zero, 32, Texture.Load( IconPath ), false );

	}

}

public sealed class MinimapPlayerIcon : Component, IMinimapLabel
{
	protected override void OnStart()
	{
		IMinimapElement.Register( this );
	}
	protected override void OnDestroy()
	{
		IMinimapElement.Unregister( this );
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !Player.Local.IsValid() )
			return;
		WorldPosition = Player.Local.WorldPosition;
	}

	public string Name => Components.Get<PlayerData>( FindMode.EverythingInSelf )?.DisplayName ?? "?";

	public string Label => "◉";

	public Color LabelColor => Color.White;

	public float Size => 12;

	public bool IgnoreOpacity => false;

	public bool IsVisible()
	{
		return IsProxy;
	}

}


public sealed class LocalCarIcon : Component, IMinimapIcon
{
	protected override void OnAwake()
	{
		Flags = Flags.WithFlag( ComponentFlags.NotNetworked, true );
	}
	protected override void OnStart()
	{
		IMinimapElement.Register( this );
	}
	protected override void OnDestroy()
	{
		IMinimapElement.Unregister( this );
	}

	public string Name => "Your Car";

	public string IconPath => "ui/icons/local_car.png";

	public bool IgnoreOpacity => true;

	public bool IsVisible()
	{
		if ( Components.TryGet<Car>( out var car ) && car.Driver == Player.Local?.Controller ) return false;
		return true;
	}

}

public sealed class LocalPointIcon : Component, IMinimapIcon
{
	protected override void OnAwake()
	{
		Flags = Flags.WithFlag( ComponentFlags.NotNetworked, true );
	}

	protected override void OnStart()
	{
		IMinimapElement.Register( this );
	}
	protected override void OnDestroy()
	{
		IMinimapElement.Unregister( this );
	}

	public string Name => "Your Destination";

	public string IconPath => "ui/icons/point.png";

	public bool IgnoreOpacity => true;

	public bool IsVisible() => true;

}
