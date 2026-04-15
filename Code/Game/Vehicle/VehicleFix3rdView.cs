namespace Sandbox.Driving;

/// <summary>
/// Один флаг для консоли <c>fix3rdview</c> и клавиши в машине (все типы авто).
/// </summary>
public static class VehicleFix3rdView
{
	[ConVar( "fix3rdview" )]
	public static bool Enabled { get; set; } = false;
}
