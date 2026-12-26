#region Usings

using ErrorOr;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AttachDemoToResult;

/// <summary>Parses a demo uploaded through the presigned demo upload and stores it as the timeline of an already logged
/// result — how older matches get a timeline. Coach/Manager only, enforced at the endpoint.</summary>
public record AttachDemoToResultCommand(Guid MatchResultId, string ObjectKey, bool AllowIncomplete = false)
	: IRequest<ErrorOr<MatchDemoAnalysisDto>>;

/// <summary>Summary of the stored timeline: how many rounds it has, whether "our" team was recognised, and what the demo
/// says about the score and map. With <paramref name="NeedsConfirmation"/> the demo stops before the end of the match and
/// nothing was saved.</summary>
public record MatchDemoAnalysisDto(Guid MatchResultId, int RoundsCount, int ParserVersion, bool OurTeamResolved)
{
	/// <summary>Stat rows added or rewritten from this demo.</summary>
	public int ImportedStats { get; init; }

	/// <summary>Our rounds according to the demo; null when our team wasn't recognised.</summary>
	public int? DemoOurScore { get; init; }

	/// <summary>The opponent's rounds according to the demo; null when our team wasn't recognised.</summary>
	public int? DemoOpponentScore { get; init; }

	/// <summary>The demo's map, null when it isn't in the current pool.</summary>
	public string? DemoMapName { get; init; }

	/// <summary>True when the demo is incomplete and has to be sent again with the coach's consent.</summary>
	public bool NeedsConfirmation { get; init; }

	/// <summary>Another logged match of the same game — attached all the same, but its stats now count twice.</summary>
	public DuplicateMatchDto? DuplicateOf { get; init; }
}
