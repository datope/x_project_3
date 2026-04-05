namespace Sandbox;

public abstract class PanelComponentSingleton<T> : PanelComponent, IHotloadManaged where T : PanelComponentSingleton<T>
{
	[SkipHotload]
	public static T Singleton { get; private set; } = null;



	protected override void OnAwake()
	{
		if ( Singleton == null )
		{
			Singleton = this as T;

		}
		else if ( Singleton != this )
		{
			Log.Warning( $"An instance of '{typeof( T )}' already exist, destroying object !" );

			Destroy();
		}
	}



	void IHotloadManaged.Destroyed( Dictionary<string, object> _State )
	{
		_State["IsActive"] = Singleton == this;
	}



	void IHotloadManaged.Created( IReadOnlyDictionary<string, object> _State )
	{
		if ( _State.GetValueOrDefault( "IsActive" ) is true )
		{
			Singleton = this as T;
		}
	}



	protected override void OnDestroy()
	{
		if ( Singleton == this )
		{
			Singleton = null;

		}
	}
}
