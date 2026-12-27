namespace HarnasHub.Core.Entities;

/// <summary>A team comment on one round of our own match demo, optionally pointing at a player.</summary>
public class RoundComment
{
	public Guid Id { get; set; }
	public Guid MatchResultId { get; set; }
	public int RoundNumber { get; set; }
	public string Text { get; set; } = string.Empty;
	public Guid AuthorUserId { get; set; }
	public Guid? TaggedUserId { get; set; }
	public DateTime CreatedAtUtc { get; set; }
}
