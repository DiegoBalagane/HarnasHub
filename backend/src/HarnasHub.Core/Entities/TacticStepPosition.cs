namespace HarnasHub.Core.Entities;

/// <summary>Where one player stands when a step begins and how they get to their spot in the next one.</summary>
public class TacticStepPosition
{
	#region Public Properties

	public Guid StepId { get; set; }
	public int Slot { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	/// <summary>Waypoints towards the next step as x, y pairs; empty means a straight line.</summary>
	public List<float> Path { get; set; } = [];
	/// <summary>From this step on the player moves to another part of the map.</summary>
	public bool IsRotation { get; set; }
	public string? Note { get; set; }

	#endregion
}
