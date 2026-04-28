using Sandbox.UI;

[Icon( "🎈" )]
[ClassName( "balloon" )]
[Group( "Building" )]
public class Balloon : ToolMode
{
	[Property, ResourceSelect( Extension = "bdef", AllowPackages = true ), Title( "Balloon" )]
	public string Definition { get; set; } = "entities/balloon/basic.bdef";

	[Range( 0, 500 )]
	[Property, Sync]
	public float Length { get; set; } = 50.0f;

	[Range( -10, 10 )]
	[Property, Sync]
	public float Force { get; set; } = 1.0f;

	[Property, Sync]
	public bool Rigid { get; set; } = false;

	[Property, Sync]
	public Color Tint { get; set; } = Color.White;

	public override void OnControl()
	{
		base.OnControl();

		var select = TraceSelect();
		if ( !select.IsValid() ) return;

		var pos = select.WorldTransform();
		var placementTx = new Transform( pos.Position );

		var thrusterDef = ResourceLibrary.Get<BalloonDefinition>( Definition );
		if ( thrusterDef == null ) return;

		if ( Input.Pressed( "attack1" ) )
		{
			Spawn( select, thrusterDef.Prefab, placementTx, true, Force, Length, Rigid, Tint );
			ShootEffects( select );
		}
		else if ( Input.Pressed( "attack2" ) )
		{
			Spawn( select, thrusterDef.Prefab, placementTx, false, Force, Length, Rigid, Tint );
			ShootEffects( select );
		}

		DebugOverlay.GameObject( thrusterDef.Prefab.GetScene(), transform: placementTx, castShadows: true, color: Tint.WithAlpha( 0.9f ) );
	}

	[Rpc.Host]
	public void Spawn( SelectionPoint point, PrefabFile thrusterPrefab, Transform tx, bool withRope, float force, float length, bool rigid, Color tint )
	{
		if ( !CanToolgunSelect( point.GameObject, Rpc.Caller ) ) return;
		if ( !Ownable.CanSpawnMore( Rpc.Caller, Scene ) )
		{
			Ownable.SendSpawnLimitWarning( Rpc.Caller );
			return;
		}

		var go = thrusterPrefab.GetScene().Clone( global::Transform.Zero, startEnabled: false );
		go.Tags.Add( "removable" );
		go.WorldTransform = rigid && withRope ? tx.WithPosition( tx.Position + Vector3.Up * length ) : tx;

		foreach ( var c in go.GetComponentsInChildren<Prop>( true ) )
		{
			c.Tint = tint;
			c.Health = 1;
		}

		if ( withRope )
		{
			var anchor = new GameObject( false, "anchor" );
			anchor.Parent = point.GameObject;
			anchor.LocalTransform = point.LocalTransform;

			var joint = go.AddComponent<SpringJoint>();
			joint.Body = anchor;
			joint.MinLength = rigid ? length : 0;
			joint.MaxLength = length;
			joint.RestLength = length;
			joint.Frequency = 0;
			joint.Damping = 0;
			joint.EnableCollision = true;

			var cleanup = go.AddComponent<ConstraintCleanup>();
			cleanup.Attachment = anchor;

			const float ropeWidth = 0.4f;
			var splineInterpolation = 0;
			if ( !rigid )
			{
				var vertletRope = go.AddComponent<VerletRope>();
				vertletRope.Attachment = anchor;

				const int maxSegmentCount = 48;
				int segmentCount = Math.Min( maxSegmentCount, MathX.CeilToInt( length / 16.0f ) );

				vertletRope.SegmentCount = segmentCount;
				vertletRope.Radius = ropeWidth;
				splineInterpolation = segmentCount > maxSegmentCount ? 8 : 4;
			}

			var lineRenderer = go.AddComponent<LineRenderer>();
			lineRenderer.Points = [go, anchor];
			lineRenderer.Width = ropeWidth;
			lineRenderer.Color = Color.White;
			lineRenderer.Lighting = true;
			lineRenderer.CastShadows = true;
			lineRenderer.SplineInterpolation = splineInterpolation;
			lineRenderer.Texturing = lineRenderer.Texturing with { Material = Material.Load( "materials/default/rope01.vmat" ), WorldSpace = true, UnitsPerTexture = 32 };
			lineRenderer.Face = SceneLineObject.FaceMode.Cylinder;

			anchor.NetworkSpawn( true, Rpc.Caller );
			Ownable.Set( anchor, Rpc.Caller );
		}

		go.NetworkSpawn( true, Rpc.Caller );
		Ownable.Set( go, Rpc.Caller );

		foreach ( var c in go.GetComponentsInChildren<Rigidbody>( true ) )
		{
			c.GravityScale = force;
		}

		go.Network.Refresh();

		var prop = go.GetComponent<Prop>();
		if ( prop.IsValid() )
		{
			Player lastAttacker = null;

			prop.OnPropTakeDamage += ( damage ) =>
			{
				lastAttacker = damage.Attacker?.GetComponent<Player>();
			};

			prop.OnPropBreak += () =>
			{
				if ( lastAttacker.IsValid() )
				{
					var connection = lastAttacker.Network?.Owner;
					if ( connection is not null )
					{
						using ( Rpc.FilterInclude( connection ) )
						{
							IncrementBalloonStat();
						}
					}
				}
			};
		}

		var undo = Player.Undo.Create();
		undo.Name = "Balloon";
		undo.Add( go );
	}

	[Rpc.Broadcast]
	private static void IncrementBalloonStat()
	{
		Sandbox.Services.Stats.Increment( "balloons_burst", 1 );
	}
}
