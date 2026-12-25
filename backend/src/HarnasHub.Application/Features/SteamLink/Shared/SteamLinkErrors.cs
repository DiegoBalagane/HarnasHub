using ErrorOr;

namespace HarnasHub.Application.Features.SteamLink.Shared;

/// <summary>Domain errors of Steam linking; none is Unauthorized, so a failed link never signs the user out.</summary>
public static class SteamLinkErrors
{
	public static Error NotConfigured => Error.Failure(
		"SteamLink.NotConfigured",
		"Łączenie ze Steam nie jest skonfigurowane.");

	public static Error TryAgain => Error.Conflict(
		"SteamLink.TryAgain",
		"Nie udało się rozpocząć łączenia. Spróbuj ponownie.");

	public static Error Cancelled => Error.Validation(
		"SteamLink.Cancelled",
		"Anulowano logowanie na stronie Steam.");

	public static Error Expired => Error.Validation(
		"SteamLink.Expired",
		"Ta próba połączenia wygasła lub należy do innego konta. Zacznij od nowa w ustawieniach.");

	public static Error NotConfirmed => Error.Validation(
		"SteamLink.NotConfirmed",
		"Steam nie potwierdził logowania. Spróbuj ponownie.");

	public static Error SteamUnavailable => Error.Validation(
		"SteamLink.SteamUnavailable",
		"Steam nie odpowiada, spróbuj ponownie za chwilę.");
}
