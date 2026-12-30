#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GetProRoundReplay;

/// <summary>The 2D replay of one round of a pro demo, seen from <paramref name="Side"/>. Coach/Manager only, enforced at
/// the endpoint.</summary>
public record GetProRoundReplayQuery(Guid DemoId, int RoundNumber, MapSide Side) : IRequest<ErrorOr<RoundReplayDto>>;
