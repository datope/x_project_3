
using Sandbox.Driving;

public sealed class LicensePlateComponent : Component
{
	[Property] public string Country { get; set; } = "Russia";
	[Property, Change( nameof( OnLicenseChanged ) )] public CarLicense License { get; set; }

	[Property] public LicensePlateRenderer Renderer { get; private set; }

	private void OnLicenseChanged( CarLicense oldVal, CarLicense newVal )
	{
		Renderer.License = newVal;
	}
}
