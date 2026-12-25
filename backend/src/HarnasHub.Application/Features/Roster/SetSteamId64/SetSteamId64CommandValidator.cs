using FluentValidation;
using HarnasHub.Application.Features.Roster.Shared;

namespace HarnasHub.Application.Features.Roster.SetSteamId64;

/// <summary>Validation rules for <see cref="SetSteamId64Command"/>.</summary>
public class SetSteamId64CommandValidator : AbstractValidator<SetSteamId64Command>
{
	#region Constructors

	public SetSteamId64CommandValidator()
	{
		// A null/blank SteamID64 is a deliberate "clear" request, not a validation failure — only a set value has to look real.
		When(x => !string.IsNullOrWhiteSpace(x.SteamId64), () =>
		{
			RuleFor(x => x.SteamId64)
				.Must(value => SteamId64Format.HasValidShape(value!.Trim()))
				.WithMessage("SteamID64 to 17-cyfrowy numer (np. 76561198012345678).")
				.Must(value => SteamId64Format.IsValid(value!.Trim()))
				.WithMessage("To nie wygląda na prawidłowy SteamID64.");
		});
	}

	#endregion
}
