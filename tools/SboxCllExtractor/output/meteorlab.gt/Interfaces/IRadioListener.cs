

namespace Sandbox;

public interface IRadioListener : ISceneEvent<IRadioListener>
{
	void OnChange( RadioEntry radio ) { }
	void OnVolumeChange( float volume ) { }
	
}

public class RadioEntry
{
	public string Title { get; set; }
	public string url { get; set; }

}
