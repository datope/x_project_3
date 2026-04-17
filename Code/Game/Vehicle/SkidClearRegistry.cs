namespace Sandbox;

/// <summary>
/// SimDrive и Lada2108 держат отдельные очереди скидов; один <c>clear_skids</c> чистит все.
/// </summary>
public static class SkidClearRegistry
{
	public static System.Action ClearExtraSkidQueues;
}
