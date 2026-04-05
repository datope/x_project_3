
public interface IMinimapElement : IValid
{
	public string Name { get; }
	public bool IgnoreOpacity { get; }

	public static IMinimapElement Solo;
	public static HashSet<IMinimapElement> All = [];

	public static void Register( IMinimapElement element )
	{
		All.Add( element );
	}

	public static void Unregister( IMinimapElement element )
	{
		All.Remove( element );
	}

	public Vector3 WorldPosition { get; }
	public bool IsVisible();
}

public interface IMinimapIcon : IMinimapElement
{
	public string IconPath { get; }
	public Color Color => Color.White;
	public int IconOrder => 22;
}

public interface ICustomMinimapIcon : IMinimapIcon
{
	public string CustomStyle { get; }
}

public interface IDirectionalMinimapIcon : ICustomMinimapIcon
{
	public bool EnableDirectional { get; }
	public Angles Direction { get; }
}

public interface IMinimapVolume : IMinimapElement
{
	public Color Color { get; }
	public Color LineColor { get; }
	public Vector3 Size { get; }
	public Angles Angles { get; }
}

public interface IMinimapLabel : IMinimapElement
{
	public string Label { get; }
	public Color LabelColor { get; }
	public float Size { get; }
}
