using Sandbox;
using Sandbox.UI;
using System;
using System.Linq;

namespace Sandbox.UI
{
	[Title( "Minimap" )]
	[Category( "UI" )]
	[Icon( "map" )]
	public sealed class Minimap : Component
	{
		[Property] public float CameraHeight { get; set; } = 20000f;
		[Property] public float DefaultZoom { get; set; } = 6000f;
		[Property] public float MinZoom { get; set; } = 1000f;
		[Property] public float MaxZoom { get; set; } = 200000f;
		[Property] public float ZoomStep { get; set; } = 10000f;

		public Texture MapTexture { get; private set; }
		private CameraComponent _mapCamera;
		private GameObject _cameraObject;
		private float _currentZoom;

		protected override void OnStart()
		{
			_currentZoom = DefaultZoom;
			InitCamera();
		}

		private void InitCamera()
		{
			var localPlayer = Player.FindLocalPlayer();
			if ( !localPlayer.IsValid() ) return;

			// Create a child object for the camera
			_cameraObject = new GameObject( true, "Minimap Camera" );
			_cameraObject.Flags = GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_cameraObject.Parent = localPlayer.GameObject;
			_cameraObject.LocalPosition = Vector3.Up * CameraHeight;
			_cameraObject.LocalRotation = Rotation.FromPitch( 90 ); // Look straight down

			// Setup the camera component
			_mapCamera = _cameraObject.AddComponent<CameraComponent>();
			_mapCamera.Orthographic = true;
			_mapCamera.OrthographicHeight = _currentZoom;
			_mapCamera.ZNear = 10f;
			_mapCamera.ZFar = CameraHeight + 20000f;
			_mapCamera.EnablePostProcessing = false; // Keep it lightweight
			_mapCamera.BackgroundColor = Color.Black;
			_mapCamera.ClearFlags = ClearFlags.All;
			_mapCamera.RenderExcludeTags.Add( "ui" );
			_mapCamera.RenderExcludeTags.Add( "hud" );

			// Create the render texture
			if ( MapTexture == null )
			{
				MapTexture = Texture.CreateRenderTarget()
					.WithSize( 512, 512 )
					.WithInitialColor( Color.Black )
					.Create();
			}

			_mapCamera.RenderTarget = MapTexture;
		}

		protected override void OnUpdate()
		{
			if ( !_mapCamera.IsValid() )
			{
				InitCamera();
				return;
			}

			// Update zoom
			_mapCamera.OrthographicHeight = MathX.Lerp( _mapCamera.OrthographicHeight, _currentZoom, Time.Delta * 10f );

			// Keep camera rotation fixed to North (0) if you want a static map,
			// or let it follow player rotation if you want the map to rotate.
			// The user wants: "карта должна поворачиваться вместе с игроком"
			// Since the camera is a child of the player, it will rotate automatically.
			// But if we want the player arrow to always point UP in UI, 
			// the camera should follow player's Yaw.
			
			var player = Player.FindLocalPlayer();
			if ( player.IsValid() )
			{
				// Ensure height stays consistent even if player crouches etc. (though child bone might move)
				_cameraObject.LocalPosition = Vector3.Up * CameraHeight;
			}
		}

		public void ZoomIn()
		{
			_currentZoom = Math.Clamp( _currentZoom - ZoomStep, MinZoom, MaxZoom );
		}

		public void ZoomOut()
		{
			_currentZoom = Math.Clamp( _currentZoom + ZoomStep, MinZoom, MaxZoom );
		}

		protected override void OnDestroy()
		{
			_cameraObject?.Destroy();
			MapTexture?.Dispose();
		}
	}
}
