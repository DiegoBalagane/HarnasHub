#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.OpponentReport.Ai;

#endregion

namespace HarnasHub.Application.Abstractions;

/// <summary>Writes findings about our players, or a team-level summary of an opponent, from computed metrics. Implemented in Infrastructure against an
/// external language model; callers must keep working when it is missing or fails.</summary>
public interface IInsightGenerator
{
	#region Public Properties

	/// <summary>False when paid requests are switched off or no API key is set.</summary>
	bool IsConfigured { get; }

	/// <summary>Model and prompt version; a stored report made with another one is regenerated on request.</summary>
	string Version { get; }

	/// <summary>Model and prompt version of opponent summaries.</summary>
	string OpponentSummaryVersion { get; }

	#endregion

	#region Public Methods

	/// <summary>Never throws for API or parsing problems — they are reported in the result's status.</summary>
	Task<InsightGeneratorResult> GenerateAsync(AiMatchInput input, CancellationToken cancellationToken);

	/// <summary>Summarizes an opponent from team numbers only; never throws for API or parsing problems.</summary>
	Task<OpponentSummaryResult> SummarizeOpponentAsync(AiOpponentInput input, CancellationToken cancellationToken);

	#endregion
}

/// <summary>How one generation ended.</summary>
public enum InsightGeneratorStatus
{
	Generated = 0,
	NotConfigured = 1,
	CostLimitExceeded = 2,
	Failed = 3
}

/// <summary>Unverified findings of one generation; empty unless <paramref name="Status"/> is Generated.</summary>
public record InsightGeneratorResult(InsightGeneratorStatus Status, IReadOnlyList<AiFindingDraft> Findings)
{
	/// <summary>What was billed; null when no response came back, which after a timeout may still be billed.</summary>
	public InsightUsage? Usage { get; init; }
}

/// <summary>Unverified points of one opponent summary; empty unless <paramref name="Status"/> is Generated.</summary>
public record OpponentSummaryResult(InsightGeneratorStatus Status, IReadOnlyList<AiOpponentPointDraft> Points)
{
	/// <summary>What was billed; null when no response came back.</summary>
	public InsightUsage? Usage { get; init; }
}

/// <summary>Billed tokens of one request and the model that served it.</summary>
public record InsightUsage(string Model, long InputTokens, long OutputTokens);
