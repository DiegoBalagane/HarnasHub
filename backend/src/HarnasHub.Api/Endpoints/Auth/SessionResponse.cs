using HarnasHub.Application.Features.Auth.Shared;

namespace HarnasHub.Api.Endpoints.Auth;

/// <summary>The session as the page sees it: the profile only, the token stays in the cookie.</summary>
public record SessionResponse(Guid UserId, string DisplayName, string Role, bool IsCoach, string? AvatarUrl)
{
	/// <summary>Drops the token from a sign-in result.</summary>
	public static SessionResponse From(AuthResultDto result) =>
		new(result.UserId, result.DisplayName, result.Role, result.IsCoach, result.AvatarUrl);
}
