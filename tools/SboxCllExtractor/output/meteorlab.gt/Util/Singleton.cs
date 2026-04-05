namespace Sandbox;

public abstract class Singleton<T> : Component where T : Singleton<T>
{
	[SkipHotload]
	public static T Instance { get; private set; }

	protected override void OnAwake()
	{
		if ( Instance is not null && Instance != this )
		{
			Log.Warning( $"[Singleton] Duplicate {typeof( T ).Name} detected. Destroying." );
			Destroy();
			return;
		}

		Instance = (T)this;
	}

	protected override void OnDestroy()
	{
		if ( Instance == this )
			Instance = null;
	}
}
