using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A player's development goal, e.g. "KAST at least 70% over 5 matches"; one per player and metric.</summary>
public class PlayerGoal
{
	public Guid Id { get; set; }
	public Guid UserId { get; set; }
	public GoalMetric Metric { get; set; }
	public double Target { get; set; }
	/// <summary>How many of the latest matches the goal looks at.</summary>
	public int Matches { get; set; }
	public Guid SetByUserId { get; set; }
	public DateTime CreatedAtUtc { get; set; }
}
