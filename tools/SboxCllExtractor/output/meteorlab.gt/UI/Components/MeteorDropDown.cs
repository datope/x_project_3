namespace Sandbox.UI;

public sealed class MeteorDropDown : DropDown
{

	public override void Open()
	{
		if ( Popup.IsValid() )
			return;
		base.Open();
		Popup.StyleSheet.Remove( "*" );
		Popup.StyleSheet.Load( "UI/Components/popup.scss" );
	}
}
