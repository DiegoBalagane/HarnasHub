#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentAiSummary;

/// <summary>Validation rules for <see cref="GetOpponentAiSummaryQuery"/>.</summary>
public class GetOpponentAiSummaryQueryValidator : AbstractValidator<GetOpponentAiSummaryQuery>
{
	#region Constructors

	public GetOpponentAiSummaryQueryValidator()
	{
		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa przeciwnika jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa przeciwnika może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
