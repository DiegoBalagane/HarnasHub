using FluentValidation;
using HarnasHub.Application.Features.Nades.Shared;

namespace HarnasHub.Application.Features.Nades.AddNade;

/// <summary>Validation rules for <see cref="AddNadeCommand"/>.</summary>
public class AddNadeCommandValidator : AbstractValidator<AddNadeCommand>
{
	#region Constructors

	public AddNadeCommandValidator()
	{
		RuleFor(x => x.MapName).IsInEnum().WithMessage("Nieprawidłowa mapa.");

		RuleFor(x => x.Type).IsInEnum().WithMessage("Nieprawidłowy typ granatu.");

		RuleFor(x => x.Side).IsInEnum().WithMessage("Nieprawidłowa strona.");

		RuleFor(x => x.Title).NadeTitle();

		RuleFor(x => x.YoutubeUrl).NadeVideoLink();

		RuleFor(x => x.LandingX).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
		RuleFor(x => x.LandingY).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
		RuleFor(x => x.ThrowX).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
		RuleFor(x => x.ThrowY).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
		RuleFor(x => x)
			.Must(x => new[] { x.LandingX, x.LandingY, x.ThrowX, x.ThrowY }.Count(v => v is not null) is 0 or 4)
			.WithMessage("Podaj wszystkie cztery współrzędne albo żadnej.");
	}

	#endregion
}
