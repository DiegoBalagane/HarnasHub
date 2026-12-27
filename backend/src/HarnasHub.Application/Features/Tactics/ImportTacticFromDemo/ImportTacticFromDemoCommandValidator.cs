#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.Tactics.ImportTacticFromDemo;

/// <summary>Validation rules for <see cref="ImportTacticFromDemoCommand"/>.</summary>
public class ImportTacticFromDemoCommandValidator : AbstractValidator<ImportTacticFromDemoCommand>
{
	#region Constants

	/// <summary>Upper bound on grenades in one imported tactic — a round never has more than five players' worth.</summary>
	public const int MaxGrenades = 40;

	/// <summary>Upper bound on player positions saved with a tactic.</summary>
	public const int MaxPositions = 5;

	#endregion

	#region Constructors

	/// <summary>Same tactic rules as manual creation plus per-grenade range checks.</summary>
	public ImportTacticFromDemoCommandValidator()
	{
		RuleFor(x => x.MapName).IsInEnum().WithMessage("Nieprawidłowa mapa.");

		RuleFor(x => x.Side).IsInEnum().WithMessage("Nieprawidłowa strona.");

		RuleFor(x => x.Economy).IsInEnum().WithMessage("Nieprawidłowy typ ekonomii.");

		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa taktyki jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.Note)
			.MaximumLength(500).WithMessage("Notatka może mieć maksymalnie 500 znaków.");

		RuleFor(x => x.Grenades)
			.NotEmpty().WithMessage("Wybierz co najmniej jeden granat.")
			.Must(g => g is null || g.Count <= MaxGrenades).WithMessage($"Można zaimportować maksymalnie {MaxGrenades} granatów naraz.");

		RuleForEach(x => x.Grenades).ChildRules(grenade =>
		{
			grenade.RuleFor(g => g.Type).IsInEnum().WithMessage("Nieprawidłowy typ granatu.");
			grenade.RuleFor(g => g.ThrowerName)
				.NotEmpty().WithMessage("Brak nicku rzucającego.")
				.MaximumLength(64).WithMessage("Nick rzucającego może mieć maksymalnie 64 znaki.");
			grenade.RuleFor(g => g.ThrowX).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
			grenade.RuleFor(g => g.ThrowY).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
			grenade.RuleFor(g => g.LandX).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
			grenade.RuleFor(g => g.LandY).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
			grenade.RuleFor(g => g.SecondsIntoRound)
				.InclusiveBetween(0f, 600f).WithMessage("Czas rzutu musi mieścić się w czasie rundy.");
			grenade.RuleFor(g => g.Title).MaximumLength(100).WithMessage("Tytuł może mieć maksymalnie 100 znaków.");
			grenade.RuleFor(g => g.Description).MaximumLength(300).WithMessage("Opis granatu może mieć maksymalnie 300 znaków.");
		});

		RuleFor(x => x.Positions)
			.Must(p => p is null || p.Count <= MaxPositions).WithMessage($"Można zapisać maksymalnie {MaxPositions} pozycji.");

		RuleForEach(x => x.Positions).ChildRules(position =>
		{
			position.RuleFor(p => p.X).InclusiveBetween(0f, 1f).WithMessage("Pozycja X musi mieścić się w zakresie mapy.");
			position.RuleFor(p => p.Y).InclusiveBetween(0f, 1f).WithMessage("Pozycja Y musi mieścić się w zakresie mapy.");
			position.RuleFor(p => p.Description).MaximumLength(300).WithMessage("Opis punktu może mieć maksymalnie 300 znaków.");
		});
	}

	#endregion
}
