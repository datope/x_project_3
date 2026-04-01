using Sandbox;
using System.Collections.Generic;
using System.Linq;

namespace Lada2108;

public abstract partial class Lada2108Base
{

	public float CombinedLoad { get; protected set; }
	[Property] public List<Lada2108Wheel> Wheels { get; set; }
	[Property] public TagSet WheelIgnoredTags { get; set; }
	public bool IsOnGround => Wheels.Any( x => x.IsOnGround );

	public List<Lada2108Wheel> FindWheels() => [.. Components.GetAll<Lada2108Wheel>( FindMode.EverythingInSelfAndDescendants )];

	[Button]
	public void SetupWheels()
	{
		Wheels = FindWheels();
	}
}
