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
		/// <summary> 0 = камера крутится с видом (карта «как навигатор»), 1 = север сверху, крутится только стрелка. </summary>
		[ConVar( "mmapfix", Help = "0 = rotating map (camera yaw), 1 = north-up map + rotating arrow" )]
		public static int MmapFix { get; set; } = 1;

		/// <summary> Must match render-target size so ortho frustum aspect does not follow main <see cref="Screen" /> resolution. </summary>
		private const int RenderTargetSize = 512;

		[Property] public float CameraHeight { get; set; } = 12000f;
		[Property] public float DefaultZoom { get; set; } = 10000f;
		[Property] public float MinZoom { get; set; } = 1000f;
		[Property] public float MaxZoom { get; set; } = 75000f;
		[Property] public float ZoomStep { get; set; } = 2500f;
		[Property] public float MapYawLerpSpeed { get; set; } = 12f;

		public float CurrentZoom => _currentZoom;
		/// <summary> Used when <see cref="MmapFix"/> is 0 — camera yaw (deg), HUD grid rotation. </summary>
		public float SmoothedMapYaw => _smoothedMapYaw;

		public Texture MapTexture { get; private set; }
		public CameraComponent MapCamera { get; private set; }
		private GameObject _cameraObject;
		private float _currentZoom;
		private float _smoothedMapYaw;
		private float _timeSinceRender;
		private const float RenderInterval = 0.05f; // 20fps

		protected override void OnStart()
		{
			_currentZoom = DefaultZoom;
			InitCamera();
		}

		private void InitCamera()
		{
			var localPlayer = Player.FindLocalPlayer();
			if ( !localPlayer.IsValid() ) return;

			_cameraObject = new GameObject( true, "Minimap Camera" );
			_cameraObject.Flags = GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_smoothedMapYaw = GetTargetMapYaw( localPlayer );
			_cameraObject.WorldPosition = localPlayer.GameObject.WorldPosition + Vector3.Up * CameraHeight;
			_cameraObject.WorldRotation = MmapFix == 0
				? Rotation.From( new Angles( 90, _smoothedMapYaw, 0 ) )
				: Rotation.FromPitch( 90 );

			// Setup the camera component
			MapCamera = _cameraObject.AddComponent<CameraComponent>();
			MapCamera.Orthographic = true;
			MapCamera.OrthographicHeight = _currentZoom;
			MapCamera.ZNear = 10f;
			MapCamera.ZFar = CameraHeight + 5000f;
			MapCamera.EnablePostProcessing = false; // Keep it lightweight
			MapCamera.BackgroundColor = Color.Black;
			MapCamera.ClearFlags = ClearFlags.All;
			MapCamera.RenderExcludeTags.Add( "ui" );
			MapCamera.RenderExcludeTags.Add( "hud" );
			MapCamera.RenderExcludeTags.Add( "car" );
			MapCamera.RenderExcludeTags.Add( "player" );
			MapCamera.RenderExcludeTags.Add( "firstperson" );
			MapCamera.RenderExcludeTags.Add( "thirdperson" );
			MapCamera.RenderExcludeTags.Add( "mapobject" );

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

		private static float GetTargetMapYaw( Player player )
		{
			if ( !player.Controller.IsValid() )
				return player.EyeTransform.Rotation.Yaw();

			var chair = player.Scene.GetAll<BaseChair>()
				.FirstOrDefault( x => x.IsOccupied && x.GetOccupant() == player.Controller );
			if ( chair.IsValid() )
				return chair.GameObject.WorldRotation.Yaw();

			return player.EyeTransform.Rotation.Yaw();
		}

		protected override void OnUpdate()
		{
			if ( !MapCamera.IsValid() )
			{
				InitCamera();
				return;
			}

			var player = Player.FindLocalPlayer();
			if ( !player.IsValid() )
				return;

			_cameraObject.WorldPosition = player.GameObject.WorldPosition + Vector3.Up * CameraHeight;

			if ( MmapFix == 0 )
			{
				var targetYaw = GetTargetMapYaw( player );
				_smoothedMapYaw = MathX.LerpDegrees( _smoothedMapYaw, targetYaw, Math.Clamp( Time.Delta * MapYawLerpSpeed, 0f, 1f ) );
				_cameraObject.WorldRotation = Rotation.From( new Angles( 90, _smoothedMapYaw, 0 ) );
			}
			else
				_cameraObject.WorldRotation = Rotation.FromPitch( 90 );

			_timeSinceRender += Time.Delta;
			var shouldRender = _timeSinceRender >= RenderInterval;
			MapCamera.Enabled = shouldRender;
			if ( shouldRender )
			{
				MapCamera.OrthographicHeight = _currentZoom;
				_timeSinceRender = 0f;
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
