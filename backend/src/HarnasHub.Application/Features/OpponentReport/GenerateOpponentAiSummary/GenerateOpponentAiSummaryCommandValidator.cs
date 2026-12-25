#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GenerateOpponentAiSummary;

/// <summary>Validation rules for <see cref="GenerateOpponentAiSummaryCommand"/>.</summary>
public class GenerateOpponentAiSummaryCommandValidator : AbstractValidator<GenerateOpponentAiSummaryCommand>
{
	#region Constructors

	public GenerateOpponentAiSummaryCommandValidator()
	{
		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa przeciwnika jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa przeciwnika może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
