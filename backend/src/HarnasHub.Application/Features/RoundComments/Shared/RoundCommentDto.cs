namespace HarnasHub.Application.Features.RoundComments.Shared;

/// <summary>One comment on a round; <paramref name="CanDelete"/> is true for its author and the staff.</summary>
public record RoundCommentDto(
	Guid Id, int RoundNumber, string Text, string AuthorName, Guid? TaggedUserId, string? TaggedName, DateTime CreatedAtUtc, bool CanDelete);
