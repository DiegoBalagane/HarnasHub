using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A short rule of play the staff write once for the whole team; a rule of one map replaces the general one of
/// the same topic.</summary>
public class PlaybookRule
{
	public Guid Id { get; set; }
	/// <summary>The map the rule is for; null means every map. Unique together with <see cref="Topic"/>.</summary>
	public MapName? MapName { get; set; }
	public PlaybookRuleTopic Topic { get; set; }
	/// <summary>Plain text, line breaks kept.</summary>
	public string Text { get; set; } = string.Empty;
	public Guid UpdatedByUserId { get; set; }
	public DateTime UpdatedAtUtc { get; set; }
}
