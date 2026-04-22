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

	[Property, Group( "Trigger" )] public string SpeedTrapId { get; set; } = "trap_1";

	private ModelCollider _collider;
	private float _lastFireTime = -1e9f;

	protected override void OnStart()
	{
		_collider = Components.Get<ModelCollider>( FindMode.EverythingInSelf );
		if ( !_collider.IsValid() )
			_collider = Components.Create<ModelCollider>();

		_collider.IsTrigger = true;
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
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
		SpeedTrapHud.Show( kmh );

		TryPushSpeedtrapPbIfImproved( kmh );
	}

	private void TryPushSpeedtrapPbIfImproved( float speedKmh )
	{
		var pl = Player.FindLocalPlayer();
		if ( pl?.PlayerData is not { IsValid: true } pd )
			return;

		if ( !SteamIdRules.IsUsableSteam64Id( pd.SteamId ) )
			return;

		if ( string.IsNullOrWhiteSpace( SpeedTrapId ) )
			return;

		float? prevBest = null;
		if ( PlayerStatsHttp.LastSnapshot.TryGetValue( pd.SteamId, out var row )
		     && row?.SpeedtrapRecords is { } rmap
		     && rmap.TryGetValue( SpeedTrapId, out var prevKmh ) )
		{
			prevBest = prevKmh;
		}

		if ( prevBest.HasValue && speedKmh <= prevBest.Value + 0.0001f )
			return;

		_ = PlayerVehicleCloudSync.PushSpeedtrapRecordAsync( pd.SteamId, SpeedTrapId, speedKmh );
	}
}
