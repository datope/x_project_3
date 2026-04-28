namespace Sandbox.UI;

public sealed partial class F4MenuRazor
{
	public const float FovSpeedExtraSliderMax = 100f;

	public float FovSpeedExtraValue
	{
		get => GamePreferences.FovSpeedExtra;
		set => GamePreferences.FovSpeedExtra = System.Math.Clamp( value, 0f, FovSpeedExtraSliderMax );
	}
}
