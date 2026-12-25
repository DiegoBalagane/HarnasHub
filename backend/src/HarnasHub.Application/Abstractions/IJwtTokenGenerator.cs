using HarnasHub.Core.Entities;

namespace HarnasHub.Application.Abstractions;

/// <summary>Issues signed JWT access tokens for authenticated users.</summary>
public interface IJwtTokenGenerator
{
	/// <summary>A token for <paramref name="user"/>; pass <paramref name="sessionStartedAtUtc"/> when extending a session, omit it
	/// for a new sign-in. The token never outlives <c>SessionRules.MaxLifetime</c> counted from that moment.</summary>
	string GenerateToken(User user, DateTime? sessionStartedAtUtc = null);
}
