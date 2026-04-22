using Sandbox;

namespace Sandbox.UI;

[Title( "Speed trap readout" )]
[Category( "UI" )]
public sealed partial class SpeedTrapHud : PanelComponent
{
	private const float DefaultShowSeconds = 3.4f;
	private static SpeedTrapHud _instance;

	[Property, Group( "Display" )] public float ShowSeconds { get; set; } = DefaultShowSeconds;

	private bool _visible;
	private float _hideAfter;
	private string _kmhText = "--";

	/// <summary>Показать зафиксированную скорость (только у локального клиента).</summary>
	public static void Show( float speedKmh )
	{
		if ( _instance is { IsValid: true } && Game.IsPlaying )
		{
			_instance._kmhText = $"{speedKmh:0}";
			_instance._visible = true;
			_instance._hideAfter = (float)Time.Now + _instance.ShowSeconds;
		}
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

	protected override void OnUpdate()
	{
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0f;
		Panel.Style.Top = 22f * Hud.Scale;
		Panel.Style.ZIndex = 115;

		var hideHud = Player.FindLocalPlayer()?.WantsHideHud ?? false;
		SetClass( "hide", hideHud || !_visible );

		if ( _visible && Time.Now >= (double)_hideAfter )
		{
			_visible = false;
		}
	}

	protected override int BuildHash() =>
		HashCode.Combine( _visible, _hideAfter, _kmhText, ShowSeconds );
}
