using System;
namespace VeloxNeo.Driving;

public partial class VeloxNeoVehicle
{
	[Property, FeatureEnabled( "Light", Icon = "light_mode", Description = "Light controls. Used to toggle headlights, manage reverse lights & brake lights." )]
	public bool HasLight { get; set; } = false;
	[Property, Feature( "Light" )] public List<Light> Frontlights { get; set; }
	[Property] public Material BrakeLightMaterial { get; set; }

	[ClientEditable, Change( nameof( OnHeadlightStateChanged ) ), Property( Title = "Lights" )]
	public LightState CurrentHeadlightState { get; set; } = LightState.Off;
	public LightState LastHeadlightState { get; set; } = LightState.Off;
	[ClientEditable] public BlinkersState Blinkers { get; set; }

	private bool _lastBrakingState = false;


	private IEnumerable<LightController> _lightControllers => Components.GetAll<LightController>( FindMode.EverythingInDescendants );

	public enum LightState
	{
		Off,
		On
	}

	[Flags]
	public enum BlinkersState
	{
		Off = 0 >> 0,
		Left = 1 >> 0,
		Right = 2 >> 0,
		All = Left | Right,
	}

	private void UpdateLights()
	{
		var renderer = BodyRenderer;
		if ( renderer.IsValid() )
		{
			var rev = Controller?.Transmission is not null && Controller.Transmission.IsValid() && Controller.Transmission.Gear < 0;
			renderer.Attributes.Set( "BackLight", rev ? 100.0f : 0.0f );
			var brakes = Controller?.SwappedBrakes ?? 0f;
			renderer.Attributes.Set( "BrakeLight", (float)((CurrentHeadlightState != LightState.Off ? 0.1f : 0.0f) + Math.Sign( brakes ) * 100.0f) );
			renderer.Attributes.Set( "LeftSignal", Blinkers.HasFlag( BlinkersState.Left ) ? 100f : 0f );
			renderer.Attributes.Set( "RightSignal", Blinkers.HasFlag( BlinkersState.Right ) ? 100f : 0f );

			if ( BrakeLightMaterial is not null )
			{
				bool isBraking = Math.Sign( brakes ) > 0 || rev;
				if ( isBraking != _lastBrakingState )
				{
					_lastBrakingState = isBraking;
					renderer.MaterialGroup = isBraking ? "BrakeLights" : "default";
				}
			}
		}

		// РЈРїСЂР°РІР»РµРЅРёРµ РїРµСЂРµРґРЅРёРјРё С„Р°СЂР°РјРё СЃ СѓС‡С‘С‚РѕРј РіРѕС‚РѕРІРЅРѕСЃС‚Рё РІСЃРµС… РєРѕРЅС‚СЂРѕР»Р»РµСЂРѕРІ
		bool wantLightsOn = LastHeadlightState == LightState.On;
		bool allControllersReady = _lightControllers.Count() == 0 || _lightControllers.All( lc => lc.Progress >= 1.0f );
		SetLightsEnabled( wantLightsOn && allControllersReady );
	}
	private void SetLightsEnabled( bool enabled )
	{
		if ( Frontlights == null ) return;

		foreach ( SpotLight light in Frontlights.Cast<SpotLight>() )
		{
			light.Enabled = enabled;
			if ( enabled )
			{
				light.LightColor = Color.White * 5;
				light.LocalRotation = light.LocalRotation.Angles().WithPitch( 15 );
				light.Radius = 2500;
				light.Attenuation = 0.1f;
			}
		}

		if ( BodyRenderer.IsValid() )
		{
			BodyRenderer.Attributes.Set( "Headlight", enabled ? 1000.0f : 0.0f );
			BodyRenderer.Attributes.Set( "Emissive", enabled ? 50.0f : 0.0f );
		}

		foreach ( var lig in _lightControllers )
			foreach ( var item in lig.LightObject.Components.GetAll<Renderer>( FindMode.EnabledInSelfAndDescendants ) )
			{
				item.Attributes.Set( "Headlight", enabled ? 1000.0f : 0.0f );
				item.Attributes.Set( "Emissive", enabled ? 50.0f : 0.0f );
			}

	}

	private void OnHeadlightStateChanged( LightState oldState, LightState newState )
	{
		UpdateHeadlightsState( newState );
	}

	private void UpdateHeadlightsState( LightState state )
	{
		if ( Frontlights == null ) return;
		if ( LastHeadlightState == state ) return;
		LastHeadlightState = state;

		// Р•СЃР»Рё РєРѕРЅС‚СЂРѕР»Р»РµСЂРѕРІ РЅРµС‚, РїСЂРёРјРµРЅСЏРµРј СЃРѕСЃС‚РѕСЏРЅРёРµ РЅРµРјРµРґР»РµРЅРЅРѕ
		if ( _lightControllers == null || _lightControllers.Count() == 0 )
		{
			SetLightsEnabled( state == LightState.On );
		}
	}

	[Rpc.Broadcast]
	public void TagsAdd( string tag )
	{
		Tags.Add( tag );
	}

	[Rpc.Broadcast]
	public void TagsRemove( string tag )
	{
		Tags.Remove( tag );
	}


	public sealed class LightController : Component
	{
		[Property] public GameObject LightObject { get; private set; }
		[Property] private Transform TransformOff { get; set; } = global::Transform.Zero;
		[Property] private Transform TransformOn { get; set; } = global::Transform.Zero;
		[Property] private float Speed { get; set; } = 1;

		private float _time;
		private VeloxNeoVehicle _vehicle;

		public float Progress => _time;

		protected override void OnStart()
		{
			_vehicle = Components.Get<VeloxNeoVehicle>( FindMode.EverythingInSelfAndAncestors );
		}

		protected override void OnFixedUpdate()
		{
			if ( _vehicle.LastHeadlightState == LightState.On )
				_time += Speed * Time.Delta;
			else
				_time -= Speed * Time.Delta;

			_time = _time.Clamp( 0, 1 );

			LightObject.LocalTransform = TransformOff.LerpTo( TransformOn, _time );

		}
	}
}
