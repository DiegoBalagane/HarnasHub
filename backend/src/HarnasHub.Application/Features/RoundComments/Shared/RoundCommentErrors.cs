using ErrorOr;

namespace HarnasHub.Application.Features.RoundComments.Shared;

/// <summary>Errors of the round comment features.</summary>
public static class RoundCommentErrors
{
	public static readonly Error MatchNotFound = Error.NotFound("RoundComments.MatchNotFound", "Nie ma takiego meczu.");

	public static readonly Error NotFound = Error.NotFound("RoundComments.NotFound", "Nie ma takiego komentarza.");

	public static readonly Error PlayerNotFound = Error.NotFound("RoundComments.PlayerNotFound", "Nie ma takiego zawodnika.");

	public static readonly Error NotYours = Error.Forbidden("RoundComments.NotYours", "Możesz usuwać tylko swoje komentarze.");
}
