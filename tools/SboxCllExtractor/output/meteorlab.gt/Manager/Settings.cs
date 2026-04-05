using Sandbox.Audio;
using System.ComponentModel;
using VeloX;

namespace Sandbox;

internal sealed class Settings
{
	private const string FileName = "settings.json";
	private static Settings _current;
	private static readonly object _sync = new();

	public static Settings Current
	{
		get { lock ( _sync ) return _current ??= Load() ?? new Settings(); }
		set { lock ( _sync ) _current = value ?? new Settings(); }
	}

	private void Save() => FileSystem.Data.WriteJson( FileName, this );
	public static void SaveCurrent() { lock ( _sync ) Current.Save(); }
	public static void Reload() { lock ( _sync ) { _current = Load() ?? new Settings(); } }
	public static void ResetToDefaults() { lock ( _sync ) { Current = new Settings(); Current.Save(); } }

	private static Settings Load()
	{
		try { return FileSystem.Data.ReadJson<Settings>( FileName ); }
		catch { return null; }
	}

	// ── Graphics ──────────────────────────────────────────────────────────────

	[Property, Group( "Graphics" ), Range( 1000, 100000 ), Step( 1 )]
	public float RenderDistance { get; set; } = 21000;

	[Property, Group( "Graphics" )]
	public bool EnableSSAO { get; set; } = true;

	[Property, Group( "Graphics" )]
	public bool EnableSSR { get; set; } = true;

	[Property, Group( "Graphics" ), Range( 0, 4 ), Step( 1 ), DisplayName( "SSR Quality" )]
	public float SSRQuality { get; set; } = 2;

	[Property, Group( "Graphics" ), Range( 128, 8192 ), Step( 128 ), DisplayName( "Sticker Resolution (Own)" )]
	public float BakeResolutionOwn { get; set; } = 2048;
	[Property, Group( "Graphics" ), Range( 128, 8192 ), Step( 128 ), DisplayName( "Sticker Resolution (Others)" )]
	public float BakeResolutionOthers { get; set; } = 1024;

	// ── Camera ──────────────────────────────────────────────────────────────

	[Property, Group( "Camera" ), Range( 0, 2 ), Step( 0.05f ), DisplayName( "Speed Shake Strength" )]
	public float CameraShakeStrength { get; set; } = 1.0f;

	// ── Gameplay ──────────────────────────────────────────────────────────────

	[Property, Group( "Gameplay" )]
	public bool ManualTransmission { get; set; } = false;

	[Property, Group( "Gameplay" ), DisplayName( "Enable ESC" )]
	public bool EnableESC { get; set; } = true;

	[Property, Group( "Gameplay" ), DisplayName( "Enable ABS" )]
	public bool EnableABS { get; set; } = true;

	[Property, Group( "Gameplay" ), DisplayName( "Enable TCS" )]
	public bool EnableTCS { get; set; } = true;

	// ── Volume ────────────────────────────────────────────────────────────────

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float CarVolume { get; set; } = 0.1f;

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float EngineVolume { get; set; } = 1f;

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float WheelsVolume { get; set; } = 1f;

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float ImpactVolume { get; set; } = 1f;

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float HornVolume { get; set; } = 1f;

	[Property, Group( "Volume" ), Range( 0, 1 ), Step( 0.01f )]
	public float RadioVolume { get; set; } = 1f;
}


public sealed class SettingsProvider : GameObjectSystem
{
	private bool _applied;

	public SettingsProvider( Scene scene ) : base( scene )
	{
#if SERVER
#else
		Settings.Reload();
		Listen( Stage.StartUpdate, 0, OnStartUpdate, "SettingsApply" );
#endif
	}

	private void OnStartUpdate()
	{
		if ( _applied ) return;

		var scene = Game.ActiveScene;
		if ( !scene.IsValid() || !scene.Camera.IsValid() )
			return;

		_applied = true;
		ApplySetting();
	}

	public static void ApplySetting()
	{
		var Scene = Game.ActiveScene;
		if ( !Scene.IsValid() )
			return;
		if ( !Scene.Camera.IsValid() )
			return;

		Scene.Camera.ZFar = Settings.Current.RenderDistance;
		ConsoleSystem.Run( "r_ssr_downsample_ratio", 5 - Settings.Current.SSRQuality );
		var fog = Scene.Camera.GetComponent<CubemapFog>( true );
		if ( fog.IsValid() )
		{
			fog.StartDistance = (Settings.Current.RenderDistance - 1000) / 2;
			fog.EndDistance = Settings.Current.RenderDistance - 1000;
		}

		var ssao = Scene.Camera.GetComponent<AmbientOcclusion>( true );
		if ( ssao.IsValid() )
			ssao.Enabled = Settings.Current.EnableSSAO;

		var ssr = Scene.Camera.GetComponent<ScreenSpaceReflections>( true );
		if ( ssr.IsValid() )
			ssr.Enabled = Settings.Current.EnableSSR;

		VeloXCar.UseESC = Settings.Current.EnableESC;
		VeloXCar.UseABS = Settings.Current.EnableABS;
		VeloXCar.UseTCS = Settings.Current.EnableTCS;
		Mixer.FindMixerByName( "Car" )?.Volume = Settings.Current.CarVolume;
		Mixer.FindMixerByName( "Engine" )?.Volume = Settings.Current.EngineVolume;
		Mixer.FindMixerByName( "Wheels" )?.Volume = Settings.Current.WheelsVolume;
		Mixer.FindMixerByName( "Impact" )?.Volume = Settings.Current.ImpactVolume;
		Mixer.FindMixerByName( "Horn" )?.Volume = Settings.Current.HornVolume;
		Mixer.FindMixerByName( "Radio" )?.Volume = Settings.Current.RadioVolume;

	}


	public static void SaveSettings()
	{
		ApplySetting();
		Settings.SaveCurrent();
	}
	public static void ResetToDefault()
	{
		Settings.ResetToDefaults();
		ApplySetting();
	}
}
