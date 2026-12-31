#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>Whether a summary could be built for the match.</summary>
public enum MatchSummaryStatus
{
	Ready = 0,
	TeamUnknown = 1
}

/// <summary>Rule-based summary of one match: an overview sentence, what went well and badly, and what to practise.</summary>
public record MatchSummaryDto(
	MatchSummaryStatus Status,
	int RulesVersion,
	string? Overview,
	IReadOnlyList<SummaryInsightDto> WentWell,
	IReadOnlyList<SummaryInsightDto> WentBadly,
	IReadOnlyList<PracticeItemDto> Practice)
{
	/// <summary>Our shares in this match next to the pro reference values; empty when there is nothing to compare.</summary>
	public IReadOnlyList<ProComparisonDto> ProComparisons { get; init; } = [];

	/// <summary>Our team next to pro teams, measure by measure, including the ones without a verdict.</summary>
	public IReadOnlyList<ProTeamComparison> Comparisons { get; init; } = [];

	/// <summary>Which pro demos the match is compared with.</summary>
	public ProStatusDto? ProStatus { get; init; }
}

/// <summary>A ranked insight with the rounds behind it, its ranking weight and the ratings that produced the weight.</summary>
public record SummaryInsightDto(
	string Code,
	InsightTone Tone,
	string Title,
	string Detail,
	int SampleSize,
	IReadOnlyList<int> Rounds,
	double Weight,
	InsightRatingTally Ratings)
{
	/// <summary>The comparison with pro teams the observation comes from; null for a plain fact.</summary>
	public ProTeamComparison? Comparison { get; init; }

	/// <summary>The observation rests on too few cases to be trusted on its own.</summary>
	public bool IsSmallSample => SampleSize > 0 && SampleSize < MatchInsightRules.SmallSampleSize;
}

/// <summary>How often coaches gave each verdict to one insight type in other matches.</summary>
public record InsightRatingTally(int Accurate, int Inaccurate, int Irrelevant)
{
	/// <summary>A type nobody has rated.</summary>
	public static InsightRatingTally None { get; } = new(0, 0, 0);

	/// <summary>Number of verdicts.</summary>
	public int Total => Accurate + Inaccurate + Irrelevant;
}

/// <summary>One thing to practise; <paramref name="InsightTitle"/> and <paramref name="Rounds"/> are the evidence it comes from.</summary>
public record PracticeItemDto(string Code, string Title, string Exercise, string InsightTitle, IReadOnlyList<int> Rounds);
