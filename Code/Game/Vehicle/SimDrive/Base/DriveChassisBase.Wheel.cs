using Sandbox;
using System.Collections.Generic;
using System.Linq;

namespace SimDrive;

public abstract partial class DriveChassisBase
{

	public float CombinedLoad { get; protected set; }
	[Property] public List<DriveWheel> Wheels { get; set; }
	[Property] public TagSet WheelIgnoredTags { get; set; }
	public bool IsOnGround => Wheels.Any( x => x.IsOnGround );

	public List<DriveWheel> FindWheels() => [.. Components.GetAll<DriveWheel>()];

	[Button]
	public void SetupWheels()
	{
		Wheels = FindWheels();
	}
}
