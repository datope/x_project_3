using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public sealed class CleanupDiagnostics : GameObjectSystem<CleanupDiagnostics>
{
	private const int MinimumObjectsToDump = 50;
	private const int MinimumComponentsToDump = 20;
	private const int MaxGroupsToPrint = 30;
	private const int MaxDetailsToPrint = 160;

	private static bool WatchEnabled;
	private static bool DumpedOnClose;
	private static bool DumpedOnDispose;
	private static DateTime NextWatchDumpUtc;
	private static float WatchIntervalSeconds = 5f;

	public CleanupDiagnostics( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishUpdate, 10_000, Tick, "CleanupDiagnostics" );
	}

	[ConCmd( "xcleanup_dump" )]
	public static void DumpActiveScene()
	{
		var dumps = GetRuntimeSceneDumps()
			.ToArray();

		if ( dumps.Length == 0 )
		{
			Log.Warning( "[CleanupDiagnostics] No runtime game scenes to dump." );
			return;
		}

		Log.Info( $"[CleanupDiagnostics] Dumping runtime game scenes (manual). Scenes: {dumps.Length}" );

		foreach ( var dump in dumps )
		{
			DumpScene( dump, "manual", detailed: true );
		}
	}

	[ConCmd( "xcleanup_watch" )]
	public static void Watch( int enabled = 1, float intervalSeconds = 5f )
	{
		WatchEnabled = enabled != 0;
		WatchIntervalSeconds = Math.Clamp( intervalSeconds, 1f, 60f );
		NextWatchDumpUtc = DateTime.UtcNow;
		Log.Info( $"[CleanupDiagnostics] Watch {(WatchEnabled ? "enabled" : "disabled")} interval={WatchIntervalSeconds:0.#}s" );
	}

	private void Tick()
	{
		if ( WatchEnabled && DateTime.UtcNow >= NextWatchDumpUtc )
		{
			NextWatchDumpUtc = DateTime.UtcNow.AddSeconds( WatchIntervalSeconds );
			DumpPrimaryRuntimeScene( "watch", detailed: true );
		}

		if ( DumpedOnClose || !Game.IsClosing )
			return;

		DumpedOnClose = true;
		DumpRuntimeScenes( "Game.IsClosing", detailed: true );
	}

	public override void Dispose()
	{
		if ( !DumpedOnDispose )
		{
			DumpedOnDispose = true;
			DumpRuntimeScenes( $"Dispose closing={Game.IsClosing}", detailed: true );
		}

		base.Dispose();
	}

	private static void DumpPrimaryRuntimeScene( string reason, bool detailed )
	{
		var dump = GetRuntimeSceneDumps()
			.OrderByDescending( x => x.Objects.Length )
			.FirstOrDefault();

		if ( dump is null )
			return;

		DumpScene( dump, reason, detailed );
	}

	private static void DumpRuntimeScenes( string reason, bool detailed )
	{
		var dumps = GetRuntimeSceneDumps().ToArray();
		if ( dumps.Length == 0 )
			return;

		Log.Info( $"[CleanupDiagnostics] Runtime scene dump ({reason}). Scenes: {dumps.Length}" );

		foreach ( var dump in dumps )
		{
			DumpScene( dump, reason, detailed );
		}
	}

	private static IEnumerable<SceneDump> GetRuntimeSceneDumps()
	{
		foreach ( var scene in Sandbox.Scene.All.Where( scene => scene is { IsValid: true } ) )
		{
			var dump = BuildSceneDump( scene );
			if ( dump.IsRuntimeGameScene )
				yield return dump;
		}
	}

	private static SceneDump BuildSceneDump( Scene scene )
	{
		var objects = scene.GetAllObjects( true )
			.Where( go => go is { IsValid: true } )
			.ToArray();

		var components = objects
			.SelectMany( go => go.Components.GetAll<Component>( FindMode.EverythingInSelf ) )
			.Where( x => x is not null && x.IsValid() )
			.ToArray();

		var sceneInfo = scene.GetAllComponents<SceneInformation>().FirstOrDefault();
		var rawTitle = sceneInfo?.Title;
		var title = string.IsNullOrWhiteSpace( rawTitle ) ? "<untitled>" : rawTitle;

		return new SceneDump( scene, title, objects, components );
	}

	private static void DumpScene( SceneDump dump, string reason, bool detailed )
	{
		var rootNames = string.Join( ", ", dump.Objects
			.Where( x => x.Parent is null )
			.Select( x => x.Name )
			.Where( x => !string.IsNullOrWhiteSpace( x ) )
			.Take( 12 ) );

		Log.Info( $"[CleanupDiagnostics] === Scene '{dump.Title}' ({reason}) === objects={dump.Objects.Length}, components={dump.Components.Length}, roots=[{rootNames}]" );

		foreach ( var group in dump.Components.GroupBy( x => x.GetType().Name ).OrderByDescending( x => x.Count() ).ThenBy( x => x.Key ).Take( MaxGroupsToPrint ) )
		{
			Log.Info( $"[CleanupDiagnostics] {group.Key}: {group.Count()}" );
		}

		if ( !detailed )
			return;

		var details = dump.Components
			.Where( IsUsefulDetail )
			.OrderBy( x => x.GetType().Name )
			.ThenBy( x => GetPath( x.GameObject ) )
			.Take( MaxDetailsToPrint )
			.ToArray();

		Log.Info( $"[CleanupDiagnostics] Useful details: {details.Length}/{dump.Components.Length}" );

		foreach ( var component in details )
		{
			var go = component.GameObject;
			Log.Info( $"[CleanupDiagnostics] - {component.GetType().Name} @ {GetPath( go )} | enabled={component.Enabled} objectEnabled={go.Enabled} networkMode={go.NetworkMode} orphaned={go.Network.NetworkOrphaned} owner={GetOwnerName( go )}" );
		}
	}

	private static bool IsUsefulDetail( Component component )
	{
		var typeName = component.GetType().Name;

		if ( component.GameObject.NetworkMode == NetworkMode.Object )
			return true;

		return typeName.Contains( "Player" )
			|| typeName.Contains( "Vehicle" )
			|| typeName.Contains( "Hud" )
			|| typeName.Contains( "Panel" )
			|| typeName.Contains( "Radio" )
			|| typeName.Contains( "Minimap" )
			|| typeName.Contains( "Scoreboard" )
			|| typeName.Contains( "Chat" )
			|| typeName.Contains( "Notice" )
			|| typeName.Contains( "Feed" )
			|| typeName.Contains( "Cleanup" );
	}

	private static string GetOwnerName( GameObject go )
	{
		if ( go is null || !go.IsValid() || go.Network.Owner is null )
			return "none";

		return $"{go.Network.Owner.DisplayName}({go.Network.Owner.Id})";
	}

	private static string GetPath( GameObject go )
	{
		if ( go is null || !go.IsValid() )
			return "<invalid>";

		var parts = new Stack<string>();
		for ( var current = go; current.IsValid(); current = current.Parent )
		{
			parts.Push( string.IsNullOrWhiteSpace( current.Name ) ? "<unnamed>" : current.Name );
		}

		var builder = new StringBuilder();
		while ( parts.Count > 0 )
		{
			if ( builder.Length > 0 )
				builder.Append( '/' );

			builder.Append( parts.Pop() );
		}

		return builder.ToString();
	}

	private sealed record SceneDump( Scene Scene, string Title, GameObject[] Objects, Component[] Components )
	{
		public bool IsRuntimeGameScene
		{
			get
			{
				if ( Objects.Length < MinimumObjectsToDump && Components.Length < MinimumComponentsToDump )
					return false;

				return Objects.Any( x =>
					x.Parent is null
					&& (x.Name == "System"
						|| x.Name == "Hud"
						|| x.Name == "Map"
						|| x.Name == "MapObjects"
						|| x.Name == "SpawnPoints") );
			}
		}
	}
}
