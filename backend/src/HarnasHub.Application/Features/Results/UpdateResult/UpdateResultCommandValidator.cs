using FluentValidation;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Common;
using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Results.UpdateResult;

/// <summary>Validation rules for <see cref="UpdateResultCommand"/>.</summary>
public class UpdateResultCommandValidator : AbstractValidator<UpdateResultCommand>
{
	#region Constructors

	public UpdateResultCommandValidator()
	{
		RuleFor(x => x.Opponent)
			.NotEmpty().WithMessage("Nazwa rywala jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa rywala może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.OurScore).GreaterThanOrEqualTo(0).WithMessage("Wynik nie może być ujemny.")
			.LessThanOrEqualTo(ResultLimits.MaxScore).WithMessage($"Wynik nie może być większy niż {ResultLimits.MaxScore}.");
		RuleFor(x => x.OpponentScore).GreaterThanOrEqualTo(0).WithMessage("Wynik nie może być ujemny.")
			.LessThanOrEqualTo(ResultLimits.MaxScore).WithMessage($"Wynik nie może być większy niż {ResultLimits.MaxScore}.");

		RuleFor(x => x.DemoUrl)
			.Must(url => string.IsNullOrWhiteSpace(url) || LinkRules.IsWebLink(url))
			.WithMessage("Link do demki musi być poprawnym adresem URL (http lub https).")
			.MaximumLength(500).WithMessage("Link może mieć maksymalnie 500 znaków.");

		RuleFor(x => x.Category).IsInEnum().WithMessage("Nieprawidłowa kategoria rozgrywki.");

		// .When() defaults to applying retroactively to every validator already in the chain (ApplyConditionTo.AllValidators),
		// so without CurrentValidator here the second .When() would silently override the first one's condition too.
		RuleFor(x => x.TournamentId)
			.NotNull().WithMessage("Wybierz turniej.").When(x => x.Category == MatchCategory.Tournament, ApplyConditionTo.CurrentValidator)
			.Null().WithMessage("Turniej można wybrać tylko dla kategorii Turniej.").When(x => x.Category != MatchCategory.Tournament, ApplyConditionTo.CurrentValidator);

		RuleFor(x => x.LeagueId)
			.NotNull().WithMessage("Wybierz ligę.").When(x => x.Category == MatchCategory.League, ApplyConditionTo.CurrentValidator)
			.Null().WithMessage("Ligę można wybrać tylko dla kategorii Liga.").When(x => x.Category != MatchCategory.League, ApplyConditionTo.CurrentValidator);
	}

	#endregion
}
