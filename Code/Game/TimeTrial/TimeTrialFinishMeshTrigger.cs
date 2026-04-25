using Sandbox;
using VeloxNeo;
using VeloxNeo.Driving;

/// <summary>
/// Локальный триггер финиша: <see cref="ModelCollider"/> по той же сетке, что и <see cref="TimeTrialCheckpointMarker"/>
/// (как <see cref="SpeedTrapZone"/>), без ручного радиуса 10 m / 420.
/// </summary>
[Title( "Time trial finish mesh trigger" )]
[Category( "Map" )]
[Icon( "sports_score" )]
public sealed class TimeTrialFinishMeshTrigger : Component, Component.ITriggerListener
{
	private float _lastEnterTime = -1e9f;
	private const float MinSecondsBetweenFires = 0.2f;

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return;

		if ( !TimeTrial1Session.IsActive && !TimeTrial2Session.IsActive && !TimeTrial3Session.IsActive )
			return;

		var root = other.GameObject?.Root;
		if ( !root.IsValid() )
			return;

		var chassis = root.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is not { IsValid: true } )
			return;

		if ( !TimeTrial1Session.TryGetLocalVehicle( out var localV ) || !localV.IsValid() )
			return;

		if ( chassis.GameObject.Root != localV.GameObject.Root )
			return;

		var t = (float)Time.Now;
		if ( t - _lastEnterTime < MinSecondsBetweenFires )
			return;
		_lastEnterTime = t;

		var scene = GameObject?.Scene;
		if ( scene is not { IsValid: true } )
			return;

		if ( TimeTrial1Session.IsActive )
			TimeTrial1Session.OnFinishLineMeshTrigger( scene, t );
		else if ( TimeTrial2Session.IsActive )
			TimeTrial2Session.OnFinishLineMeshTrigger( scene, t );
		else if ( TimeTrial3Session.IsActive )
			TimeTrial3Session.OnFinishLineMeshTrigger( scene, t );
	}
}
