using Sandbox;
using VeloxNeo.Vehicles.Kamaz;

namespace VeloxNeo.Driving;

public sealed partial class VeloxNeoCar : Component.IDamageable
{
	private const float DefaultVehicleHealth = 400f;
	private const float KamazVehicleHealth = 1600f;

	static void SyncDeathGibMaterialOverridesFromSource( ModelRenderer liveSource, GameObject gibRoot, bool isKamaz = false )
	{
		if ( liveSource is null || !liveSource.IsValid() || gibRoot is null || !gibRoot.IsValid() )
			return;
		var liveModel = liveSource.Model;
		if ( liveModel is null )
			return;

		gibRoot.RunEvent(
			delegate ( ModelRenderer dst )
			{
				if ( !dst.IsValid() || dst.Model != liveModel )
					return;
				var slotCount = liveModel.Materials.Count();
				for ( var i = 0; i < slotCount; i++ )
				{
					var ov = liveSource.Materials.GetOverride( i );
					if ( ov is null && !isKamaz )
						continue;

					var sourceMat = ov ?? liveModel.Materials[i];
					var copy = sourceMat.CreateCopy();
					if ( isKamaz && KamazTune.IsBodyCosmeticMaterial( liveModel.Materials[i] ) )
					{
						copy.Set( "g_vColorTint", new Vector4( 0.1f, 0.1f, 0.1f, 1f ) );
						copy.Set( "g_flRoughnessScaleFactor", 2.0f );
						copy.Set( "g_flMetalness", 0.0f );
					}
					dst.Materials.SetOverride( i, copy );
				}
			},
			FindMode.EverythingInSelfAndDescendants );
	}
	[Sync( SyncFlags.FromHost )] public GameObject LastAttacker { get; private set; }
	[Property, Sync( SyncFlags.FromHost )] public float Health { get; set; } = DefaultVehicleHealth;
	[Sync( SyncFlags.FromHost )] public bool IsOnFire { get; set; }

	private bool IsKamazBort => string.Equals( VehicleCloudId.Resolve( GameObject ), KamazTune.VehicleId, System.StringComparison.OrdinalIgnoreCase );
	private float MaxVehicleHealth => IsKamazBort ? KamazVehicleHealth : DefaultVehicleHealth;

	private void ApplySpawnHealth()
	{
		if ( IsProxy )
			return;

		Health = MaxVehicleHealth;
	}

	public void RestoreFullHealth()
	{
		if ( IsProxy )
			return;

		Health = MaxVehicleHealth;
		IsOnFire = false;
	}

	public void OnDamage( in DamageInfo damage )
	{
		if ( damage.Tags.Has( "impact" ) )
			damage.Damage *= 0.1f;


		LastAttacker = damage.Attacker;
		if ( IsProxy || Health <= 0f )
			return;

		Health -= damage.Damage;

		if ( !IsOnFire && ShouldDamageIgnite( in damage ) )
		{
			Ignite();
		}

		if ( Health <= 0f )
		{

			Kill();
			Health = 0f;
		}
	}

	private bool ShouldDamageIgnite( in DamageInfo damage )
	{
		return Health < 90;
	}

	public void Kill()
	{
		OnBreak();
		GameObject.Destroy();
	}

	public void Ignite()
	{
		if ( IsProxy || IsOnFire )
		{
			return;
		}

		IsOnFire = true;
		var prefabFile = GameObject.GetPrefab( "/prefabs/engine/ignite.prefab" );


		GameObject gameObject = prefabFile.Clone( new CloneConfig
		{
			Parent = GameObject,
			Transform = global::Transform.Zero,
			StartEnabled = true
		} );

		if ( gameObject.IsValid() )
		{
			gameObject.RunEvent( delegate ( ParticleModelEmitter x )
			{
				x.Target = BodyRenderer.GameObject;
			} );

			if ( Network.Active )
			{
				gameObject.Network.Refresh( gameObject );
			}
		}
	}


	public void CreateExplosion()
	{

		var radius = 256f;
		var damage = 80f;
		var force = 1f;


		var prefabFile = GameObject.GetPrefab( "/prefabs/engine/explosion_med.prefab" );

		GameObject gameObject = prefabFile.Clone( new CloneConfig
		{
			Transform = WorldTransform.WithScale( 1f ),
			StartEnabled = false
		} );
		if ( gameObject.IsValid() )
		{
			gameObject.RunEvent( delegate ( RadiusDamage x )
			{
				x.Radius = radius;
				x.PhysicsForceScale = force;
				x.DamageAmount = damage;
				x.Attacker = LastAttacker;
			}, FindMode.EverythingInSelfAndDescendants );
			gameObject.Enabled = true;
			gameObject.NetworkSpawn( enabled: true, null );
		}
	}
	private void OnBreak()
	{
		NetworkCreateGibs();
		CreateExplosion();
	}


	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	private void NetworkCreateGibs()
	{
		CreateGibs();
	}

	public void CreateGibs()
	{

		if ( Network.IsProxy || Application.IsDedicatedServer )
			return;

		Rigidbody rigidbody = Controller.Body;

		foreach ( var item in Controller.Wheels )
		{
			var renderer = item.Components.Get<ModelRenderer>( FindMode.EnabledInSelfAndDescendants );
			GameObject gameObject2 = new( enabled: false, item.GameObject.Name + " (gib)" )
			{
				WorldPosition = renderer.WorldPosition,
				WorldRotation = renderer.WorldRotation,
				WorldScale = renderer.WorldScale
			};
			Gib gib2 = gameObject2.Components.Create<Gib>( startEnabled: false );
			gib2.FadeTime = 5;
			gib2.Model = renderer.Model;
			gib2.Enabled = true;

			if ( !IsProxy )
				gameObject2.NetworkSpawn( enabled: true, null );

			gameObject2.Enabled = true;
			var isKamazWheel = renderer.IsValid() && renderer.Model is not null
				&& Enumerable.Range( 0, renderer.Model.Materials.Count() ).Any( i => KamazTune.IsBodyCosmeticMaterial( renderer.Model.Materials[i] ) );
			SyncDeathGibMaterialOverridesFromSource( renderer, gameObject2, isKamazWheel );
			gib2.Tint = new Color( 0.1f, 0.1f, 0.1f, 1 );
			Rigidbody rigidbody3 = gameObject2.Components.Get<Rigidbody>( includeDisabled: true );
			if ( rigidbody3 != null && rigidbody != null )
			{
				Vector3 velocity = rigidbody.Velocity + rigidbody.WorldRotation.Up * rigidbody3.Mass + renderer.WorldRotation.Right * rigidbody.Mass;
				velocity *= 0.5f;
				rigidbody3.Velocity = velocity;
				rigidbody3.AngularVelocity = rigidbody.AngularVelocity;
			}
		}

		GameObject gameObject = new( enabled: false, GameObject.Name + " (gib)" )
		{
			WorldPosition = BodyRenderer.WorldPosition,
			WorldRotation = BodyRenderer.WorldRotation,
			WorldScale = BodyRenderer.WorldScale
		};

		Gib gib = gameObject.Components.Create<Gib>( startEnabled: false );
		gib.FadeTime = 5;
		gib.Model = BodyRenderer.Model;
		gib.Enabled = true;

		if ( !IsProxy )
			gameObject.NetworkSpawn( enabled: true, null );

		gameObject.Enabled = true;
		var isKamazBody = BodyRenderer.IsValid() && BodyRenderer.Model is not null
			&& Enumerable.Range( 0, BodyRenderer.Model.Materials.Count() ).Any( i => KamazTune.IsBodyCosmeticMaterial( BodyRenderer.Model.Materials[i] ) );
		SyncDeathGibMaterialOverridesFromSource( BodyRenderer, gameObject, isKamazBody );
			gib.Tint = new Color( 0.1f, 0.1f, 0.1f, 1 );
		Rigidbody rigidbody2 = gameObject.Components.Get<Rigidbody>( includeDisabled: true );
		if ( rigidbody2 != null && rigidbody != null )
		{
			Vector3 velocity = rigidbody.Velocity + rigidbody.WorldRotation.Up * rigidbody.Mass * 0.5f;
			velocity *= 0.5f;
			rigidbody2.Velocity = velocity;
			rigidbody2.AngularVelocity = rigidbody.AngularVelocity;
		}

	}
}
