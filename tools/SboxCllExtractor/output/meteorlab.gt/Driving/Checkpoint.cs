namespace Sandbox.Driving;

/// <summary>
/// Компонент чекпоинта на трассе. Игрок должен проехать через него для прогресса в гонке/дрифте.
/// </summary>
[Icon( "flag" )]
[Title( "Checkpoint" )]
public sealed class Checkpoint : Component, Component.ITriggerListener
{
	[Property, ReadOnly]
	[Description( "Номер чекпоинта в последовательности (вычисляется автоматически)" )]
	public int CheckpointNumber { get; private set; } = 0;

	[Property]
	[Description( "Трасса, к которой относится этот чекпоинт" )]
	public RaceTrack Track { get; set; }

	[Property]
	[Description( "Радиус триггера для проезда через чекпоинт" )]
	public float TriggerRadius { get; set; } = 200f;

	protected override void OnStart()
	{
		base.OnStart();

		// Создаем триггер, если его нет
		var trigger = Components.Get<SphereCollider>();
		if ( trigger == null )
		{
			trigger = Components.Create<SphereCollider>();
			trigger.IsTrigger = true;
			trigger.Static = true;
		}

		if ( trigger is SphereCollider sphere )
		{
			sphere.Radius = TriggerRadius;
		}

		// Автоматически находим трассу, если не назначена
		if ( Track == null )
		{
			Track = GameObject.Parent?.Components.Get<RaceTrack>();
			if ( Track == null )
			{
				Track = Scene.GetAllComponents<RaceTrack>().FirstOrDefault();
			}
		}

		// Номер будет установлен автоматически трассой
	}

	/// <summary>
	/// Устанавливает номер чекпоинта (вызывается из RaceTrack)
	/// </summary>
	internal void SetCheckpointNumber( int number )
	{
		CheckpointNumber = number;
	}

	void ITriggerListener.OnTriggerEnter( GameObject other )
	{
		if ( other.IsProxy )
			return;

		var vehicle = other.Components.Get<Car>();
		if ( vehicle == null || vehicle.Driver == null )
			return;

		var player = vehicle.Driver.Components.Get<Player>();
		if ( player == null || !player.IsLocalPlayer )
			return;

		Track?.OnCheckpointPassed( this, player );
	}

	private static Model PointModel = Model.Load( "models/generic/point.vmdl" );
	protected override void DrawGizmos()
	{
		if ( !Gizmo.IsSelected && !Gizmo.IsHovered )
			return;


		Gizmo.Transform = WorldTransform.WithScale( TriggerRadius / 32 ).Add( Vector3.Down * TriggerRadius, true );
		Gizmo.Draw.Model( PointModel );
	}

	protected override void OnPreRender()
	{

		if ( Track.IsValid() && Track.IsActive && Track.CurrentCheckpoint == CheckpointNumber )
		{
			Gizmo.Transform = WorldTransform.WithScale( TriggerRadius / 32 + Vector3.Up * (Scene.Camera.WorldPosition.DistanceSquared( WorldPosition ) / 1000000) ).Add( Vector3.Down * TriggerRadius, true );
			Gizmo.Draw.Model( PointModel );
			if ( CheckpointNumber >= Track.Checkpoints.Count - 1 )
				return;
			var next = Track.Checkpoints[CheckpointNumber + 1];
			if ( next.IsValid() )
			{
				var dir = (next.WorldPosition - WorldPosition).Normal;
				var startpos = -dir * 16;
				var endpos = dir * 16;
				Gizmo.Transform = WorldTransform.WithScale( TriggerRadius / 32 ).Add( Vector3.Up * TriggerRadius, true );
				Gizmo.Draw.Color = Color.Red.WithAlphaMultiplied( 0.4f );
				Gizmo.Draw.Arrow( startpos, endpos, 32 );
			}
			else
			{


				Gizmo.Draw.Color = Color.Red;
				Gizmo.Draw.Sprite( Vector3.Up * TriggerRadius / 3, TriggerRadius, "textures/stickers/random/50.vtex" );
			}
		}
	}
}

