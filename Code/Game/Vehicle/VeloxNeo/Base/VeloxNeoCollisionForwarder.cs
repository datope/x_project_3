using Sandbox;

namespace VeloxNeo;

/// <summary>
/// Пробрасывает события коллизий от физического кузова обратно в сетевой контроллер (Soft Sync).
/// </summary>
public sealed class VeloxNeoCollisionForwarder : Component, Component.ICollisionListener
{
	public VeloxNeoBase Vehicle { get; set; }

	public void OnCollisionStart( Collision collision )
	{
		if ( Vehicle.IsValid() && Vehicle is ICollisionListener listener )
		{
			listener.OnCollisionStart( collision );
		}
	}

	public void OnCollisionUpdate( Collision collision )
	{
		if ( Vehicle.IsValid() && Vehicle is ICollisionListener listener )
		{
			listener.OnCollisionUpdate( collision );
		}
	}

	public void OnCollisionStop( CollisionStop collision )
	{
		if ( Vehicle.IsValid() && Vehicle is ICollisionListener listener )
		{
			listener.OnCollisionStop( collision );
		}
	}
}
