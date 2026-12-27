using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.GetMyTacticPoints;

/// <summary>The points of saved tactics that are the signed-in member's: assigned to them or to one of their roles.</summary>
public record GetMyTacticPointsQuery(MapName? MapName) : IRequest<ErrorOr<List<MyTacticPointDto>>>;

/// <summary>One such point with the tactic it belongs to; <paramref name="Number"/> is the pin's number on the radar.</summary>
public record MyTacticPointDto(Guid TacticId, string TacticName, string MapName, string Side, int Number, string? Description, string? NadeTitle);
