using Sandbox;
using System.Collections.Generic;
using System.Linq;

namespace VeloxNeo;

public abstract partial class VeloxNeoBase
{

	public float CombinedLoad { get; protected set; }
	[Property] public List<VeloxNeoWheel> Wheels { get; set; }
	[Property] public TagSet WheelIgnoredTags { get; set; }
	public bool IsOnGround => Wheels.Any( x => x.IsOnGround );

	public List<VeloxNeoWheel> FindWheels() => [.. Components.GetAll<VeloxNeoWheel>( FindMode.EverythingInSelfAndDescendants )];

	[Button]
	public void SetupWheels()
	{
		Wheels = FindWheels();
	}
}
