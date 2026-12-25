using ErrorOr;

namespace HarnasHub.Application.Features.Roster.Shared;

/// <summary>Domain errors for the Roster feature slice.</summary>
public static class RosterErrors
{
	public static Error UserNotFound => Error.NotFound(
		"Roster.UserNotFound",
		"Nie znaleziono zawodnika.");

	public static Error SteamAccountTaken => Error.Conflict(
		"Roster.SteamAccountTaken",
		"To konto Steam jest już przypisane do innego członka zespołu. Poproś Managera o odpięcie.");

	/// <summary>The Manager's variant of <see cref="SteamAccountTaken"/>, naming who holds the account.</summary>
	public static Error SteamAccountTakenBy(string displayName) => Error.Conflict(
		"Roster.SteamAccountTaken",
		$"To konto Steam jest już przypisane do: {displayName}.");

	public static Error NoSteamAccount => Error.Validation(
		"Roster.NoSteamAccount",
		"Zawodnik nie ma połączonego konta Steam.");

	public static Error FaceitAccountNotFound => Error.NotFound(
		"Roster.FaceitAccountNotFound",
		"FACEIT nie ma konta powiązanego z tym kontem Steam — wpisz nick ręcznie.");

	public static Error CannotChangeOwnRole => Error.Validation(
		"Roster.CannotChangeOwnRole",
		"Nie możesz zmienić własnej roli — poproś innego managera.");

	public static Error CannotDeleteOwnAccount => Error.Validation(
		"Roster.CannotDeleteOwnAccount",
		"Nie możesz usunąć własnego konta — poproś innego managera.");

	public static Error MainRosterFull => Error.Validation(
		"Roster.MainRosterFull",
		"Główny skład jest już pełny (5 zawodników) — najpierw przenieś kogoś na ławkę.");

	public static Error SecondaryRoleMatchesPrimary => Error.Validation(
		"Roster.SecondaryRoleMatchesPrimary",
		"Rola dodatkowa nie może być taka sama jak rola główna zawodnika.");

	public static Error GuestCannotBeCoach => Error.Validation(
		"Roster.GuestCannotBeCoach",
		"Najpierw nadaj Gościowi poziom uprawnień (Zawodnik lub Zarządca), zanim oznaczysz go jako Trenera.");

	public static Error CoachAlreadyAssigned(string displayName) => Error.Validation(
		"Roster.CoachAlreadyAssigned",
		$"Drużyna może mieć tylko jednego trenera. Obecnie jest nim: {displayName}. Najpierw usuń mu tę funkcję.");
}
