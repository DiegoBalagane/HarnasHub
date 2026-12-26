#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Jobs.CancelJob;

/// <summary>Stops a queued or running background job the caller started; succeeds when it has already finished.</summary>
public record CancelJobCommand(Guid JobId) : IRequest<ErrorOr<Success>>;
