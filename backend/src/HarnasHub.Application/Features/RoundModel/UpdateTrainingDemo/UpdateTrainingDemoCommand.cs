#region Usings

using ErrorOr;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.UpdateTrainingDemo;

/// <summary>Corrects the match date and source of an uploaded demo. Manager only.</summary>
public record UpdateTrainingDemoCommand(Guid Id, DateTime PlayedAtUtc, string Source) : IRequest<ErrorOr<TrainingDemoDto>>;
