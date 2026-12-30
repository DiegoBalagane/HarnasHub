using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A grenade thrown during a step; positions are radar fractions in [0,1].</summary>
public class TacticThrow
{
	#region Public Properties

	public Guid Id { get; set; }
	public Guid StepId { get; set; }
	public int Order { get; set; }
	/// <summary>Who throws it; null when nobody is assigned.</summary>
	public int? Slot { get; set; }
	public GrenadeType Type { get; set; }
	/// <summary>Where it is thrown from; both or neither.</summary>
	public float? ThrowX { get; set; }
	public float? ThrowY { get; set; }
	public float LandX { get; set; }
	public float LandY { get; set; }
	public float? Second { get; set; }
	public string? Purpose { get; set; }
	/// <summary>Loose link to the nade library.</summary>
	public Guid? NadeEntryId { get; set; }
	/// <summary>How to throw it, when the data came from a demo.</summary>
	public TacticThrowLineup? Lineup { get; set; }

	#endregion
}
