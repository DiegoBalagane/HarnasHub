using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A member's own statement that they know or practise a grenade; at most one per member and grenade.</summary>
public class NadeSkill
{
	public Guid Id { get; set; }
	public Guid NadeEntryId { get; set; }
	public Guid UserId { get; set; }
	public NadeSkillLevel Level { get; set; }
	public DateTime UpdatedAtUtc { get; set; }
}
