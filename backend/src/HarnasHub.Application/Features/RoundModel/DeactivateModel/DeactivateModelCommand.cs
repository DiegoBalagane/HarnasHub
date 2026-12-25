#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.DeactivateModel;

/// <summary>Switches the model off; the application then works on rules alone. Manager only.</summary>
public record DeactivateModelCommand : IRequest<ErrorOr<Success>>;
