using Lada2108;
using Sandbox;

namespace SimDrive;


public partial class DriveWheel
{
	// ConVars зарегистрированы на Lada2108Wheel (один глобальный набор имён).
	private static float MaxSkid => Lada2108Wheel.MaxSkid;
	private static float MinSlide => Lada2108Wheel.MinSlide;

	static DriveWheel()
	{
		SkidClearRegistry.ClearExtraSkidQueues += ClearSkidQueue;
	}

	private static void ClearSkidQueue()
	{
		while ( SkidMarks.Count > 1 )
			SkidMarks.Dequeue()?.DestroyGameObject();
	}


	private static readonly Queue<LineRenderer> SkidMarks = [];

	private LineRenderer _skidMark;

	private void ResetSkid()
	{
		_skidMark?.Invoke( 15, _skidMark.DestroyGameObject );
		_skidMark = null;
	}

	private void CreateSkid()
	{
		GameObject go = new()
		{
			WorldPosition = ContactPosition + Vehicle.WorldRotation.Down * (Radius.MeterToInch() - 1f),
			WorldRotation = Rotation.LookAt( hitSidewaysDirection )
		};
		_skidMark = go.AddComponent<LineRenderer>();
		_skidMark.Face = SceneLineObject.FaceMode.Normal;
		_skidMark.Points = [go];
		_skidMark.Color = Color.Black.WithAlpha( 0.5f );
		_skidMark.Opaque = false;
		_skidMark.CastShadows = false;
		_skidMark.Width = Width.MeterToInch() / 2;
		_skidMark.AutoCalculateNormals = false;
		_skidMark.SplineInterpolation = 1;
		go.Flags = go.Flags.WithFlag( GameObjectFlags.Hidden, true );
		go.Flags = go.Flags.WithFlag( GameObjectFlags.NotNetworked, true );
		SkidMarks.Enqueue( _skidMark );
	}

	protected void UpdateSkid()
	{

		while ( SkidMarks.Count > MaxSkid )
		{
			SkidMarks.Dequeue()?.DestroyGameObject();
		}

		if ( !IsOnGround )
		{
			ResetSkid();
			return;
		}

		var slideAmount = NormalizedSlip;

		if ( slideAmount < MinSlide * 2 )
		{
			ResetSkid();
			return;
		}

		if ( !_skidMark.IsValid() )
		{
			CreateSkid();
		}
		GameObject go = new()
		{
			Parent = _skidMark.GameObject,
			WorldPosition = ContactPosition + Vehicle.WorldRotation.Down * (Radius.MeterToInch() - 1f),
			WorldRotation = Rotation.LookAt( ContactNormal.RotateAround( Vector3.Zero, Rotation.FromRoll( 90 ) ) )
		};
		go.Flags = go.Flags.WithFlag( GameObjectFlags.Hidden, true );
		go.Flags = go.Flags.WithFlag( GameObjectFlags.NotNetworked, true );
		_skidMark.Points.Add( go );
	}
}
