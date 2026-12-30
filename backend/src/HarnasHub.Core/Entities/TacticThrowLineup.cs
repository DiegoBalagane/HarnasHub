using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>The thrower's stance when the grenade was released: world coordinates, view angles and movement.</summary>
public class TacticThrowLineup
{
	#region Public Properties

	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public ThrowStyle Movement { get; set; }
	public bool Crouched { get; set; }
	/// <summary>Radar spot the thrower ran in from; both or neither.</summary>
	public float? ApproachX { get; set; }
	public float? ApproachY { get; set; }

	#endregion
}
