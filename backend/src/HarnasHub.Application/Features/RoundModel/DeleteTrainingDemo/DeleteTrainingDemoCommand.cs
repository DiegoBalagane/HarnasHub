#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.DeleteTrainingDemo;

/// <summary>Removes an uploaded demo and its stored timeline; trained model versions stay. Manager only.</summary>
public record DeleteTrainingDemoCommand(Guid Id) : IRequest<ErrorOr<Deleted>>;
