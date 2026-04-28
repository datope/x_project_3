using System;
using System.Collections.Generic;
using Sandbox;
using VeloxNeo.Driving;

/// <summary> Локальное состояние UI гонки для пассажира (синхронизируется с клиента водителя по RPC). </summary>
public static class RaceUiMirror
{
	public enum Kind
	{
		None,
		TimeTrial1,
		TimeTrial2,
		TimeTrial3,
		Drag
	}

	public static GameObject MirroredVehicleRoot { get; private set; }
	public static long DriverSteamIdForRecords { get; private set; }
	public static Kind ActiveKind { get; private set; }

	public static bool PassengerCountdownActive { get; private set; }
	public static RaceStartCountdown.CountdownMode PassengerCountdownMode { get; private set; }
	public static float PassengerCountdownStartTime { get; private set; }

	public static bool PassengerRunActive { get; private set; }
	public static float PassengerRunStartTime { get; private set; }
	public static int ProgressCompleted { get; private set; }
	public static List<float> SectorOrSplitTimes { get; } = new();
	public static DragDistance DragDistanceValue { get; private set; } = DragDistance.OneQuarter;

	public static bool IsMirroring => ActiveKind != Kind.None;

	public static float PassengerCountdownElapsed =>
		PassengerCountdownActive ? (float)Time.Now - PassengerCountdownStartTime : 0f;

	public static float PassengerRunElapsed =>
		PassengerRunActive ? (float)Time.Now - PassengerRunStartTime : 0f;

	public static string PassengerCountdownText
	{
		get
		{
			if ( !PassengerCountdownActive )
				return "";
			var e = PassengerCountdownElapsed;
			if ( e < StartCountdownData.TwoAt )
				return "3";
			if ( e < StartCountdownData.OneAt )
				return "2";
			if ( e < StartCountdownData.GoAt )
				return "1";
			return "GO";
		}
	}

	public static float PassengerCountdownStepProgress
	{
		get
		{
			if ( !PassengerCountdownActive )
				return 0f;
			var e = PassengerCountdownElapsed;
			var stepStart = e < StartCountdownData.TwoAt
				? StartCountdownData.ThreeAt
				: (e < StartCountdownData.OneAt
					? StartCountdownData.TwoAt
					: (e < StartCountdownData.GoAt ? StartCountdownData.OneAt : StartCountdownData.GoAt));
			return Math.Clamp( (e - stepStart) / Math.Max( 0.001f, StartCountdownData.FadeSeconds ), 0f, 1f );
		}
	}

	public static void ApplyCountdownBegin( GameObject vehicleRoot, RaceStartCountdown.CountdownMode mode, long driverSteamId )
	{
		Clear();
		if ( vehicleRoot is not { IsValid: true } )
			return;
		MirroredVehicleRoot = vehicleRoot;
		DriverSteamIdForRecords = driverSteamId;
		PassengerCountdownMode = mode;
		PassengerCountdownActive = true;
		PassengerCountdownStartTime = (float)Time.Now;
		ActiveKind = mode switch
		{
			RaceStartCountdown.CountdownMode.Drag => Kind.Drag,
			RaceStartCountdown.CountdownMode.TimeTrial1 => Kind.TimeTrial1,
			RaceStartCountdown.CountdownMode.TimeTrial2 => Kind.TimeTrial2,
			RaceStartCountdown.CountdownMode.TimeTrial3 => Kind.TimeTrial3,
			_ => Kind.None
		};
	}

	public static void ApplyRunStarted( GameObject vehicleRoot, Kind kind, DragDistance dragDistance )
	{
		if ( vehicleRoot is not { IsValid: true } || MirroredVehicleRoot != vehicleRoot )
			return;
		PassengerCountdownActive = false;
		PassengerCountdownMode = RaceStartCountdown.CountdownMode.None;
		ActiveKind = kind;
		DragDistanceValue = dragDistance;
		PassengerRunActive = true;
		PassengerRunStartTime = (float)Time.Now;
		ProgressCompleted = 0;
		SectorOrSplitTimes.Clear();
	}

	public static void ApplyTimeTrialSplit( GameObject vehicleRoot, int checkpoint1Based, float elapsedFromStart, string trialId )
	{
		if ( vehicleRoot is not { IsValid: true } || MirroredVehicleRoot != vehicleRoot )
			return;
		while ( SectorOrSplitTimes.Count < checkpoint1Based )
			SectorOrSplitTimes.Add( 0f );
		if ( checkpoint1Based > 0 )
			SectorOrSplitTimes[checkpoint1Based - 1] = elapsedFromStart;
		ProgressCompleted = checkpoint1Based;
	}

	public static void ApplyDragSplit( GameObject vehicleRoot, int gate1Based, float elapsedFromStart, DragDistance distance )
	{
		if ( vehicleRoot is not { IsValid: true } || MirroredVehicleRoot != vehicleRoot )
			return;
		DragDistanceValue = distance;
		while ( SectorOrSplitTimes.Count < gate1Based )
			SectorOrSplitTimes.Add( 0f );
		if ( gate1Based > 0 )
			SectorOrSplitTimes[gate1Based - 1] = elapsedFromStart;
		ProgressCompleted = gate1Based;
	}

	public static void Clear()
	{
		MirroredVehicleRoot = null;
		DriverSteamIdForRecords = 0L;
		ActiveKind = Kind.None;
		PassengerCountdownActive = false;
		PassengerCountdownMode = RaceStartCountdown.CountdownMode.None;
		PassengerRunActive = false;
		ProgressCompleted = 0;
		SectorOrSplitTimes.Clear();
		DragDistanceValue = DragDistance.OneQuarter;
	}

	public static long GetRecordSteamIdForUi()
	{
		if ( IsMirroring && DriverSteamIdForRecords != 0L && SteamIdRules.IsUsableSteam64Id( DriverSteamIdForRecords ) )
			return DriverSteamIdForRecords;
		var pl = Player.FindLocalPlayer();
		var pd = pl?.PlayerData;
		return pd is { IsValid: true } && SteamIdRules.IsUsableSteam64Id( pd.SteamId )
			? pd.SteamId
			: 0L;
	}
}
