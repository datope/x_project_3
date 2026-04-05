using Sandbox.Database.Dto;
using Sandbox.Driving;
using System.Xml.Linq;

namespace Sandbox;

public sealed partial class AssetPreviewRender
{

	[ConCmd( "cache_asset_flush" )]
	public static void FlushCache()
	{
		foreach ( var item in _cache )
			item.Value?.Dispose();
		_cache = [];
	}

	private static Dictionary<string, Texture> _cache = [];

	public static Texture GetIcon( VehicleDto vehicle )
	{
		var key = vehicle.Id.ToString();
		// find in cache
		if ( _cache.TryGetValue( key, out var texture ) )
			return texture;

		var job = new RenderJob( vehicle );
		_jobs.Push( job );
		job.Dto = vehicle;
		var tex = job.Texture;
		if ( _cache.TryGetValue( key, out var t ) )
			t?.Dispose();
		_cache[key] = tex;
		return tex;
	}

	public static Texture ForceRender( VehicleDto vehicle )
	{
		var key = vehicle.Id.ToString();
		var job = new RenderJob( vehicle );
		_jobs.Push( job );
		job.Dto = vehicle;
		var tex = job.Texture;
		if ( _cache.TryGetValue( key, out var t ) )
			t?.Dispose();
		_cache[key] = tex;
		return tex;
	}

	static Stack<RenderJob> _jobs = new();
	static HashSet<RenderJob> _activeJobs = new();


	public class RenderJob
	{
		public string Path { get; }
		public Texture Texture { get; set; }

		Task task;

		public bool IsFinished => task is null || task.IsCompleted;

		public VehicleDto Dto { get; internal set; }

		public RenderJob( VehicleDto dto )
		{
			Path = dto.PrefabPath;
			Texture = Texture.CreateRenderTarget( $"vehpr_{dto.Id}", ImageFormat.RGBA8888, new Vector2( 512, 512 ) );
		}

		public void Start()
		{
			task = Run();
		}

		public async Task Run()
		{
			var prefab = GameObject.GetPrefab( Path );

			if ( !prefab.IsValid() )
				return;

			var bitmap = new Bitmap( 512, 512 );

			await GameTask.MainThread();

			var scene = Scene.CreateEditorScene();

			using ( scene.Push() )
			{
				var cam = new GameObject( "camera" ).AddComponent<CameraComponent>();
				cam.BackgroundColor = Color.Transparent;
				cam.WorldRotation = new Angles( 17, 180 + 40, 0 );
				cam.FieldOfView = 30;
				cam.Orthographic = true;
				cam.OrthographicHeight = 150;

				var c = new GameObject( "envmap" ).AddComponent<EnvmapProbe>();
				c.Texture = Texture.Load( "textures/cubemaps/default2.vtex" );
				c.Bounds = BBox.FromPositionAndSize( Vector3.Zero, 1000 );


				var sun = new GameObject( "sun" ).AddComponent<DirectionalLight>();
				sun.WorldRotation = new Angles( 100, 0, 0 );
				sun.LightColor = Color.White;
				sun.SkyColor = new Color( 0.1f, 0.1f, 0.1f );

				var target = prefab.Clone();
				var veh = target.Components.Get<Car>();
				veh.FromDto( Dto );
				await veh.ForceBakeStickers();
				veh.WorldPosition = 0;

				var bounds = target.GetBounds();

				{
					var distance = MathX.SphereCameraDistance( bounds.Size.Length * 0.5f, cam.FieldOfView );
					var aspect = (float)bitmap.Width / (float)bitmap.Height;
					if ( aspect > 1 ) distance *= aspect;

					cam.WorldPosition = bounds.Center + cam.WorldRotation.Forward * -distance;
					cam.OrthographicHeight = distance / 2.1f;
				}

				var sideLight = new GameObject( "sidelight" ).AddComponent<PointLight>();
				sideLight.WorldPosition = new Vector3( 1000, 0, 0 );
				sideLight.LightColor = new Color( 1, 1, 1 ) * 100;
				sideLight.Radius = 10000;
				cam.RenderToBitmap( bitmap );
			}

			scene.Destroy();
			Texture.Update( bitmap );
		}
	}
	public static void RunJobs()
	{
		_activeJobs.RemoveWhere( x => x.IsFinished );

		while ( _jobs.Count > 0 && _activeJobs.Count < 2 )
		{
			var job = _jobs.Pop();
			_activeJobs.Add( job );

			job.Start();
			//Utility.Parallel.ForEach( _activeJobs, job => job.Start() );

		}
	}
}
