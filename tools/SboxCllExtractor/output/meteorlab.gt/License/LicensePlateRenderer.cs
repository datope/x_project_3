using Sandbox.Resources;
using System.Threading;

namespace Sandbox.Driving;

public sealed class LicensePlateRenderer : Component
{
	[Property] public string Country { get; set; } = "Japan";
	[Property, Change( nameof( OnLicenseChanged ) )] public CarLicense License { get; set; }

	[Property] private Decal Numbers { get; set; }
	[Property] private Decal Region { get; set; }

	CancellationTokenSource genToken;

	private void OnLicenseChanged( CarLicense oldVal, CarLicense newVal )
	{
		// Example: update the decal texture or text
		if ( Numbers != null && License != null )
		{
			GenerateDecalScope();
		}
	}


	private async void GenerateDecalScope()
	{

		genToken?.Cancel();
		genToken = new();
		var generatorNumbers = new TextTextureGenerator
		{
			TextScope = new TextRendering.Scope
			{
				FontName = "JDMGT-R34",
				Text = License.PlateNumber,
				TextColor = new Color( 0.02f, 0.38f, 0.20f, 1.00f ),
				FontSize = 90,
				LetterSpacing = 0,
				LineHeight = 1,
			},
			Size = 408
		};


		var generatorRegion = new TextTextureGenerator
		{
			TextScope = new TextRendering.Scope
			{
				FontName = "JDMGT-R34",
				Text = License.Region,
				TextColor = new Color( 0.02f, 0.38f, 0.20f, 1.00f ),
				FontSize = 80,
				LetterSpacing = 0,
				LineHeight = 1,
			},
			Size = 608
		};

		await GameTask.WorkerThread();


		try
		{
			if ( Numbers.IsValid() )
				Numbers.Decals[0].ColorTexture = await generatorNumbers.CreateAsync( new()
				{
					ForDisk = false
				}, genToken.Token );


		}
		catch ( Exception ) { }
		try
		{
			if ( Region.IsValid() )
				Region.Decals[0].ColorTexture = await generatorRegion.CreateAsync( new()
				{
					ForDisk = false
				}, genToken.Token );

		}
		catch ( Exception ) { }
	}
}
