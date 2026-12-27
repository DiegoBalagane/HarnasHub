using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>One point of an event's training agenda, ticked off during the session. <see cref="TargetId"/> (tactic, nade or
/// match result) is a soft reference; <see cref="Title"/> keeps the point readable when the target is gone.</summary>
public class TrainingAgendaItem
{
	public Guid Id { get; set; }
	public Guid EventId { get; set; }
	/// <summary>1-based position in the agenda.</summary>
	public int Order { get; set; }
	public AgendaItemKind Kind { get; set; }
	public string Title { get; set; } = string.Empty;
	public Guid? TargetId { get; set; }
	public int? RoundNumber { get; set; }
	public bool IsDone { get; set; }
}
