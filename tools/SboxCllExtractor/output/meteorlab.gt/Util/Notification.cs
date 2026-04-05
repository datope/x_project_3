namespace Sandbox;

public enum NotificationType
{
	Info,
	Success,
	Warning,
	Error
}

public sealed class Notification
{

	public static string GetIcon( NotificationType type )
	{
		string icon =
		type switch
		{
			NotificationType.Info => "info_outline",
			NotificationType.Success => "check_circle_outline",
			NotificationType.Warning => "warning_amber",
			NotificationType.Error => "error_outline",
			_ => "info_outline",
		};

		return icon;
	}

	public static IReadOnlyList<Notification> All => NotificationsPanel.All;
	public string Title { get; set; }
	public string Description { get; set; }
	public TimeUntil LifeTime { get; set; }
	public NotificationType Type { get; set; } = NotificationType.Info;

	public Notification( string title, string description, NotificationType type, float lifeTime )
	{
		Title = title;
		Description = description;
		Type = type;
		LifeTime = lifeTime;
		NotificationsPanel.Push( this );
	}

	public static void Push( string title, string description = "", NotificationType type = NotificationType.Success, float lifeTime = 5 ) => _ = new Notification( title, description, type, lifeTime );
	public static void Sound( string title, string description = "", NotificationType type = NotificationType.Success, float lifeTime = 5 )
	{
		_ = new Notification( title, description, type, lifeTime );
		Sandbox.Sound.Play( "sounds/ui/notification.sound" );
	}

	[Rpc.Broadcast]
	public static void Broadcast( string title, string description = "", NotificationType type = NotificationType.Success, float lifeTime = 5 ) => Push( title, description, type, lifeTime );

	[Rpc.Broadcast]
	public static void BroadcastSound( string title, string description = "", NotificationType type = NotificationType.Success, float lifeTime = 5 ) => Sound( title, description, type, lifeTime );
}
