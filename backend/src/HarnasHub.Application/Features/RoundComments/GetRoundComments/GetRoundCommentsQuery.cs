using ErrorOr;
using HarnasHub.Application.Features.RoundComments.Shared;
using MediatR;

namespace HarnasHub.Application.Features.RoundComments.GetRoundComments;

/// <summary>All comments of one match, oldest first within a round.</summary>
public record GetRoundCommentsQuery(Guid MatchResultId) : IRequest<ErrorOr<List<RoundCommentDto>>>;
