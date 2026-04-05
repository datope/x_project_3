using Sandbox;
using Sandbox.UI;
using System;

namespace Sandbox.Driving;

/// <summary>
/// Триггер для запуска гонки. Игрок проезжает через него на машине, чтобы начать гонку.
/// </summary>
[Icon( "play_arrow" )]
[Title( "Race Start Trigger" )]
public sealed class RaceStartTrigger : Component, Component.ITriggerListener, ITeleportListener
{
	[Property]
	[Description( "Трасса, которую нужно запустить" )]
	public RaceTrack Track { get; set; }

	[Property]
	[Description( "Автоматически запускать гонку при въезде" )]
	public bool AutoStart { get; set; } = false;

	private bool isWorking = false;
	private RaceModalRequest request;
	private Player countdownPlayer;
	private Car countdownVehicle;

	protected override void OnStart()
	{
		base.OnStart();

		// Создаем триггер, если его нет
		var trigger = Components.Get<SphereCollider>();
		if ( trigger == null )
		{
			trigger = Components.Create<SphereCollider>();
			trigger.IsTrigger = true;
		}


		// Автоматически находим трассу, если не назначена
		if ( Track == null )
		{
			Track = GameObject.Parent?.Components.Get<RaceTrack>( FindMode.InParent );
			if ( Track == null )
			{
				Track = Scene.GetAllComponents<RaceTrack>().FirstOrDefault();
			}
		}
	}

	void ITriggerListener.OnTriggerEnter( GameObject other )
	{
		if ( other.IsProxy )
			return;

		if ( isWorking )
			return;
		if ( !RaceModalRequest.CanRequest )
			return;

		var vehicle = other.Components.Get<Car>();

		if ( vehicle == null || vehicle.Driver == null || vehicle.Tags.Has( "in_race" ) )
			return;
		var player = vehicle.Driver.Components.Get<Player>();
		if ( player == null || !player.IsLocalPlayer )
			return;

		if ( Track == null || Track.IsActive )
			return;

		if ( request.IsValid() )
			return;
		string reason = "";
		bool canTeleport = true;
		IRaceListener.Post( x =>
		{
			if ( canTeleport )
				canTeleport = x.CanRace( Track, ref reason );
		} );

		if ( !canTeleport )
			return;

		// Останавливаем машину
		if ( vehicle.Components.TryGet<Rigidbody>( out var body ) )
		{
			foreach ( var wheel in vehicle.Controller.Wheels )
			{
				wheel.BrakeTorque = 100000;
			}
		}

		// Вычисляем награду
		ulong reward = Track.BaseReward;
		if ( Track.Mode == RaceTrack.RaceMode.TimeTrial )
		{
			if ( Track.BestTime == TimeSpan.Zero )
				reward += Track.RecordBonus;
			if ( Track.TargetTime > 0f && Track.TimeBonus > 0 )
				reward += Track.TimeBonus;
		}
		else if ( Track.Mode == RaceTrack.RaceMode.DriftRace )
		{
			reward += (ulong)(5000 * Track.DriftPointsMultiplier);
		}

		string rewardText = $"Reward: ${reward}";
		request = RaceModalRequest.Create( $"{Track.TrackName} {(Track.Mode == RaceTrack.RaceMode.TimeTrial ? "Time Trial" : "Drift")}",
			$"{rewardText}", Track,
			( yes ) =>
			{
				if ( !yes ) return;
				isWorking = true;
				StartRaceWithCountdown( player, vehicle );
			} );
	}

	void ITriggerListener.OnTriggerExit( GameObject other )
	{
		if ( isWorking )
			return;
		if ( other.IsProxy )
			return;
		if ( !request.IsValid() )
			return;

		request?.Destroy();
	}
	void ITeleportListener.OnPreTeleport( Package package )
	{
		if ( isWorking && countdownPlayer != null && countdownVehicle != null )
			CancelCountdown();
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();

		// Проверяем состояние во время отсчета
		if ( isWorking && countdownPlayer != null && countdownVehicle != null )
		{
			// Если игрок вышел из машины или сменил машину - отменяем отсчет
			if ( !countdownPlayer.IsValid() ||
				 !countdownPlayer.IsInAnyVehicle ||
				 countdownPlayer.CurrentVehicle != countdownVehicle ||
				 !countdownVehicle.IsValid() ||
				 countdownVehicle.Driver != countdownPlayer.Controller )
			{
				CancelCountdown();
			}
		}
	}

	private void StartRaceWithCountdown( Player player, Car vehicle )
	{
		request?.Destroy();

		if ( Track == null || !player.IsValid() || !vehicle.IsValid() )
		{
			isWorking = false;
			return;
		}

		// Сохраняем ссылки для проверки во время отсчета
		countdownPlayer = player;
		countdownVehicle = vehicle;

		// Получаем стартовую позицию
		Transform startTransform = Track.Checkpoints[0].WorldTransform;

		// Телепортируем машину
		if ( vehicle.Components.TryGet( out Rigidbody body ) )
		{
			body.MotionEnabled = false;
			body.WorldTransform = startTransform.Add( Vector3.Down * vehicle.Bounds.Mins, true ).WithScale( 1 );
			body.Transform.ClearInterpolation();
			body.ClearForces();
			body.Velocity = 0;
			body.AngularVelocity = 0;

		}

		// Показываем отсчет с проверкой валидности
		CountdownUI.ShowCountdown( 3, () =>
		{
			if ( Track != null && countdownPlayer != null && countdownPlayer.IsValid() &&
				 countdownVehicle != null && countdownVehicle.IsValid() &&
				 countdownPlayer.CurrentVehicle == countdownVehicle &&
				 countdownVehicle.Driver == countdownPlayer.Controller )
			{
				// Включаем движение
				if ( body != null && body.IsValid() )
				{
					body.MotionEnabled = true;
				}

				// Запускаем гонку
				Track.StartRace( countdownPlayer );
			}
			else
			{
				// Если что-то не так - освобождаем машину
				if ( body != null && body.IsValid() )
				{
					body.MotionEnabled = true;
				}
			}

			isWorking = false;
			countdownPlayer = null;
			countdownVehicle = null;
		}, () =>
		{
			// Функция проверки валидности
			return countdownPlayer != null && countdownPlayer.IsValid() &&
				   countdownVehicle != null && countdownVehicle.IsValid() &&
				   countdownPlayer.IsInAnyVehicle &&
				   countdownPlayer.CurrentVehicle == countdownVehicle &&
				   countdownVehicle.Driver == countdownPlayer.Controller &&
				   Track != null && !Track.IsActive;
		} );
	}

	private void CancelCountdown()
	{
		CountdownUI.CancelCountdown();

		// Освобождаем машину если она заблокирована
		if ( countdownVehicle != null && countdownVehicle.IsValid() )
		{
			if ( countdownVehicle.Components.TryGet<Rigidbody>( out var body ) )
			{
				body.MotionEnabled = true;
			}
		}

		isWorking = false;
		countdownPlayer = null;
		countdownVehicle = null;
	}
}

