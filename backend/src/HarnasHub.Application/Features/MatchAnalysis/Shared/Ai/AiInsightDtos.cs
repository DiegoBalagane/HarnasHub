namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>State of the model-written findings of a match; anything but Ready means "use the rule-based insights".</summary>
public enum AiInsightStatus
{
	Ready = 0,
	NotGenerated = 1,
	NotConfigured = 2,
	CostLimitExceeded = 3,
	Failed = 4,
	TeamUnknown = 5
}

/// <summary>The model-written findings of one match.</summary>
public record AiInsightReportDto(
	AiInsightStatus Status,
	DateTime? GeneratedAtUtc,
	int RejectedCount,
	IReadOnlyList<AiFindingDto> Findings)
{
	/// <summary>Our players of the match, also those without any finding; empty unless the status is Ready.</summary>
	public IReadOnlyList<AiPlayerDto> Players { get; init; } = [];

	/// <summary>A report without findings.</summary>
	public static AiInsightReportDto Empty(AiInsightStatus status) => new(status, null, 0, []);
}

/// <summary>One of our players who played in the match.</summary>
public record AiPlayerDto(string SteamId64, string PlayerName);

/// <summary>One finding about one player; <paramref name="Type"/> is <c>improve</c> or <c>keep</c>.</summary>
public record AiFindingDto(
	string SteamId64,
	string PlayerName,
	string Type,
	string Text,
	IReadOnlyList<AiEvidenceDto> Metrics,
	IReadOnlyList<int> Rounds,
	string Confidence)
{
	/// <summary>Stable code under which the finding is rated.</summary>
	public string Key => AiFindingKey.Create(SteamId64, Type, Text);
}

/// <summary>One cited metric with the numbers our server computed, not the model.</summary>
public record AiEvidenceDto(string Id, int Numerator, int Sample);
