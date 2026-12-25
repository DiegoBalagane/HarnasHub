#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.DismissProDemoJob;

/// <summary>Removes a finished pro demo upload from the list. Manager only.</summary>
public record DismissProDemoJobCommand(Guid JobId) : IRequest<ErrorOr<Deleted>>;
