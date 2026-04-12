using Sandbox;

namespace Lada2108;

/// <summary>
/// Пробрасывает события коллизий от физического кузова обратно в сетевой контроллер (Soft Sync).
/// </summary>
public sealed class Lada2108CollisionForwarder : Component, Component.ICollisionListener
{
	public Lada2108Base Vehicle { get; set; }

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
