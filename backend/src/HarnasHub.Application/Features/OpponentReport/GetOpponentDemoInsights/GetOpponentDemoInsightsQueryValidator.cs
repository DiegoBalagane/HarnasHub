#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentDemoInsights;

/// <summary>Validation rules for <see cref="GetOpponentDemoInsightsQuery"/>.</summary>
public class GetOpponentDemoInsightsQueryValidator : AbstractValidator<GetOpponentDemoInsightsQuery>
{
	#region Constructors

	public GetOpponentDemoInsightsQueryValidator()
	{
		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa przeciwnika jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa przeciwnika może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
