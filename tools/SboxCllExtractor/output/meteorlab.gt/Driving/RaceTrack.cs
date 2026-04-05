using Sandbox.Services;
using System;
using System.Text.RegularExpressions;

namespace Sandbox.Driving;

/// <summary>
/// Управляет трассой для гонок на время или дрифт-гонок с чекпоинтами.
/// </summary>
[Icon( "timeline" )]
[Title( "Race Track" )]
public sealed class RaceTrack : Component, ITeleportListener
{
	public enum RaceMode
	{
		TimeTrial,  // Гонка на время
		DriftRace   // Дрифт-гонка с очками
	}

	public string DisplayName => $"{TrackName} {Mode}";
	public string Ident => Regex.Replace( $"{TrackName.ToLower()}_{Mode.ToString().ToLower()}", @"[^a-z0-9_]", "" );
	public string WinIdent => $"{Ident}_win";
	public string FailIdent => $"{Ident}_fail";

	[Property]
	[Description( "Режим гонки" )]
	public RaceMode Mode { get; set; } = RaceMode.TimeTrial;

	[Property]
	[Description( "Список чекпоинтов в порядке прохождения" )]
	public List<Checkpoint> Checkpoints { get; set; } = new();

	[Property]
	[Description( "Название трассы" )]
	public string TrackName { get; set; } = "Unnamed Track";

	[Property]
	[Description( "Базовая награда за завершение гонки (деньги)" )]
	public ulong BaseReward { get; set; } = 1000;

	[Property]
	[Description( "Дополнительная награда за новый рекорд (TimeTrial)" )]
	public ulong RecordBonus { get; set; } = 500;

	[Property]
	[Description( "Множитель награды за очки дрифта (DriftRace, награда = очки * множитель)" )]
	public float DriftPointsMultiplier { get; set; } = 0.1f;

	[Property]
	[Description( "Максимальная награда за время прохождения (TimeTrial, если время < целевое)" )]
	public ulong TimeBonus { get; set; } = 0;

	[Property]
	[Description( "Целевое время для бонуса (секунды, 0 = отключено)" )]
	public float TargetTime { get; set; } = 0f;

	private Player currentPlayer;
	private Car activeVehicle;
	private int currentCheckpointIndex = -1;
	private DateTime raceStartTime;
	private TimeSpan raceTime;
	private bool isRaceActive = false;
	private int totalDriftPoints = 0;
	private ulong lastReward = 0;

	protected override void OnStart()
	{
		base.OnStart();

		// Автоматически собираем чекпоинты, если список пуст
		if ( Checkpoints.Count == 0 )
		{
			Checkpoints = GameObject.Components.GetAll<Checkpoint>( FindMode.EnabledInSelfAndDescendants ).ToList();
		}

		// Назначаем себя всем чекпоинтам
		foreach ( var checkpoint in Checkpoints )
		{
			if ( checkpoint != null )
			{
				checkpoint.Track = this;
			}
		}

		// Автоматически нумеруем чекпоинты на основе дистанции от начала трассы
		AutoNumberCheckpoints();

		var icon = GetComponent<MinimapIcon>();
		if ( icon.IsValid() )
			icon.Name = DisplayName;
	}

	[Button]
	private void SetCheckpointsNames()
	{
		int i = 0;
		Checkpoints.ForEach( cp =>
		{
			cp.SetCheckpointNumber( i++ );
			cp.GameObject.Name = i.ToString();
		} );
	}

	[Button]
	private void FindCheckpoints()
	{
		Checkpoints.Clear();
		GameObject.Children.ForEach( cp =>
		{
			if ( cp.IsValid() )
				if ( cp.Components.TryGet<Checkpoint>( out var check ) )
					Checkpoints.Add( check );
		} );
		SetCheckpointsNames();
	}
	[Button]
	private void Reverse()
	{
		Checkpoints.Reverse();
		SetCheckpointsNames();
	}


	/// <summary>
	/// Автоматически нумерует чекпоинты на основе их дистанции от начала трассы
	/// </summary>
	private void AutoNumberCheckpoints()
	{
		if ( Checkpoints.Count == 0 )
			return;
		int i = 0;
		Checkpoints.ForEach( cp => cp.SetCheckpointNumber( i++ ) );

	}


	void ITeleportListener.OnPreTeleport( Package package )
	{
		if ( activeVehicle != null && activeVehicle.IsValid() )
			FailRace( "Teleportation detected" );
	}
	protected override void OnUpdate()
	{
		if ( !currentPlayer.IsValid() || currentPlayer.IsProxy )
			return;

		if ( isRaceActive )
		{
			raceTime = DateTime.Now - raceStartTime;

			var vehicle = currentPlayer.CurrentVehicle;
			if ( vehicle == null || !vehicle.IsValid() )
			{
				FailRace( "You left the car" );
				return;
			}

			if ( activeVehicle != null && activeVehicle.IsValid() && vehicle != activeVehicle )
			{
				FailRace( "Have you changed your car" );
				return;
			}

			// Проверяем, не вышел ли игрок из машины или не закончилась ли гонка
			if ( !currentPlayer.IsInAnyVehicle || currentCheckpointIndex >= Checkpoints.Count )
			{
				if ( currentCheckpointIndex >= Checkpoints.Count )
				{
					FinishRace();
				}
			}
		}
	}

	public void StartRace( Player player )
	{
		if ( isRaceActive )
			return;

		if ( !player.IsValid() )
			return;

		currentPlayer = player;
		activeVehicle = player.CurrentVehicle;
		activeVehicle.TagsAdd( "in_race" );

		currentCheckpointIndex = 1;
		raceStartTime = DateTime.Now;
		raceTime = TimeSpan.Zero;
		totalDriftPoints = 0;
		isRaceActive = true;
		lastReward = 0;
		IRaceListener.Post( x => x.OnStartRace( this ) );
		RaceManager.StartRace( Ident );

		Log.Info( $"[RaceTrack] {player.Name} Start race '{TrackName}' in {Mode} mode" );
	}

	public void OnCheckpointPassed( Checkpoint checkpoint, Player player )
	{
		if ( player.IsProxy || !isRaceActive || player != currentPlayer )
			return;

		// Проверяем, что это следующий чекпоинт
		int checkpointIdx = Checkpoints.IndexOf( checkpoint );
		if ( checkpointIdx == currentCheckpointIndex )
		{
			currentCheckpointIndex++;
			if ( checkpoint.Components.TryGet<MinimapIcon>( out var icon ) )
				icon?.Destroy();

			if ( currentCheckpointIndex >= Checkpoints.Count )
			{
				FinishRace();
			}
			else
			{
				
				var nch = Checkpoints[currentCheckpointIndex];

				var icon2 = nch.Components.GetOrCreate<MinimapIcon>();
				icon2.Flags = icon2.Flags.WithFlag( ComponentFlags.NotNetworked, true );
				icon2.Name = "Checkpoint";
				icon2.IconPath = "ui/icons/point.png";
				IMinimapElement.Solo = icon2;
			}
		}
	}

	private void FinishRace()
	{
		if ( !isRaceActive )
			return;

		if ( !currentPlayer.IsValid() || !currentPlayer.IsLocalPlayer )
		{
			isRaceActive = false;
			return;
		}

		ulong reward = BaseReward;

		if ( Mode == RaceMode.TimeTrial )
		{
			TimeSpan bestTime = GetBestTime();
			bool isNewRecord = raceTime < bestTime || bestTime == TimeSpan.Zero;

			// Бонус за новый рекорд
			if ( isNewRecord )
			{
				reward += RecordBonus;
			}

			Log.Info( $"[RaceTrack] {currentPlayer.Name} finish race '{TrackName}' with {raceTime.TotalSeconds:F2}s" );
		}
		else if ( Mode == RaceMode.DriftRace )
		{
			// Награда рассчитывается на основе очков дрифта
			reward = BaseReward + (ulong)(totalDriftPoints * DriftPointsMultiplier);
			Log.Info( $"[RaceTrack] {currentPlayer.Name} завершил дрифт-гонку '{TrackName}' с {totalDriftPoints} очками" );
		}

		// Выдаем награду
		if ( reward > 0 )
		{
			RaceManager.FinishRace( Ident, reward );
			lastReward = reward;
		}

		isRaceActive = false;
		IRaceListener.Post( x => x.OnFinishRace( this ) );
		Achievements.Unlock( "finish_race" );
		//if ( NetworkManager.IsDedicated )
		{
			var carName = activeVehicle?.Name ?? "Unknown";

			Stats.SetValue( WinIdent, raceTime.TotalSeconds, new()
			{
				["car"] = carName,
			}
			);
			Stats.SetValue( $"{WinIdent}_{carName.ToAppropriateName()}", raceTime.TotalSeconds, new()
			{
				["car"] = carName,
			} );
			Stats.Flush();
		}
		ResetRace();
	}

	private void ResetRace()
	{
		currentPlayer = null;
		if ( activeVehicle.IsValid() )
		{
			activeVehicle.TagsRemove( "in_race" );
		}
		activeVehicle = null;
		currentCheckpointIndex = -1;
		isRaceActive = false;
		raceTime = TimeSpan.Zero;
		totalDriftPoints = 0;
	}

	public void AddDriftPoints( int points )
	{
		if ( isRaceActive && Mode == RaceMode.DriftRace )
		{
			totalDriftPoints += points;
		}
	}

	public bool IsActive => isRaceActive;
	public int CurrentCheckpoint => currentCheckpointIndex;
	public int TotalCheckpoints => Checkpoints.Count;
	public TimeSpan CurrentTime => isRaceActive ? raceTime : TimeSpan.Zero;
	public TimeSpan BestTime => GetBestTime();
	public int CurrentDriftPoints => totalDriftPoints;
	public ulong LastReward => lastReward;

	private TimeSpan GetBestTime()
	{
		float bestTimeSeconds = (float)Stats.LocalPlayer.Get( WinIdent ).Min;
		return TimeSpan.FromSeconds( bestTimeSeconds );
	}

	private static readonly Model PointModel = Model.Load( "models/generic/point.vmdl" );
	protected override void DrawGizmos()
	{
		if ( !Gizmo.IsSelected )
			return;
		Gizmo.Draw.IgnoreDepth = true;
		if ( Checkpoints.Count < 2 )
			return;
		// Рисуем связи между чекпоинтами
		Vector3 start = Checkpoints[0].WorldTransform.Position;
		for ( int i = 1; i < Checkpoints.Count; i++ )
		{
			if ( !Checkpoints[i].IsValid() )
				continue;
			var check = Checkpoints[i];
			var radius = check.TriggerRadius;
			Vector3 end = check.WorldTransform.Position;
			Gizmo.Transform = global::Transform.Zero;
			Gizmo.Draw.Line( start, end );
			Gizmo.Transform = check.WorldTransform.WithScale( radius / 32 ).Add( Vector3.Down * radius, true );
			Gizmo.Draw.Model( PointModel );
			start = end;
		}

		// Рисуем название трассы
		Gizmo.Draw.Text( TrackName, WorldTransform, size: 32 );
	}

	private void FailRace( string reason )
	{
		if ( !isRaceActive )
			return;

		var playerName = currentPlayer?.Name ?? "Игрок";
		Log.Info( $"[RaceTrack] Race '{TrackName}' failed ({playerName}): {reason}" );
		foreach ( var item in Checkpoints )
		{
			if ( item.Components.TryGet<MinimapIcon>( out var icon ) )
				icon?.Destroy();
		}
		Notification.Push( $"Race Failed", reason, NotificationType.Error );
		RaceManager.FailRace( Ident );
		ResetRace();
		IRaceListener.Post( x => x.OnFailRace() );
		Achievements.Unlock( "fail_race" );
		Stats.Increment( FailIdent, 1 );
	}

	protected override void OnPreRender()
	{
		var dist = Scene.Camera.WorldPosition.DistanceSquared( WorldPosition );
		if ( dist < 2500 * 2500 && dist > 400 * 400 && !isRaceActive )
		{
			//var transform = WorldTransform.Add( Vector3.Up * 120, true ).WithRotation( (Scene.Camera.WorldPosition - WorldPosition).EulerAngles.ToRotation().RotateAroundAxis( Vector3.Forward, 90 ).RotateAroundAxis( WorldRotation.Right, -90 ) );
			//Gizmo.Draw.IgnoreDepth = false;
			//Gizmo.Draw.WorldText( DisplayName, transform, "Poppins", 24 );

			var transform = WorldTransform.Add( Vector3.Up * 60, true ).WithScale( 0.3F );
			transform = transform.WithRotation( Rotation.LookAt( Scene.Camera.WorldRotation.Right ).RotateAroundAxis( Vector3.Forward, 90 ) );
			Gizmo.Draw.IgnoreDepth = false;
			Gizmo.Draw.WorldText( DisplayName, transform, "Poppins", 48 );
		}
	}
}

