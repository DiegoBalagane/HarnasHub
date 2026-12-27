using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.RoundComments.DeleteRoundComment;

/// <summary>Removes a round comment (its author or the staff).</summary>
public record DeleteRoundCommentCommand(Guid MatchResultId, Guid CommentId) : IRequest<ErrorOr<Success>>;
