using Sandbox;

[Title("Minimap Static Icons Spawner")]
[Category("UI")]
public sealed class MinimapStaticIconsSpawner : Component
{
	private static readonly Vector3[] TuningSalonPositions =
	{
		new Vector3( -25399.416f, 103455.43f, 900f ),
		new Vector3( 1724.0022f, 124763.914f, 900f ),
		new Vector3( -20831.2871f, 48205.8984f, 900f ),
	};

	protected override void OnStart()
	{
		for ( var i = 0; i < TuningSalonPositions.Length; i++ )
		{
			var go = new GameObject( true, $"Minimap Icon - Tuning Salon {i + 1}" );
			go.WorldPosition = TuningSalonPositions[i];

			var icon = go.AddComponent<Sandbox.UI.MinimapIcon>();
			icon.IconPath = "/ui/minimap/wrench.png";
			icon.IconScale = 1.0f;
		}
	}
}
