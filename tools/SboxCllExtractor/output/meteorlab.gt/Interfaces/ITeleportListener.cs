

namespace Sandbox;

public interface ITeleportListener : ISceneEvent<ITeleportListener>
{
	void OnDownload( Package package ) { }
	void OnDownloaded( Package package ) { }
	void OnPreTeleport( Package package ) { }
	void OnPostTeleport( Package package ) { }
	void OnMapsFetch() { }
	bool CanTeleport( Package package, ref string reason ) { return true; }
}
