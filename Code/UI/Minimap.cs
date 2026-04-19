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

		/// <summary>
		/// Normalized 0–1 on minimap RT. Uses ortho math + <see cref="Transform.PointToLocal"/> — does not depend on
		/// <see cref="CameraComponent.Enabled"/> (unlike <see cref="CameraComponent.PointToScreenNormal"/>, which can go stale when the camera is toggled off for FPS).
		/// </summary>
		public Vector2 WorldToMinimapNormalized( Vector3 worldPos )
		{
			if ( !MapCamera.IsValid() || !_cameraObject.IsValid() )
				return new Vector2( -1f, -1f );

			float half = MapCamera.OrthographicHeight;
			if ( half <= 0.0001f )
				return new Vector2( -1f, -1f );

			var local = _cameraObject.WorldTransform.PointToLocal( worldPos );
			float span = 2f * half;
			float snx = local.x / span + 0.5f;
			float sny = -local.y / span + 0.5f;
			return new Vector2( snx, sny );
		}

		public Texture MapTexture { get; private set; }
		public CameraComponent MapCamera { get; private set; }
		private GameObject _cameraObject;
		private float _currentZoom;
		private float _smoothedMapYaw;
		private float _timeSinceRender;
		private const float RenderIntervalExpanded = 0.333f;  // 3fps

		/// <summary> Small minimap: seconds between renders. Larger ortho (more zoomed out) = lower max FPS. </summary>
		private static float GetSmallMinimapRenderInterval( float orthoHeight )
		{
			if ( orthoHeight >= 75000f )
				return 1f / 8f;
			if ( orthoHeight <= 25000f )
				return 1f / 20f;
			if ( orthoHeight >= 50000f )
				return MathX.Lerp( 1f / 12f, 1f / 8f, (orthoHeight - 50000f) / (75000f - 50000f) );
			if ( orthoHeight >= 40000f )
				return MathX.Lerp( 1f / 16f, 1f / 12f, (orthoHeight - 40000f) / (50000f - 40000f) );
			return MathX.Lerp( 1f / 20f, 1f / 16f, (orthoHeight - 25000f) / (40000f - 25000f) );
		}

		public bool IsExpanded { get; set; } = false;
		public Vector2 PanOffset { get; set; } = Vector2.Zero;
		private float _savedZoom;
		private Vector3 _expandedCenterPos;

		public void ToggleExpanded()
		{
			IsExpanded = !IsExpanded;
			if ( IsExpanded )
			{
				var player = Player.FindLocalPlayer();
				_expandedCenterPos = player.IsValid() ? player.GameObject.WorldPosition : Vector3.Zero;
				
				_savedZoom = _currentZoom;
				_currentZoom = 250000f;
				PanOffset = Vector2.Zero;
			}
			else
			{
				_currentZoom = _savedZoom;
				PanOffset = Vector2.Zero;
			}
			UpdateRenderTarget();
		}

		private void UpdateRenderTarget()
		{
			int size = IsExpanded ? 2048 : 512;
			if ( MapTexture != null && MapTexture.Size.x == size ) return;

			MapTexture?.Dispose();
			MapTexture = Texture.CreateRenderTarget()
				.WithSize( size, size )
				.WithInitialColor( Color.Black )
				.Create();

			if ( MapCamera.IsValid() )
			{
				MapCamera.RenderTarget = MapTexture;
				MapCamera.CustomSize = new Vector2( size, size );
			}
		}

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
			MapCamera.ZFar = CameraHeight + 250000f; // Large enough so deep valleys don't cull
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
			UpdateRenderTarget();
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

			Vector3 targetPos;
			if ( IsExpanded )
			{
				targetPos = _expandedCenterPos + Vector3.Up * CameraHeight + new Vector3( PanOffset.x, PanOffset.y, 0 );
			}
			else
			{
				targetPos = player.GameObject.WorldPosition + Vector3.Up * CameraHeight;
			}

			_cameraObject.WorldPosition = targetPos;

			if ( MmapFix == 0 && !IsExpanded )
			{
				var targetYaw = GetTargetMapYaw( player );
				_smoothedMapYaw = MathX.LerpDegrees( _smoothedMapYaw, targetYaw, Math.Clamp( Time.Delta * MapYawLerpSpeed, 0f, 1f ) );
				_cameraObject.WorldRotation = Rotation.From( new Angles( 90, _smoothedMapYaw, 0 ) );
			}
			else
				_cameraObject.WorldRotation = Rotation.FromPitch( 90 );

			_timeSinceRender += Time.Delta;
			var renderInterval = IsExpanded
				? RenderIntervalExpanded
				: GetSmallMinimapRenderInterval( _currentZoom );
			var shouldRender = _timeSinceRender >= renderInterval;

			if ( IsExpanded )
			{
				MapCamera.Enabled = true;
				if ( shouldRender )
				{
					MapCamera.OrthographicHeight = _currentZoom;
					_timeSinceRender = 0f;
				}
			}
			else
			{
				MapCamera.Enabled = shouldRender;
				if ( shouldRender )
				{
					MapCamera.OrthographicHeight = _currentZoom;
					_timeSinceRender = 0f;
				}
			}
		}

		public void ZoomIn()
		{
			var limit = IsExpanded ? 250000f : MaxZoom;
			var step = IsExpanded ? 25000f : ZoomStep;
			_currentZoom = Math.Clamp( _currentZoom - step, MinZoom, limit );
		}

		public void ZoomOut()
		{
			var limit = IsExpanded ? 250000f : MaxZoom;
			var step = IsExpanded ? 25000f : ZoomStep;
			_currentZoom = Math.Clamp( _currentZoom + step, MinZoom, limit );
		}

		protected override void OnDestroy()
		{
			_cameraObject?.Destroy();
			MapTexture?.Dispose();
		}
	}
}
