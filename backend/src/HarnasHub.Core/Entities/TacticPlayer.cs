using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>One of the five fixed places of a tactic, optionally given to a member or a role.</summary>
public class TacticPlayer
{
	#region Public Properties

	public Guid TacticId { get; set; }
	/// <summary>1 to 5.</summary>
	public int Slot { get; set; }
	public string Label { get; set; } = string.Empty;
	/// <summary>What this player does over the whole round.</summary>
	public string? Task { get; set; }
	public Guid? AssignedUserId { get; set; }
	/// <summary>Never set together with <see cref="AssignedUserId"/>.</summary>
	public TeamRole? AssignedRole { get; set; }

	#endregion
}
