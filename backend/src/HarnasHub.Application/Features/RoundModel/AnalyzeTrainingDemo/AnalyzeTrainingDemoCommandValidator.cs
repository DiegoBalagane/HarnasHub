#region Usings

using FluentValidation;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.RoundModel.Shared;

#endregion

namespace HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;

/// <summary>Validation rules for <see cref="AnalyzeTrainingDemoCommand"/>.</summary>
public class AnalyzeTrainingDemoCommandValidator : AbstractValidator<AnalyzeTrainingDemoCommand>
{
	#region Constructors

	/// <summary>Only a key the presigned demo upload hands out is accepted, so no other object can be read or deleted.</summary>
	public AnalyzeTrainingDemoCommandValidator()
	{
		RuleFor(x => x.ObjectKey)
			.NotEmpty().WithMessage("Brak identyfikatora wgranej demki.")
			.Must(StorageKeys.IsDemo).WithMessage("Nieprawidłowy identyfikator demki.");
		RuleFor(x => x.PlayedAtUtc).MatchDate();
		RuleFor(x => x.Source).DemoSource();
		RuleFor(x => x.FileName).MaximumLength(200).WithMessage("Nazwa pliku może mieć maksymalnie 200 znaków.");
	}

	#endregion
}
