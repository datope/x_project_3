public partial class DeathCameraTarget : Component, IPhysgunEvent
{
	public Connection Connection { get; set; }
	public DateTime Created { get; set; }

	protected override void OnEnabled()
	{
		Invoke( 60.0f, GameObject.Destroy );
	}

	void IPhysgunEvent.OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( !Ownable.OwnershipChecks ) return;
		if ( !Ownable.HasAccess( e.Grabber, Connection ) )
			e.Cancelled = true;
	}
}
