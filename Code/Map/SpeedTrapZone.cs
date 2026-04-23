using Sandbox;
using VeloxNeo;
using Sandbox.UI;

/// <summary>
/// Триггер замера скорости: при проезде локального игрока показывает <see cref="SpeedTrapHud" />.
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

	[Property, Group( "Audio" )]
	public SoundEvent CrossSound { get; set; } = new( "sounds/map/speedtrap.sound" );

	private ModelCollider _collider;
	private float _lastFireTime = -1e9f;

	protected override void OnStart()
	{
		_collider = Components.Get<ModelCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<ModelCollider>();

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

	void ITriggerListener.OnTriggerEnter( Collider other )	{
		if ( !Game.IsPlaying )
			return;

		var t = (float)Time.Now;
		if ( t - _lastFireTime < MinSecondsBetweenHits )
			return;

		var localCh = VeloxNeoDriveTuneHud.ResolveChassisFromLocalDriver();
		if ( localCh is not { IsValid: true } )
			return;

		var vehicleRoot = other.GameObject?.Root;
		if ( !vehicleRoot.IsValid() || localCh.GameObject.Root != vehicleRoot )
			return;

		_lastFireTime = t;
		var kmh = localCh.TotalSpeed.InchToMeter() * 3.6f;

		if ( !Application.IsDedicatedServer )
		{
			var snd = GameObject.PlaySound( CrossSound );
			if ( snd.IsValid() )
				snd.SpacialBlend = 0f;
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
