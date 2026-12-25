using ErrorOr;

namespace HarnasHub.Application.Features.Auth.Shared;

/// <summary>Domain errors for the Auth feature slice.</summary>
public static class AuthErrors
{
	public static Error DiscordExchangeFailed => Error.Failure(
		"Auth.DiscordExchangeFailed",
		"Nie udało się zalogować przez Discorda — spróbuj ponownie, albo upewnij się, że jesteś na serwerze Discord drużyny.");

	public static Error DiscordUnavailable => Error.Failure(
		"Auth.DiscordUnavailable",
		"Discord nie odpowiada. Spróbuj za chwilę.");

	public static Error DiscordNotMember => Error.Failure(
		"Auth.DiscordNotMember",
		"Nie ma Cię na serwerze Discord drużyny.");

	public static Error DiscordMisconfigured => Error.Failure(
		"Auth.DiscordMisconfigured",
		"Logowanie jest źle skonfigurowane. Daj znać managerowi.");

	// 401, so that the client treats the session as over.
	public static Error SessionExpired => Error.Unauthorized(
		"Auth.SessionExpired",
		"Sesja trwała zbyt długo — zaloguj się ponownie.");

	// 401, so that the next session refresh of a deleted account signs it out.
	public static Error UserNotFound => Error.Unauthorized(
		"Auth.UserNotFound",
		"Twoje konto nie zostało znalezione — zaloguj się ponownie.");
}
