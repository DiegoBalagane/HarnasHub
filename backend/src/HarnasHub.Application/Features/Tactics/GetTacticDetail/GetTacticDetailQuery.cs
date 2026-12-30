using ErrorOr;
using HarnasHub.Application.Features.Tactics.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.GetTacticDetail;

/// <summary>Returns one tactic with its players and steps.</summary>
public record GetTacticDetailQuery(Guid TacticId) : IRequest<ErrorOr<TacticDetailDto>>;
