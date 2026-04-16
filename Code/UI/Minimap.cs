using Sandbox;
using Sandbox.UI;
using System;

namespace Sandbox.UI
{
	[Title( "Minimap" )]
	[Category( "UI" )]
	[Icon( "map" )]
	public sealed class Minimap : Component
	{
		/// <summary> Must match render-target size so ortho frustum aspect does not follow main <see cref="Screen" /> resolution. </summary>
		private const int RenderTargetSize = 512;

		[Property] public float CameraHeight { get; set; } = 20000f;
		[Property] public float DefaultZoom { get; set; } = 6000f;
		[Property] public float MinZoom { get; set; } = 1000f;
		[Property] public float MaxZoom { get; set; } = 200000f;
		[Property] public float ZoomStep { get; set; } = 10000f;

		public float CurrentZoom => _currentZoom;

		public Texture MapTexture { get; private set; }
		public CameraComponent MapCamera { get; private set; }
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

			// Not parented to player: world rotation stays fixed (no roll from vehicle flips).
			_cameraObject = new GameObject( true, "Minimap Camera" );
			_cameraObject.Flags = GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_cameraObject.WorldPosition = localPlayer.GameObject.WorldPosition + Vector3.Up * CameraHeight;
			_cameraObject.WorldRotation = Rotation.FromPitch( 90 );

			// Setup the camera component
			MapCamera = _cameraObject.AddComponent<CameraComponent>();
			MapCamera.Orthographic = true;
			MapCamera.OrthographicHeight = _currentZoom;
			MapCamera.ZNear = 10f;
			MapCamera.ZFar = CameraHeight + 20000f;
			MapCamera.EnablePostProcessing = false; // Keep it lightweight
			MapCamera.BackgroundColor = Color.Black;
			MapCamera.ClearFlags = ClearFlags.All;
			MapCamera.RenderExcludeTags.Add( "ui" );
			MapCamera.RenderExcludeTags.Add( "hud" );

			// Create the render texture
			if ( MapTexture == null )
			{
				MapTexture = Texture.CreateRenderTarget()
					.WithSize( RenderTargetSize, RenderTargetSize )
					.WithInitialColor( Color.Black )
					.Create();
			}

			MapCamera.RenderTarget = MapTexture;
			// Lock projection aspect to RT (square). Otherwise engine may use main viewport size and minimap "zoom"/warp changes with display resolution.
			MapCamera.CustomSize = new Vector2( RenderTargetSize, RenderTargetSize );
		}

		protected override void OnUpdate()
		{
			if ( !MapCamera.IsValid() )
			{
				InitCamera();
				return;
			}

			// Update zoom
			MapCamera.OrthographicHeight = MathX.Lerp( MapCamera.OrthographicHeight, _currentZoom, Time.Delta * 10f );

			var player = Player.FindLocalPlayer();
			if ( player.IsValid() )
			{
				_cameraObject.WorldPosition = player.GameObject.WorldPosition + Vector3.Up * CameraHeight;
				_cameraObject.WorldRotation = Rotation.FromPitch( 90 );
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
