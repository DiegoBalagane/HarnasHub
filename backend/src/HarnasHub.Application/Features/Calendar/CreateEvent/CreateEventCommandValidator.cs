using FluentValidation;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Calendar.Shared;

namespace HarnasHub.Application.Features.Calendar.CreateEvent;

/// <summary>Validation rules for <see cref="CreateEventCommand"/>.</summary>
public class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
	#region Constructors

	public CreateEventCommandValidator()
	{
		RuleFor(x => x.Title)
			.NotEmpty().WithMessage("Tytuł wydarzenia jest wymagany.")
			.MaximumLength(100).WithMessage("Tytuł może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.Type).IsInEnum().WithMessage("Nieprawidłowy typ wydarzenia.");

		RuleFor(x => x.EndsAtUtc)
			.GreaterThan(x => x.StartsAtUtc).WithMessage("Koniec musi być późniejszy niż początek.")
			.When(x => x.EndsAtUtc.HasValue);

		RuleFor(x => x.Location).MaximumLength(200).WithMessage("Lokalizacja może mieć maksymalnie 200 znaków.");

		RuleFor(x => x.Opponent).MaximumLength(100).WithMessage("Nazwa rywala może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.RepeatWeeks)
			.InclusiveBetween(1, EventRecurrence.MaxWeeks)
			.WithMessage($"Cykl może trwać od 1 do {EventRecurrence.MaxWeeks} tygodni.");

		RuleForEach(x => x.RepeatOn).IsInEnum().WithMessage("Nieprawidłowy dzień tygodnia.");

		RuleFor(x => x.Url)
			.Must(url => string.IsNullOrWhiteSpace(url) || LinkRules.IsEventLink(url))
			.WithMessage("Link musi być poprawnym adresem URL (http, https lub steam).");
	}

	#endregion
}
