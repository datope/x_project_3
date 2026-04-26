using System;
using Sandbox;
using Sandbox.UI;
using VeloxNeo;
using VeloxNeo.Driving;

/// <summary> Shared countdown before a time trial or drag: sound, full-screen UI tick, car held in place (driver can rev). </summary>
public static class RaceStartCountdown
{
	public enum CountdownMode
	{
		None,
		Drag,
		TimeTrial1,
		TimeTrial2,
		TimeTrial3
	}

	private static bool _active;
	private static float _startTime;
	private static CountdownMode _mode;
	private static Action _onGo;
	private static GameObject _lockedRoot;
	private static Vector3 _lockedPos;
	private static Rotation _lockedRot;

	public static bool IsActive => _active;
	public static CountdownMode Mode => _mode;

	public static float Elapsed => _active ? (float)Time.Now - _startTime : 0f;

	public static string CountdownText
	{
		get
		{
			if ( !_active )
				return "";
			var e = Elapsed;
			if ( e < StartCountdownData.TwoAt )
				return "3";
			if ( e < StartCountdownData.OneAt )
				return "2";
			if ( e < StartCountdownData.GoAt )
				return "1";
			return "GO";
		}
	}

	public static float CountdownStepProgress
	{
		get
		{
			if ( !_active )
				return 0f;
			var e = Elapsed;
			var stepStart = e < StartCountdownData.TwoAt
				? StartCountdownData.ThreeAt
				: (e < StartCountdownData.OneAt
					? StartCountdownData.TwoAt
					: (e < StartCountdownData.GoAt ? StartCountdownData.OneAt : StartCountdownData.GoAt));
			return Math.Clamp( (e - stepStart) / Math.Max( 0.001f, StartCountdownData.FadeSeconds ), 0f, 1f );
		}
	}

	public static bool TryBegin( Scene scene, VeloxNeoVehicle vehicle, CountdownMode mode, Action onGo )
	{
		if ( _active || mode == CountdownMode.None || onGo is null )
			return false;
		if ( vehicle is not { IsValid: true } )
			return false;

		if ( scene is { IsValid: true } )
		{
			var startId = GetStartMarkerId( mode );
			if ( !string.IsNullOrEmpty( startId ) )
				TimeTrialStartMarker.TrySnapVehicleToStartCenter( scene, startId, vehicle );
		}

		_active = true;
		_mode = mode;
		_startTime = (float)Time.Now;
		_onGo = onGo;
		LockVehicle( vehicle );
		PlayCountdownSound();
		return true;
	}

	private static string? GetStartMarkerId( CountdownMode mode ) =>
		mode switch
		{
			CountdownMode.Drag => DragData.DragId,
			CountdownMode.TimeTrial1 => TimeTrial1Data.TrialId,
			CountdownMode.TimeTrial2 => TimeTrial2Data.TrialId,
			CountdownMode.TimeTrial3 => TimeTrial3Data.TrialId,
			_ => null
		};

	public static void Cancel()
	{
		if ( !_active )
			return;
		_active = false;
		_mode = CountdownMode.None;
		_onGo = null;
		_lockedRoot = null;
	}

	/// <summary> Call from map runners each <c>OnUpdate</c>. Safe to call multiple times per frame: after GO, countdown is inactive. </summary>
	public static void Tick()
	{
		if ( !_active )
			return;

		ApplyVehicleLock();

		DragHud.NotifyStateChanged();
		TimeTrialHud.NotifyStateChanged();

		if ( Elapsed < StartCountdownData.ReleaseAt )
			return;

		var cb = _onGo;
		_active = false;
		_onGo = null;
		_mode = CountdownMode.None;
		_lockedRoot = null;
		cb?.Invoke();
	}

	public static void ApplyVehicleLock()
	{
		if ( !_active || !_lockedRoot.IsValid() )
			return;

		_lockedRoot.WorldPosition = _lockedPos;
		_lockedRoot.WorldRotation = _lockedRot;

		var chassis = _lockedRoot.Components.Get<VeloxNeoChassis>( FindMode.EverythingInSelfAndDescendants );
		if ( chassis is not { IsValid: true } || !chassis.Body.IsValid() )
			return;

		chassis.Body.Velocity = Vector3.Zero;
		chassis.Body.AngularVelocity = Vector3.Zero;
	}

	private static void LockVehicle( VeloxNeoVehicle vehicle )
	{
		_lockedRoot = vehicle.GameObject.Root;
		if ( !_lockedRoot.IsValid() )
			return;
		_lockedPos = _lockedRoot.WorldPosition;
		_lockedRot = _lockedRoot.WorldRotation;
		ApplyVehicleLock();
	}

	private static void PlayCountdownSound()
	{
		if ( Application.IsDedicatedServer )
			return;
		Sound.Play( StartCountdownData.SoundPath );
	}
}
