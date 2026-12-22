#region Usings

using FluentValidation;
using HarnasHub.Application.Features.MatchAnalysis.Shared;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;

/// <summary>Validates <see cref="AddMissedInsightCommand"/>.</summary>
public class AddMissedInsightCommandValidator : AbstractValidator<AddMissedInsightCommand>
{
	#region Public Constructors

	/// <summary>Defines the rules.</summary>
	public AddMissedInsightCommandValidator()
	{
		RuleFor(c => c.Text)
			.NotEmpty().WithMessage("Opisz wniosek.")
			.MaximumLength(InsightRatingLimits.MaxTextLength)
			.WithMessage($"Wniosek może mieć najwyżej {InsightRatingLimits.MaxTextLength} znaków.");
		RuleFor(c => c.Importance)
			.InclusiveBetween(InsightRatingLimits.MinImportance, InsightRatingLimits.MaxImportance)
			.WithMessage("Ważność to liczba od 1 do 3.");
	}

	#endregion
}
