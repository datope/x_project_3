using Sandbox;
using System.Collections.Generic;
using VeloxNeo.Audio;

namespace VeloxNeo;

[AssetType( Name = "Engine Stream", Extension = "engstr", Category = "VeloxNeo" )]
public sealed class EngineStream : GameResource
{
	public sealed class Layer
	{
		/// <summary>Sound asset for this layer</summary>
		[Property, Title( "Sound File" )]
		public string AudioPath { get; set; }

		/// <summary>Enable RPM-based vibration effect</summary>
		[Property, Title( "Use Redline Effect" )]
		public bool UseRedline { get; set; } = true;

		/// <summary>Audio parameter controllers</summary>
		[Property, Title( "Controllers" )]
		public List<Controller> Controllers { get; set; }
		[Property, Title( "Is Muted" )]
		public bool IsMuted { get; set; }
	}

	/// <summary>Global engine sound parameters</summary>
	[Property, Title( "Stream Parameters" )]
	public StreamParameters Parameters { get; set; } = new();

	/// <summary>Individual sound layers</summary>
	[Property, Title( "Sound Layers" )]
	public Dictionary<string, Layer> Layers { get; set; } = [];
}
