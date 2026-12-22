#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>A coach's feedback on one match: either a verdict on a rule-based insight (<see cref="InsightCode"/> set,
/// with a snapshot of what was rated) or a finding the rules missed (<see cref="InsightCode"/> null, text in <see cref="Comment"/>).</summary>
public class MatchInsightRating
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>The match (loose link, like the rest of the app).</summary>
	public Guid MatchResultId { get; set; }

	/// <summary>Code of the rated insight; null for a finding the coach added.</summary>
	public string? InsightCode { get; set; }

	/// <summary>Verdict on the rated insight; null for an added finding.</summary>
	public InsightVerdict? Verdict { get; set; }

	/// <summary>Optional importance from 1 (minor) to 3 (key).</summary>
	public int? Importance { get; set; }

	/// <summary>The coach's comment, or the text of an added finding.</summary>
	public string? Comment { get; set; }

	/// <summary>Version of the insight rules in force when this was saved.</summary>
	public int RulesVersion { get; set; }

	/// <summary>Tone of the insight as it was rated.</summary>
	public string? InsightTone { get; set; }

	/// <summary>Title of the insight as it was rated.</summary>
	public string? InsightTitle { get; set; }

	/// <summary>Detail of the insight as it was rated.</summary>
	public string? InsightDetail { get; set; }

	/// <summary>Sample size the rated insight rested on.</summary>
	public int? InsightSampleSize { get; set; }

	/// <summary>The account that gave the feedback.</summary>
	public Guid RatedByUserId { get; set; }

	/// <summary>When it was first saved.</summary>
	public DateTime CreatedAtUtc { get; set; }

	/// <summary>When it was last changed.</summary>
	public DateTime UpdatedAtUtc { get; set; }

	#endregion
}
