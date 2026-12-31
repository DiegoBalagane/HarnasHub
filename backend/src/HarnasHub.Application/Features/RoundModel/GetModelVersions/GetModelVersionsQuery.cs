#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetModelVersions;

/// <summary>Every trained version, newest first, and the training in progress if any. Manager only.</summary>
public record GetModelVersionsQuery : IRequest<ErrorOr<ModelVersionsDto>>;

/// <summary><paramref name="TrainingJobId"/> is the queued or running training, followed via <c>GET /api/jobs/{id}</c>.</summary>
public record ModelVersionsDto(IReadOnlyList<ModelVersionDto> Versions, Guid? TrainingJobId);

/// <summary>One version with its test results; <paramref name="Compatible"/> is false for a version trained on other
/// features, which cannot be switched on, and <paramref name="LearnedFromOwnMatches"/> is true for an older version
/// fitted on our matches too.</summary>
public record ModelVersionDto(
	Guid Id,
	int Number,
	DateTime CreatedAtUtc,
	int DemoCount,
	int MatchCount,
	int RoundCount,
	int OwnMatchCount,
	bool Passed,
	bool IsActive,
	bool Compatible,
	ModelEvaluation? Evaluation,
	bool LearnedFromOwnMatches);
