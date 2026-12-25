#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.CancelTraining;

/// <summary>Stops the queued or running training; succeeds when there is none. Manager only.</summary>
public record CancelRoundModelTrainingCommand : IRequest<ErrorOr<Success>>;
