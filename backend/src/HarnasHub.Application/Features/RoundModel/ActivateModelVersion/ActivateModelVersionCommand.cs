#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.ActivateModelVersion;

/// <summary>Switches a version on, replacing the active one. Manager only.</summary>
public record ActivateModelVersionCommand(Guid Id) : IRequest<ErrorOr<Success>>;
