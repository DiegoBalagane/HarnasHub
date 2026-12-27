using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.RoundComments.AddRoundComment;

/// <summary>The signed-in member comments on a round, optionally pointing at a player.</summary>
public record AddRoundCommentCommand(Guid MatchResultId, int RoundNumber, string Text, Guid? TaggedUserId)
	: IRequest<ErrorOr<Success>>;
