#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetModelReadiness;

/// <summary>How far the team is from a working model and what to do next. Manager only.</summary>
public record GetModelReadinessQuery : IRequest<ErrorOr<ModelReadinessDto>>;

/// <summary>Where the path from demos to key moments stands.</summary>
public enum ReadinessStage
{
	StorageMissing,
	CollectingData,
	ReadyToTrain,
	Training,
	GateFailed,
	ReadyToActivate,
	Active,
	ActiveIncompatible
}

/// <summary>Usable data against the minimum training needs.</summary>
public record ReadinessCountDto(int Have, int Need, int Missing)
{
	/// <summary>Builds the count with what is still missing.</summary>
	public static ReadinessCountDto Of(int have, int need) => new(have, need, Math.Max(0, need - have));
}

/// <summary>How many of our matches are left out for one reason.</summary>
public record UnusableMatchesDto(int Count, string Reason);

/// <summary>A condition the newest version failed, with what to do about it.</summary>
public record FailedCheckDto(GateCheck Check, string Reason, string Advice);

/// <summary><paramref name="MatchesSinceLastTraining"/> is null when nothing was trained yet.</summary>
public record ModelReadinessDto(
	ReadinessStage Stage,
	ReadinessCountDto Matches,
	ReadinessCountDto Rounds,
	int Series,
	int ProDemos,
	int OwnMatches,
	IReadOnlyList<UnusableMatchesDto> OwnMatchesUnusable,
	int? MatchesSinceLastTraining,
	IReadOnlyList<FailedCheckDto> FailedChecks,
	int OwnMatchesReadyForKeyMoments,
	string NextStep);
