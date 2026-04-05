using System.Collections.Concurrent;
using VeloX;

namespace Sandbox;

public sealed class ExhaustComponent : Component
{
	[Property] public VeloXBase Controller { get; private set; }
	[Property] public Color Color { get; private set; } = Color.Gray;
	[Property] public bool UseBackfire { get; private set; }
	[Property] public SoundEvent BackFireEvent { get; private set; } = ResourceLibrary.Get<SoundEvent>( "sounds/back_fire_pops/back_fire.sound" );

	private IEnumerable<ParticleEffect> Effects;
	private ConcurrentDictionary<Particle, float> particleMap = [];
	private bool _wasRedlining = false;
	private TimeUntil _lastBackfireTime;
	private const float BACKFIRE_COOLDOWN = 0.2f; // Минимальная задержка между выстрелами

	protected override void OnStart()
	{
		Effects = Components.GetAll<ParticleEffect>( FindMode.EverythingInDescendants );
		foreach ( var item in Effects )
		{
			item.OnParticleCreated += OnParticleCreated;
			item.OnParticleDestroyed += OnParticleDestroyed;
			item.OnStep += OnStep;
		}
	}

	private void OnParticleDestroyed( Particle particle )
	{
		particleMap.TryRemove( particle, out _ );
	}

	private void OnParticleCreated( Particle particle )
	{
		particleMap.TryAdd( particle, Controller.Engine.RPMPercent + Controller.TotalSpeed / 1000 );
	}

	private void OnStep( Particle particle, float lifeDelta )
	{
		if ( particleMap.TryGetValue( particle, out float power ) )
		{
			power = 0.5f + power * 1.5f;
			particle.Alpha = MathX.Lerp( (1 - power), 0, lifeDelta );
		}
	}

	protected override void OnFixedUpdate()
	{
		var engine = Controller.Engine;
		var rpm = engine.RPMPercent;
		var power = 0.5f + (rpm < 0.5f ? rpm * 2 : rpm) * 1.5f;
		bool shouldBackfire = false;

		if ( UseBackfire || Controller.Engine.RPMMult > 1 )
		{
			var isRedlining = Controller.Engine.RPMMult > 1.2f ? rpm > 0.9f : rpm > 0.8f;
			var isHighThrottle = Controller.Throttle > 0.8f;
			var isShifting = Controller.Transmission.IsShifting;
			var isDecelerating = Controller.Throttle < 0.1f && rpm > 0.7f;


			// 1. Сброс газа на высоких оборотах (самый частый случай выстрелов)
			if ( isDecelerating && rpm > 0.7f && _lastBackfireTime )
			{
				shouldBackfire = Game.Random.Float( 0, 1 ) > 0.7f; // 30% шанс на выстрел при сбросе
			}

			// 2. Переключение передач на высоких оборотах
			if ( isShifting && rpm > 0.8f && _lastBackfireTime )
			{
				shouldBackfire = Game.Random.Float( 0, 1 ) > 0.5f; // 50% шанс при переключении
			}

			// 3. Выход из красной зоны (срабатывание ограничителя)
			if ( _wasRedlining && !isRedlining && _lastBackfireTime )
			{
				shouldBackfire = true;
			}

			if ( isRedlining && isHighThrottle && !_wasRedlining && _lastBackfireTime )
			{
				shouldBackfire = Game.Random.Float( 0, 1 ) > 0.8f;
			}

			if ( shouldBackfire )
			{
				shouldBackfire = Controller.EngineIgnition && Controller.Transmission.Gear < 5;
			}

			if ( shouldBackfire )
			{
				var handle = Sound.Play( BackFireEvent );
				handle.Position = WorldPosition;
				handle.Volume = Game.Random.Float( 0.8f, 1.2f );
				handle.Pitch = Game.Random.Float( 0.9f, 1.1f );
				_lastBackfireTime = Game.Random.Float( BACKFIRE_COOLDOWN * 0.1f, BACKFIRE_COOLDOWN * 1.5f );
			}

			_wasRedlining = isRedlining;
		}

		foreach ( var item in Effects )
		{
			if ( shouldBackfire )
			{

				var prefab = GameObject.GetPrefab( "prefabs/backfire.prefab" );
				prefab?.Clone( new CloneConfig()
				{
					Name = "backfire",
					Parent = item.GameObject,
					Transform = global::Transform.Zero.Add( Vector3.Forward * 5, false ),
					StartEnabled = true,
				} );
			}
			item.Enabled = Controller.EngineIgnition;
			ParticleVector3 vel = Controller.Body.GetVelocityAtPoint( item.WorldPosition ) +
								 item.WorldRotation.Forward * power * Game.Random.Int( 10, 70 );
			item.InitialVelocity = vel;
			item.Tint = Color;
		}
	}
}
