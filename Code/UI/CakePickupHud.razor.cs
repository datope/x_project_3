using Sandbox;
using Sandbox.UI;

namespace Sandbox.UI;

[Title( "Cake Pickup HUD" )]
[Category( "UI" )]
public sealed partial class CakePickupHud : PanelComponent
{
	private const float ShowDuration = 3.2f;
	private const float FadeDuration = 0.6f;

	private static CakePickupHud _instance;

	private int _count;
	private int _total;
	private float _showUntil;

	public bool IsVisible => (float)Time.Now < _showUntil;
	public bool IsFading => IsVisible && (float)Time.Now > _showUntil - FadeDuration;

	public static void NotifyCollected( int count, int total )
	{
		if ( _instance is not { IsValid: true } )
			return;

		_instance._count = count;
		_instance._total = total;
		_instance._showUntil = (float)Time.Now + ShowDuration;
	}

	protected override void OnStart()
	{
		_instance = this;
		Panel.AcceptsFocus = false;
	}

	protected override void OnDestroy()
	{
		if ( _instance == this )
			_instance = null;
	}

	protected override int BuildHash()
	{
		return System.HashCode.Combine( IsVisible, IsFading, _count, _total );
	}
}
