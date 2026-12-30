using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A named, saved team playbook entry for one map and side: five players followed through the steps of a round.</summary>
public class Tactic
{
	#region Public Properties

	public Guid Id { get; set; }
	public MapName MapName { get; set; }
	public MapSide Side { get; set; }
	public string Name { get; set; } = string.Empty;
	public EconomyType Economy { get; set; }
	public string? Note { get; set; }
	public Guid CreatedByUserId { get; set; }
	public DateTime CreatedAtUtc { get; set; }
	public List<TacticPlayer> Players { get; set; } = [];
	public List<TacticStep> Steps { get; set; } = [];

	#endregion
}
