#region Usings

using FluentValidation;
using HarnasHub.Application.Features.MatchAnalysis.Shared;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.RateInsight;

/// <summary>Validates <see cref="RateInsightCommand"/>.</summary>
public class RateInsightCommandValidator : AbstractValidator<RateInsightCommand>
{
	#region Public Constructors

	/// <summary>Defines the rules.</summary>
	public RateInsightCommandValidator()
	{
		RuleFor(c => c.InsightCode).NotEmpty().WithMessage("Wskaż oceniany wniosek.");
		RuleFor(c => c.Verdict).IsInEnum().WithMessage("Nieznana ocena.");
		RuleFor(c => c.Importance)
			.InclusiveBetween(InsightRatingLimits.MinImportance, InsightRatingLimits.MaxImportance)
			.WithMessage("Ważność to liczba od 1 do 3.");
		RuleFor(c => c.Comment)
			.MaximumLength(InsightRatingLimits.MaxTextLength)
			.WithMessage($"Komentarz może mieć najwyżej {InsightRatingLimits.MaxTextLength} znaków.");
	}

	#endregion
}
