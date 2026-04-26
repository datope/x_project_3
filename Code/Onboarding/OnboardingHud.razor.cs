using Sandbox;
using Sandbox.UI;
using System;

namespace Sandbox.UI;

[Title( "Onboarding HUD" )]
[Category( "UI" )]
public sealed partial class OnboardingHud : PanelComponent
{
	private int _seenRevision = -1;

	private bool HideHud => Player.FindLocalPlayer()?.WantsHideHud ?? false;
	private bool ShowTaskPanel => OnboardingFlow.IsActive && !HideHud && !DragyHud.IsOpen;
	private bool ShowHint => OnboardingFlow.IsHintVisible && !HideHud;

	protected override void OnStart()
	{
		Panel.AcceptsFocus = false;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0;
		Panel.Style.Top = 0;
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.ZIndex = 118;
	}

	protected override void OnUpdate()
	{
		Panel.AcceptsFocus = false;

		if ( OnboardingFlow.ShouldDestroyHud )
		{
			OnboardingFlow.DestroyHud();
			return;
		}

		if ( _seenRevision != OnboardingFlow.Revision )
		{
			_seenRevision = OnboardingFlow.Revision;
			StateHasChanged();
		}
	}

	private static string GetTaskClass( OnboardingTaskState state ) =>
		state switch
		{
			OnboardingTaskState.Active => "is-active",
			OnboardingTaskState.Completed => "is-completed",
			_ => "is-inactive"
		};

	private static string GetCheckIcon( OnboardingTaskState state ) =>
		state == OnboardingTaskState.Completed ? "✓" : "○";

	protected override int BuildHash()
	{
		return HashCode.Combine(
			OnboardingFlow.Revision,
			OnboardingFlow.IsHintVisible,
			OnboardingFlow.IsActive,
			DragyHud.IsOpen,
			HideHud
		);
	}
}
