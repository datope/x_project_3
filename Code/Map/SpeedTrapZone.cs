using Sandbox;
using Sandbox.Audio;
using Sandbox.UI;
using VeloxNeo;

/// <summary>
/// Триггер замера скорости: при проезде локального игрока показывает <see cref="SpeedTrapHud" />.
/// Работает через физический trigger collider.
/// </summary>
[Title( "Speed trap zone" )]
[Category( "Map" )]
[Icon( "speed" )]
public sealed class SpeedTrapZone : Component, Component.ITriggerListener
{
	[Property, Group( "Trigger" )] public float MinSecondsBetweenHits { get; set; } = 0.75f;

	/// <summary> Machine-readable id used for cloud PB key (e.g. "trap_1"). </summary>
	[Property, Group( "Trigger" )] public string SpeedTrapId { get; set; } = "trap_1";

	/// <summary> Human-readable label shown in the HUD header (e.g. "Speed Trap #1"). </summary>
	[Property, Group( "Display" )] public string TrapDisplayName { get; set; } = "Speed Trap #1";

	/// <summary> Proximity radius (metres) for leaderboard hint. </summary>
	[Property, Group( "Leaderboard" )] public float LeaderboardProximityMeters { get; set; } = 15f;

	private ModelCollider _collider;
	private float _lastFireTime = -1e9f;

	protected override void OnStart()
	{
		_collider = Components.Get<ModelCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<ModelCollider>();

		// Keep as trigger so vehicles pass through the gate visually.
		_collider.IsTrigger = true;
	}

	/// <summary> True when the local player is within <see cref="LeaderboardProximityMeters"/> of this zone. </summary>
	public bool IsLocalPlayerNearby()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return false;

		var pl = Player.FindLocalPlayer();
		if ( pl?.Controller is not { IsValid: true } pc )
			return false;

		var distInch = (pc.WorldPosition - WorldPosition).Length;
		return MathX.InchToMeter( distInch ) <= LeaderboardProximityMeters;
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( !Game.IsPlaying )
			return;

		var localCh = VeloxNeoDriveTuneHud.ResolveChassisFromLocalDriver();
		if ( localCh is not { IsValid: true } )
			return;

		var vehicleRoot = other.GameObject?.Root;
		if ( !vehicleRoot.IsValid() || vehicleRoot != localCh.GameObject.Root )
			return;

		var t = (float)Time.Now;
		if ( t - _lastFireTime < MinSecondsBetweenHits )
			return;

		FireTrap( localCh );
	}

	private void FireTrap( VeloxNeoChassis localCh )
	{
		_lastFireTime = (float)Time.Now;
		var kmh = localCh.TotalSpeed.InchToMeter() * 3.6f;

		if ( !Application.IsDedicatedServer )
		{
			Sound.Play( "sounds/map/speedtrap.sound" );
		}

		var pl = Player.FindLocalPlayer();
		var pd = pl?.PlayerData;
		var localSteamId = (pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId ))
			? pd.SteamId
			: 0L;

		float? prevBest = null;
		if ( localSteamId != 0L
		     && PlayerStatsHttp.LastSnapshot.TryGetValue( localSteamId, out var snap )
		     && snap?.SpeedtrapRecords is { } rmap
		     && rmap.TryGetValue( SpeedTrapId, out var prevKmh ) )
		{
			prevBest = prevKmh;
		}

		var isNewPb = !prevBest.HasValue || kmh > prevBest.Value + 0.0001f;

		SpeedTrapHud.Show( new SpeedTrapHud.ShowArgs
		{
			SpeedKmh     = kmh,
			IsNewPb      = isNewPb,
			PrevBestKmh  = prevBest,
			TrapId       = SpeedTrapId,
			TrapLabel    = TrapDisplayName,
			LocalSteamId = localSteamId
		} );

		if ( isNewPb && localSteamId != 0L && !string.IsNullOrWhiteSpace( SpeedTrapId ) )
			_ = PlayerVehicleCloudSync.PushSpeedtrapRecordAsync( localSteamId, SpeedTrapId, kmh );
	}
}
