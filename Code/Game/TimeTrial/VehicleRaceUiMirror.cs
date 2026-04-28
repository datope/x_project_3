using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using VeloxNeo.Driving;

/// <summary> Транслирует состояние таймтриала/драга с клиента водителя пассажирам этой же машины. </summary>
[Title( "Vehicle race UI mirror" )]
[Category( "Network" )]
[Icon( "cast" )]
public sealed class VehicleRaceUiMirror : Component
{
	private static VehicleRaceUiMirror EnsureOn( VeloxNeoVehicle vehicle )
	{
		if ( vehicle is not { IsValid: true } )
			return null;
		if ( vehicle.Components.TryGet<VehicleRaceUiMirror>( out var existing ) && existing.IsValid() )
			return existing;
		return vehicle.Components.Create<VehicleRaceUiMirror>();
	}

	public static void BroadcastCountdownBegin( VeloxNeoVehicle vehicle, RaceStartCountdown.CountdownMode mode )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		_ = VeloxNeoRaceRecords.TryGetDriverSteamId( vehicle, out var sid );
		EnsureOn( vehicle )?.RpcMirrorCountdownBegin( mode, sid );
	}

	public static void BroadcastRunStarted( VeloxNeoVehicle vehicle, RaceUiMirror.Kind kind, DragDistance dragDistance = DragDistance.OneQuarter )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorRunStarted( (int)kind, (int)dragDistance );
	}

	public static void BroadcastTimeTrialSplit( VeloxNeoVehicle vehicle, int checkpoint1Based, float elapsedFromStart, string trialId )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorTimeTrialSplit( checkpoint1Based, elapsedFromStart, trialId ?? "" );
	}

	public static void BroadcastTimeTrialFinished( VeloxNeoVehicle vehicle, float totalSeconds, string trialId )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorTimeTrialFinished( totalSeconds, trialId ?? "" );
	}

	public static void BroadcastDragSplit( VeloxNeoVehicle vehicle, int gate1Based, float elapsedFromStart, DragDistance distance )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorDragSplit( gate1Based, elapsedFromStart, (int)distance );
	}

	public static void BroadcastDragFinished( VeloxNeoVehicle vehicle, float totalSeconds, DragDistance distance )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorDragFinished( totalSeconds, (int)distance );
	}

	public static void BroadcastRaceClear( VeloxNeoVehicle vehicle )
	{
		if ( vehicle is not { IsValid: true } )
			return;
		if ( !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( vehicle ) )
			return;
		EnsureOn( vehicle )?.RpcMirrorRaceClear();
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor || !Game.IsPlaying )
			return;

		if ( !RaceUiMirror.IsMirroring || !RaceUiMirror.MirroredVehicleRoot.IsValid() )
			return;

		if ( GameObject.Root != RaceUiMirror.MirroredVehicleRoot )
			return;

		if ( !VeloxNeoRaceRecords.TryGetLocalOccupiedVeloxVehicle( out var occ )
		     || occ.GameObject.Root != GameObject.Root
		     || VeloxNeoRaceRecords.IsLocalPlayerDriverOf( occ ) )
		{
			RaceUiMirror.Clear();
			TimeTrialHud.NotifyMirroredRaceCancelled();
			DragHud.NotifyMirroredRaceCancelled();
			return;
		}

		if ( RaceUiMirror.PassengerCountdownActive )
		{
			TimeTrialHud.NotifyStateChanged();
			DragHud.NotifyStateChanged();
		}
	}

	private bool ShouldApplyPassengerMirror()
	{
		if ( !Game.IsPlaying )
			return false;
		if ( !VeloxNeoRaceRecords.TryGetLocalOccupiedVeloxVehicle( out var occ ) || !occ.IsValid() )
			return false;
		if ( occ.GameObject.Root != GameObject.Root )
			return false;
		return !VeloxNeoRaceRecords.IsLocalPlayerDriverOf( occ );
	}

	[Rpc.Broadcast]
	private void RpcMirrorCountdownBegin( RaceStartCountdown.CountdownMode mode, long driverSteamId )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		RaceUiMirror.ApplyCountdownBegin( GameObject.Root, mode, driverSteamId );
		TimeTrialHud.NotifyStateChanged();
		DragHud.NotifyStateChanged();
	}

	[Rpc.Broadcast]
	private void RpcMirrorRunStarted( int kindInt, int dragDistanceInt )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		var kind = (RaceUiMirror.Kind)kindInt;
		var dist = (DragDistance)dragDistanceInt;
		RaceUiMirror.ApplyRunStarted( GameObject.Root, kind, dist );
		TimeTrialHud.NotifyStateChanged();
		DragHud.NotifyStateChanged();
	}

	[Rpc.Broadcast]
	private void RpcMirrorTimeTrialSplit( int checkpoint1Based, float elapsedFromStart, string trialId )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		RaceUiMirror.ApplyTimeTrialSplit( GameObject.Root, checkpoint1Based, elapsedFromStart, trialId );
		TimeTrialHud.NotifySplit( checkpoint1Based, elapsedFromStart, trialId );
	}

	[Rpc.Broadcast]
	private void RpcMirrorTimeTrialFinished( float totalSeconds, string trialId )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		var list = new List<float>( RaceUiMirror.SectorOrSplitTimes );
		TimeTrialHud.NotifyFinished( totalSeconds, list, trialId );
		RaceUiMirror.Clear();
	}

	[Rpc.Broadcast]
	private void RpcMirrorDragSplit( int gate1Based, float elapsedFromStart, int dragDistanceInt )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		var dist = (DragDistance)dragDistanceInt;
		RaceUiMirror.ApplyDragSplit( GameObject.Root, gate1Based, elapsedFromStart, dist );
		DragHud.NotifySplit( gate1Based, elapsedFromStart, dist );
	}

	[Rpc.Broadcast]
	private void RpcMirrorDragFinished( float totalSeconds, int dragDistanceInt )
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		var dist = (DragDistance)dragDistanceInt;
		var list = new List<float>( RaceUiMirror.SectorOrSplitTimes );
		DragHud.NotifyFinished( totalSeconds, list, dist );
		RaceUiMirror.Clear();
	}

	[Rpc.Broadcast]
	private void RpcMirrorRaceClear()
	{
		if ( !ShouldApplyPassengerMirror() )
			return;
		RaceUiMirror.Clear();
		TimeTrialHud.NotifyMirroredRaceCancelled();
		DragHud.NotifyMirroredRaceCancelled();
	}
}
