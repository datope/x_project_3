using Sandbox;

[Title("Minimap Static Icons Spawner")]
[Category("UI")]
public sealed class MinimapStaticIconsSpawner : Component
{
    // -14391.36, 101749.4, 900.0
    protected override void OnStart()
    {
        // Создаем объект для иконки гаечного ключа (мастерская/СТО)
        var wrenchIconObj = new GameObject( true, "Minimap Icon - Wrench" );
        wrenchIconObj.WorldPosition = new Vector3( -14391.36f, 101749.4f, 900.0f );
        
        var iconComp = wrenchIconObj.AddComponent<Sandbox.UI.MinimapIcon>();
        
        // Ты можешь поменять путь на нужную тебе иконку из проекта, например "ui/icons/wrench.png"
        iconComp.IconPath = "/ui/minimap/wrench.png"; 
        iconComp.IconScale = 1.0f;
    }
}
