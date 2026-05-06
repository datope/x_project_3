using Sandbox;
using Sandbox.UI;
using System;
using System.Globalization;
using System.Linq;

namespace Sandbox.UI;

[Title( "Onboarding HUD" )]
[Category( "UI" )]
	public sealed partial class OnboardingHud : PanelComponent
	{
	private int _lastBuildHash = int.MinValue;
	private int _navHash;
	private bool _navVisible;
	private string _navTitle = "";
	private string _navDistance = "";
	private string _navArrowStyle = "";

	private bool HideHud => Player.FindLocalPlayer()?.WantsHideHud ?? false;
	private bool ShowTaskPanel => OnboardingFlow.IsActive && !HideHud && !DragyHud.IsOpen && !DragSession.IsActive;
	private bool ShowHint => OnboardingFlow.IsHintVisible && !HideHud;
	private static bool IsAnyZoneHintVisible =>
		TuneshopZoneHint.IsPanelVisible
		|| DragZoneHint.IsPanelVisible
		|| TimeTrialZoneHint.IsPanelVisible;
	private bool ShowNavigation =>
		_navVisible
		&& OnboardingFlow.IsActive
		&& !HideHud
		&& !DragSession.IsActive
		&& !IsAnyZoneHintVisible
		&& !TaxiPassengerHint.IsPanelVisible;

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

		OnboardingWaypointHud.UpdateRuntime();

		if ( OnboardingFlow.ShouldDestroyHud )
		{
			OnboardingFlow.DestroyHud();
			return;
		}

		UpdateNavigation();

		var h = BuildHash();
		if ( h != _lastBuildHash )
		{
			_lastBuildHash = h;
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
		state == OnboardingTaskState.Completed ? "✓" : "";

	private void UpdateNavigation()
	{
		_navVisible = false;
		_navTitle = "";
		_navDistance = "";
		_navArrowStyle = "";
		_navHash = 0;

		if ( IsAnyZoneHintVisible || TaxiPassengerHint.IsPanelVisible )
			return;

		var player = Player.FindLocalPlayer();
		if ( player is not { IsValid: true } )
			return;

		var playerPosition = player.GameObject.WorldPosition;
		if ( OnboardingFlow.IsTaxiNavigationStep && TaxiRidePoint.TryGetLocalTaxiVehicle( Scene, out var taxiCar ) )
			playerPosition = taxiCar.WorldPosition;

		if ( !OnboardingFlow.TryGetCurrentTarget( Scene, playerPosition, out var target ) )
			return;

		var toTarget = target.WorldPosition - playerPosition;
		toTarget.z = 0f;
		if ( toTarget.LengthSquared < 1f )
			return;

		var facing = GetPlayerFacingRotation( player );
		var forward = facing.Forward.WithZ( 0f ).Normal;
		var right = facing.Right.WithZ( 0f ).Normal;
		var dir = toTarget.Normal;

		var signedAngle = MathX.RadianToDegree( MathF.Atan2( Vector3.Dot( dir, right ), Vector3.Dot( dir, forward ) ) );
		var inv = CultureInfo.InvariantCulture;

		_navVisible = true;
		_navTitle = target.Title;
		_navDistance = FormatDistance( toTarget.Length );
		_navArrowStyle = $"transform: rotate({signedAngle.ToString( inv )}deg);";
		_navHash = HashCode.Combine(
			_navTitle,
			_navDistance,
			MathF.Round( signedAngle / 2f ) );
	}

	private static Rotation GetPlayerFacingRotation( Player player )
	{
		if ( player?.Scene is { IsValid: true } scene && player.Controller.IsValid() )
		{
			var chair = scene.GetAll<BaseChair>()
				.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == player.Controller );
			if ( chair.IsValid() )
				return chair.GameObject.WorldRotation;
		}

		return player?.EyeTransform.Rotation ?? Rotation.Identity;
	}

	private static string FormatDistance( float worldUnits )
	{
		var meters = worldUnits * 0.0254f;
		if ( meters >= 1000f )
			return $"{(meters / 1000f).ToString( "0.0", CultureInfo.InvariantCulture )} km";

		return $"{MathF.Ceiling( meters ).ToString( "0", CultureInfo.InvariantCulture )} m";
	}

	protected override int BuildHash()
	{
		var flowHash = HashCode.Combine(
			OnboardingFlow.Revision,
			OnboardingFlow.IsHintVisible,
			OnboardingFlow.IsActive );

		return HashCode.Combine(
			flowHash,
			DragSession.IsActive,
			DragyHud.IsOpen,
			HideHud,
			IsAnyZoneHintVisible,
			TaxiPassengerHint.IsPanelVisible,
			_navHash );
	}
}
