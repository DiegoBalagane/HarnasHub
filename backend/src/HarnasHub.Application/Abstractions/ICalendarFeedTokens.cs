namespace HarnasHub.Application.Abstractions;

/// <summary>Issues and checks the secret carried in a member's calendar subscription link.</summary>
public interface ICalendarFeedTokens
{
	/// <summary>The token of one member; it changes on "sign out everywhere" and when they replace the link.</summary>
	string Create(Guid userId, int sessionVersion, int feedVersion);

	/// <summary>Whether <paramref name="token"/> is the current token of that member, compared in constant time.</summary>
	bool IsValid(Guid userId, int sessionVersion, int feedVersion, string token);
}
