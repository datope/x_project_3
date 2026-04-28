using Sandbox;

namespace Sandbox.UI;

/// <summary>
/// Client-side rotating hints. Scheduled per-client inside the <see cref="Notices"/> component to avoid shared static state in multiplayer.
/// </summary>
public class Hints
{
	const float FirstDelaySeconds = 30f;
	const float BetweenHintsSeconds = 180f;

	/// <summary> How long each hint notice stays on screen (seconds). </summary>
	const float HintNoticeSeconds = 5f;

	[ConVar( "cl_showhints", ConVarFlags.Saved | ConVarFlags.GameSetting, Help = "Whether to display popup hints." )]
	public static bool cl_showhints { get; set; } = true;

	/// <summary> 0 = wait first delay, 1 = after discord, 2 = after bugreport, 3 = after game menu, 4 = after minimap. </summary>
	int _phase;

	RealTimeSince _phaseStarted;
	float _waitSeconds;
	bool _scheduleInitialized;

	/// <summary> Called from <see cref="Notices.OnUpdate"/> on each client. </summary>
	public void TickSchedule()
	{
		if ( Application.IsDedicatedServer )
			return;

		if ( !_scheduleInitialized )
		{
			_scheduleInitialized = true;
			_phase = 0;
			_waitSeconds = FirstDelaySeconds;
			_phaseStarted = 0;
		}

		if ( !cl_showhints )
			return;

		if ( _phaseStarted < _waitSeconds )
			return;

		switch ( _phase )
		{
			case 0:
				ShowDiscord();
				_phase = 1;
				_waitSeconds = BetweenHintsSeconds;
				break;
			case 1:
				ShowBugReport();
				_phase = 2;
				_waitSeconds = BetweenHintsSeconds;
				break;
			case 2:
				ShowGameMenu();
				_phase = 3;
				_waitSeconds = BetweenHintsSeconds;
				break;
			case 3:
				ShowMinimap();
				_phase = 4;
				_waitSeconds = BetweenHintsSeconds;
				break;
			case 4:
				ShowDiscord();
				_phase = 1;
				_waitSeconds = BetweenHintsSeconds;
				break;
			default:
				_phase = 0;
				_waitSeconds = FirstDelaySeconds;
				break;
		}

		_phaseStarted = 0;
	}

	void ShowDiscord()
	{
		var phrase = Game.Language.GetPhrase( "hint.discord" );
		phrase = ReplaceSpecialTokens( phrase );
		Notices.AddNotice( F4MenuRazor.TexDiscord, phrase, HintNoticeSeconds );
		PlayHintSound();
	}

	void ShowBugReport()
	{
		var phrase = Game.Language.GetPhrase( "hint.bugreport" );
		phrase = ReplaceSpecialTokens( phrase );
		Notices.AddNotice( F4MenuRazor.TexDiscord, phrase, HintNoticeSeconds );
		PlayHintSound();
	}

	void ShowGameMenu()
	{
		var phrase = Game.Language.GetPhrase( "hint.gamemenu" );
		phrase = ReplaceSpecialTokens( phrase );
		Notices.AddNotice( "ℹ️", Color.White, phrase, HintNoticeSeconds );
		PlayHintSound();
	}

	void ShowMinimap()
	{
		var phrase = Game.Language.GetPhrase( "hint.minimapexpand" );
		phrase = ReplaceSpecialTokens( phrase );
		Notices.AddNotice( "ℹ️", Color.White, phrase, HintNoticeSeconds );
		PlayHintSound();
	}

	void PlayHintSound()
	{
		// Same asset as client connect chime (see Chat.OnConnected).
		Sound.Play( "sounds/ui/popup.open.sound" );
	}

	/// <summary> For console: hints_debug / hints_debug 1 / hints_debug 2 / hints_debug 3 </summary>
	public void DebugShow( int index )
	{
		switch ( index )
		{
			case 1:
				ShowDiscord();
				return;
			case 2:
				ShowBugReport();
				return;
			case 3:
				ShowGameMenu();
				return;
			case 4:
				ShowMinimap();
				return;
			default:
				ShowDiscord();
				ShowBugReport();
				ShowGameMenu();
				ShowMinimap();
				return;
		}
	}

	string ReplaceSpecialTokens( string input )
	{
		if ( !input.Contains( '{' ) ) return input;
		if ( !input.Contains( '}' ) ) return input;

		input = System.Text.RegularExpressions.Regex.Replace( input,
			@"{key:([^}]+)}",
			match =>
			{
				string label = match.Groups[1].Value.Trim();
				return $"<span class=\"key\"> {label} </span>";
			} );

		input = System.Text.RegularExpressions.Regex.Replace( input,
			@"{input:([^}]+)}",
			match =>
			{
				string key = match.Groups[1].Value.Trim();
				return $"<span class=\"key\"> {Input.GetButtonOrigin( key )} </span>";
			} );

		return input;
	}
}

public static class HintsDebugCommands
{
	[ConCmd( "hints_debug", Help = "Test rotating hints: hints_debug | hints_debug 1|2|3" )]
	public static void HintsDebug( string index = "" )
	{
		if ( Application.IsDedicatedServer )
			return;

		var notices = Game.ActiveScene?.Get<Notices>();
		if ( notices == null || notices.HintsInstance == null )
			return;

		if ( string.IsNullOrWhiteSpace( index ) )
		{
			notices.HintsInstance.DebugShow( 0 );
			return;
		}

		if ( int.TryParse( index.Trim(), out var n ) && n is >= 1 and <= 4 )
			notices.HintsInstance.DebugShow( n );
		else
			notices.HintsInstance.DebugShow( 0 );
	}
}
