using Sandbox;

namespace VeloxNeo;

/// <summary>
/// РџСЂРѕР±СЂР°СЃС‹РІР°РµС‚ СЃРѕР±С‹С‚РёСЏ РєРѕР»Р»РёР·РёР№ РѕС‚ С„РёР·РёС‡РµСЃРєРѕРіРѕ РєСѓР·РѕРІР° РѕР±СЂР°С‚РЅРѕ РІ СЃРµС‚РµРІРѕР№ РєРѕРЅС‚СЂРѕР»Р»РµСЂ (Soft Sync).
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
