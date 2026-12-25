namespace HarnasHub.Application.Abstractions;

/// <summary>Identifies the user making the current request.</summary>
public interface ICurrentUserService
{
	Guid UserId { get; }

	/// <summary>The caller's access level as a claim string ("Guest"/"Player"/"Manager") — never "Coach", which is tracked separately by <see cref="IsCoach"/>.</summary>
	string Role { get; }

	/// <summary>Whether the caller is tagged as the team's coach, independent of their access level.</summary>
	bool IsCoach { get; }

	/// <summary>When the caller signed in, as carried by the token; null for a token issued before that was recorded.</summary>
	DateTime? SessionStartedAtUtc { get; }
}
