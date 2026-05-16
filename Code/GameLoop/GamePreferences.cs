/// <summary>
/// The local user's preferences in Deathmatch
/// </summary>
public static class GamePreferences
{
	/// <summary>
	/// Enables automatic switching to better weapons on item pickup
	/// </summary>
	[ConVar( "sb.autoswitch", ConVarFlags.UserInfo | ConVarFlags.Saved )]
	public static bool AutoSwitch { get; set; } = true;

	/// <summary>
	/// Enables fast switching between inventory weapons
	/// </summary>
	[ConVar( "sb.fastswitch", ConVarFlags.Saved )]
	public static bool FastSwitch { get; set; } = false;

	/// <summary>
	/// Intensity of your camera's screenshake
	/// </summary>
	[ConVar( "sb.viewbob", ConVarFlags.Saved )]
	[Group( "Camera" )]
	public static bool ViewBobbing { get; set; } = true;

	/// <summary>
	/// Intensity of your camera's screenshake
	/// </summary>
	[ConVar( "sb.screenshake", ConVarFlags.Saved )]
	[Range( 0.1f, 2f ), Step( 0.1f ), Group( "Camera" )]
	public static float Screenshake { get; set; } = 0.3f;

	/// <summary>
	/// Full post-processing stack on the main camera (bloom, tonemap, etc.). Disable if you see ghosting or banding.
	/// </summary>
	[ConVar( "sb.postprocessing", ConVarFlags.Saved )]
	[Group( "Camera" )]
	public static bool PostProcessing { get; set; } = true;

	/// <summary>
	/// Maximum extra vertical FOV degrees the car speed effect can add on top of the base driving FOV.
	/// 0 = no FOV stretch from speed. Default matches the natural curve peak (~60°).
	/// </summary>
	[ConVar( "sb.fov_speed_extra", ConVarFlags.Saved )]
	[Group( "Camera" )]
	public static float FovSpeedExtra { get; set; } = 60f;

	/// <summary>
	/// Shows local control hint strips for on-foot, vehicle, minimap, and vehicle music UI.
	/// </summary>
	[ConVar( "sb.controlhints", ConVarFlags.Saved )]
	[Group( "UI" )]
	public static bool ControlHints { get; set; } = true;

	/// <summary>
	/// Keeps regular minimap icons visible on the small minimap while taxi/truck navigation is active.
	/// </summary>
	[ConVar( "sb.minimap_show_all_icons_during_jobs", ConVarFlags.Saved )]
	[Group( "UI" )]
	public static bool ShowAllSmallMinimapIconsDuringJobs { get; set; } = false;

	/// <summary>
	/// Plays local combo chain UI sounds.
	/// </summary>
	[ConVar( "sb.combo_chain_sounds", ConVarFlags.Saved )]
	[Group( "UI" )]
	public static bool ComboChainSounds { get; set; } = true;
}
