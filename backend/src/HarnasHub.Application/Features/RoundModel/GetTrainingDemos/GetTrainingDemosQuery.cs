#region Usings

using ErrorOr;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetTrainingDemos;

/// <summary>The uploaded pro demos with counts per map and whether there is enough data to train. Manager only.</summary>
public record GetTrainingDemosQuery : IRequest<ErrorOr<TrainingDemosDto>>;

/// <summary>The demo list plus the totals the training button depends on.</summary>
public record TrainingDemosDto(
	bool StorageConfigured,
	IReadOnlyList<TrainingDemoDto> Demos,
	IReadOnlyList<MapDemoCountDto> Maps,
	int OwnMatchCount,
	int MatchCount,
	int RoundCount,
	int MinimumMatches,
	int MinimumRounds,
	int RecommendedDemosPerMap,
	bool CanTrain);
