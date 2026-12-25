#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.TrainRoundModel;

/// <summary>Trains and tests a new model version on the uploaded demos and our matches. Manager only; runs as a job.</summary>
public record TrainRoundModelCommand : IRequest<ErrorOr<TrainRoundModelResultDto>>;

/// <summary>The stored version. <paramref name="SkippedMatches"/> counts matches whose timeline could not be read.</summary>
public record TrainRoundModelResultDto(Guid VersionId, int Number, bool Passed, int SkippedMatches);
