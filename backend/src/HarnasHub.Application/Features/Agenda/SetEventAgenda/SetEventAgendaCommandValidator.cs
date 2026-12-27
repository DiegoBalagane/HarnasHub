using FluentValidation;
using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Agenda.SetEventAgenda;

/// <summary>Validation rules for <see cref="SetEventAgendaCommand"/>.</summary>
public class SetEventAgendaCommandValidator : AbstractValidator<SetEventAgendaCommand>
{
	#region Public Fields

	/// <summary>Upper bound of points in one agenda.</summary>
	public const int MaxItems = 30;

	#endregion

	#region Constructors

	public SetEventAgendaCommandValidator()
	{
		RuleFor(x => x.Items)
			.NotNull().WithMessage("Lista punktów jest wymagana.")
			.Must(items => items.Count <= MaxItems).WithMessage($"Agenda może mieć maksymalnie {MaxItems} punktów.");

		RuleForEach(x => x.Items).ChildRules(item =>
		{
			item.RuleFor(i => i.Kind).IsInEnum().WithMessage("Nieprawidłowy rodzaj punktu.");
			item.RuleFor(i => i.Title)
				.NotEmpty().WithMessage("Punkt agendy musi mieć treść.")
				.MaximumLength(200).WithMessage("Punkt może mieć maksymalnie 200 znaków.");
			item.RuleFor(i => i.TargetId)
				.NotNull().When(i => i.Kind != AgendaItemKind.Text).WithMessage("Wybierz, czego dotyczy punkt.");
			// Without CurrentValidator the second condition would also switch off the NotNull above.
			item.RuleFor(i => i.RoundNumber)
				.NotNull().WithMessage("Podaj numer rundy.").When(i => i.Kind == AgendaItemKind.Round, ApplyConditionTo.CurrentValidator)
				.InclusiveBetween(1, 60).WithMessage("Numer rundy musi być od 1 do 60.").When(i => i.RoundNumber.HasValue, ApplyConditionTo.CurrentValidator);
		});
	}

	#endregion
}
