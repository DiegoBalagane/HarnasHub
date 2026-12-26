using FluentValidation;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Application.Features.Roster.Shared;

namespace HarnasHub.Application.Features.Results.AddResult;

/// <summary>Validation rules for <see cref="AddResultCommand"/>.</summary>
public class AddResultCommandValidator : AbstractValidator<AddResultCommand>
{
	#region Private Fields

	private const int MaxDemoPlayers = 64;

	#endregion

	#region Constructors

	public AddResultCommandValidator()
	{
		RuleFor(x => x.Opponent)
			.NotEmpty().WithMessage("Nazwa rywala jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa rywala może mieć maksymalnie 100 znaków.");

		// Both scores are optional here: a result logged with a demo attached has them computed from its rounds,
		// and a missing score with no usable demo is rejected by the handler (ResultErrors.ScoreRequired), not here.
		// CurrentValidator for the same reason spelled out above the Tournament/League rules below.
		RuleFor(x => x.OurScore)
			.GreaterThanOrEqualTo(0).WithMessage("Wynik nie może być ujemny.").When(x => x.OurScore.HasValue, ApplyConditionTo.CurrentValidator)
			.LessThanOrEqualTo(ResultLimits.MaxScore).WithMessage($"Wynik nie może być większy niż {ResultLimits.MaxScore}.").When(x => x.OurScore.HasValue, ApplyConditionTo.CurrentValidator);
		RuleFor(x => x.OpponentScore)
			.GreaterThanOrEqualTo(0).WithMessage("Wynik nie może być ujemny.").When(x => x.OpponentScore.HasValue, ApplyConditionTo.CurrentValidator)
			.LessThanOrEqualTo(ResultLimits.MaxScore).WithMessage($"Wynik nie może być większy niż {ResultLimits.MaxScore}.").When(x => x.OpponentScore.HasValue, ApplyConditionTo.CurrentValidator);

		RuleFor(x => x.DemoUrl)
			.Must(url => string.IsNullOrWhiteSpace(url) || LinkRules.IsWebLink(url))
			.WithMessage("Link do demki musi być poprawnym adresem URL (http lub https).")
			.MaximumLength(500).WithMessage("Link może mieć maksymalnie 500 znaków.");

		RuleFor(x => x.DemoPlayers)
			.Must(players => players is null || players.Count <= MaxDemoPlayers).WithMessage("Zbyt wielu graczy z demki.");

		// The id is parsed as a number when stats are imported. "0" is what the demo analysis reports for bots.
		RuleForEach(x => x.DemoPlayers)
			.Must(player => player?.SteamId64 is { } id && (id == "0" || SteamId64Format.HasValidShape(id)))
			.WithMessage("SteamID64 gracza z demki to 17-cyfrowy numer.");

		RuleFor(x => x.Category).IsInEnum().WithMessage("Nieprawidłowa kategoria rozgrywki.");

		// .When() defaults to applying retroactively to every validator already in the chain (ApplyConditionTo.AllValidators),
		// so without CurrentValidator here the second .When() would silently override the first one's condition too.
		RuleFor(x => x.TournamentId)
			.NotNull().WithMessage("Wybierz turniej.").When(x => x.Category == MatchCategory.Tournament, ApplyConditionTo.CurrentValidator)
			.Null().WithMessage("Turniej można wybrać tylko dla kategorii Turniej.").When(x => x.Category != MatchCategory.Tournament, ApplyConditionTo.CurrentValidator);

		RuleFor(x => x.LeagueId)
			.NotNull().WithMessage("Wybierz ligę.").When(x => x.Category == MatchCategory.League, ApplyConditionTo.CurrentValidator)
			.Null().WithMessage("Ligę można wybrać tylko dla kategorii Liga.").When(x => x.Category != MatchCategory.League, ApplyConditionTo.CurrentValidator);

		// Only a key the analyse step handed out may come back — never an arbitrary object in the bucket.
		RuleFor(x => x.PendingTimelineKey)
			.Must(MatchTimelineStorage.IsPendingKey).WithMessage("Nieprawidłowy identyfikator osi czasu demki.")
			.When(x => x.PendingTimelineKey is not null);
	}

	#endregion
}
