using FluentValidation;

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentReport;

/// <summary>Validation rules for <see cref="GetOpponentReportQuery"/>.</summary>
public class GetOpponentReportQueryValidator : AbstractValidator<GetOpponentReportQuery>
{
	#region Constructors

	public GetOpponentReportQueryValidator()
	{
		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa rywala jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa rywala może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
