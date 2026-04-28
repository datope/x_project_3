using VeloxNeo.Driving;
using Sandbox;

namespace Sandbox.UI;

public class Notices : PanelComponent
{
	protected override void OnEnabled()
	{
		base.OnEnabled();
	}

	public static Notices Current => Game.ActiveScene.Get<Notices>();

	private void UpdateBottomPadding()
	{
		float s = Panel.ScaleFromScreen;

		var music = Scene.GetAllComponents<VehicleMusicPanel>().FirstOrDefault();
		float bottomPaddingCssPx;

		if ( music.IsValid() && music.IsMusicPanelVisible )
		{
			float floorCssPx = music.MusicPanelTop - 40f * s;
			bottomPaddingCssPx = Screen.Size.y * s - floorCssPx;
		}
		else
		{
			float speedTopY;
			var player = Player.FindLocalPlayer();
			if ( player is not null && player.LastSpeedHudLayoutValid )
			{
				speedTopY = HudPainterExtensions.GetSpeedMainPanelTopScreenY(
					player.LastSpeedHudBottomRightAnchor,
					player.LastSpeedHudThrottle,
					player.LastSpeedHudBrake,
					player.LastSpeedHudGearRpmGap );
			}
			else
			{
				float jobRowBottomY = HudPainterExtensions.GetDefaultJobRowBottomScreenY();
				float anchorY = HudPainterExtensions.GetRightHudColumnAnchorYForJobBottomAligned( jobRowBottomY, null, null );
				var bottomRight = new Vector2( Screen.Size.x - HudPainterExtensions.RightHudPanelRightInsetUnits * Hud.Scale, anchorY );
				speedTopY = HudPainterExtensions.GetSpeedMainPanelTopScreenY( bottomRight, null, null );
			}

			bottomPaddingCssPx = ( Screen.Size.y - speedTopY + 40f ) * s;
		}

		Panel.Style.PaddingBottom = Length.Pixels( bottomPaddingCssPx );
	}

	public Hints HintsInstance { get; } = new Hints();

	public static void AddNotice( string text, float seconds = 5 )
	{
		var current = Current;
		if ( current == null || current.Panel == null ) return;

		var notice = new NoticePanel();

		notice.AddChild( new Label() { Text = text, Classes = "text", IsRich = true } );
		notice.TimeUntilDie = seconds;

		current.Panel.AddChild( notice );
	}

	public static void AddNotice( string icon, Color iconColor, string text, float seconds = 5 )
	{
		var current = Current;
		if ( current == null || current.Panel == null ) return;

		var notice = new NoticePanel();

		var iconPanel = new Label() { Text = icon, Classes = "icon" };
		iconPanel.Style.FontColor = iconColor;

		notice.AddChild( iconPanel );
		notice.AddChild( new Label() { Text = text, Classes = "text", IsRich = true } );
		notice.TimeUntilDie = seconds;

		current.Panel.AddChild( notice );
	}

	public static void AddNotice( Texture iconTexture, string text, float seconds = 5 )
	{
		var current = Current;
		if ( current == null || current.Panel == null ) return;

		var notice = new NoticePanel();

		var iconPanel = new Image { Texture = iconTexture, Classes = "notice-icon-image" };
		notice.AddChild( iconPanel );
		notice.AddChild( new Label() { Text = text, Classes = "text", IsRich = true } );
		notice.TimeUntilDie = seconds;

		current.Panel.AddChild( notice );
	}

	protected override void OnUpdate()
	{
		if ( !Application.IsDedicatedServer )
			HintsInstance.TickSchedule();

		SetClass( "hide", TuneshopTuneSession.IsActive );

		UpdateBottomPadding();

		var innerBox = Panel.Box.RectInner;
		float y = 0;
		float gap = 5;
		foreach ( var p in Panel.Children.OfType<NoticePanel>().Reverse() )
		{
			var size = p.Box.RectOuter;

			var w = p.Box.RectOuter.Width;
			var h = p.Box.RectOuter.Height + gap;

			p.UpdatePosition( new Vector2( innerBox.Right - w, innerBox.Height - y - h ) );

			if ( !p.IsDead )
			{
				y += h;
			}
		}
	}
}
