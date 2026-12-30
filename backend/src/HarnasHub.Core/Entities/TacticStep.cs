using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A stretch of the round from its own second to the start of the next step.</summary>
public class TacticStep
{
	#region Public Properties

	public Guid Id { get; set; }
	public Guid TacticId { get; set; }
	/// <summary>Position in the tactic, from 0 without gaps.</summary>
	public int Order { get; set; }
	public TacticPhase Phase { get; set; }
	/// <summary>Seconds since the end of freeze time; null when unknown.</summary>
	public int? Second { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? Description { get; set; }
	/// <summary>Where the planted or dropped bomb lies, as radar fractions; both or neither.</summary>
	public float? BombX { get; set; }
	public float? BombY { get; set; }
	public List<TacticStepPosition> Positions { get; set; } = [];
	public List<TacticThrow> Throws { get; set; } = [];
	public List<TacticPoint> Points { get; set; } = [];

	#endregion
}
