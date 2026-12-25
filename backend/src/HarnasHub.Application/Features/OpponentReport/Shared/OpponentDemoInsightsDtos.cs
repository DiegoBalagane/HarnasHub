#region Usings

using HarnasHub.Application.Features.OpponentReport.Tendencies;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Shared;

/// <summary>Everything the opponent's demos tell, shared by every tab of the report.</summary>
public record OpponentDemoInsightsDto(
	OpponentDemoSummaryDto Summary,
	List<OpponentDemoSourceDto> Sources,
	List<OpponentFindingDto> Findings,
	List<MapTendenciesDto> Maps,
	List<OpponentDemoPlayerDto> Players);

/// <summary>Counts behind the findings: our matches against them and how much of the demos is counted.</summary>
public record OpponentDemoSummaryDto(bool StorageConfigured, int Matches, int MatchesWithDemo, int IncludedDemos, int Rounds);

/// <summary>One demo of the opponent; <paramref name="Kind"/> is "Match", "Upload" or "FaceitDownload" and
/// <paramref name="Status"/> "Included", "Duplicate", "TeamUnknown", "Unreadable" or "MapOutsidePool".</summary>
public record OpponentDemoSourceDto(
	string Kind,
	Guid SourceId,
	string? MapName,
	DateTime? PlayedAtUtc,
	int RoundsCount,
	int? OurScore,
	int? OpponentScore,
	string Status);

/// <summary>FACEIT accounts of the opponent's demo players; <paramref name="Complete"/> is false when FACEIT failed midway.</summary>
public record OpponentFaceitLookupDto(List<OpponentFaceitAccountDto> Players, bool Complete);

/// <summary>One lookup result; <paramref name="Status"/> is "Found", "NotFound" or "Failed".</summary>
public record OpponentFaceitAccountDto(string SteamId64, string Status, string? Nickname, int? Elo, int? SkillLevel);

/// <summary>State of the model-written summary; anything but Ready means "the rule-based findings are all there is".</summary>
public enum OpponentAiSummaryStatus
{
	Ready = 0,
	NotGenerated = 1,
	NotConfigured = 2,
	CostLimitExceeded = 3,
	Failed = 4,
	NotEnoughData = 5
}

/// <summary>The model-written summary of one opponent.</summary>
public record OpponentAiSummaryDto(OpponentAiSummaryStatus Status, DateTime? GeneratedAtUtc, List<OpponentAiPointDto> Points)
{
	/// <summary>A summary without points.</summary>
	public static OpponentAiSummaryDto Empty(OpponentAiSummaryStatus status) => new(status, null, []);
}

/// <summary>One point with the metrics it rests on; <paramref name="Confidence"/> is "Low", "Medium" or "High".</summary>
public record OpponentAiPointDto(string Text, List<OpponentAiEvidenceDto> Evidence, string Confidence);

/// <summary>One cited metric with the numbers our server computed.</summary>
public record OpponentAiEvidenceDto(string Id, int Count, int Sample);
