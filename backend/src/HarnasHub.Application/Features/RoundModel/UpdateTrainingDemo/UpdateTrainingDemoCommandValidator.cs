#region Usings

using FluentValidation;
using HarnasHub.Application.Features.RoundModel.Shared;

#endregion

namespace HarnasHub.Application.Features.RoundModel.UpdateTrainingDemo;

/// <summary>Validation rules for <see cref="UpdateTrainingDemoCommand"/>.</summary>
public class UpdateTrainingDemoCommandValidator : AbstractValidator<UpdateTrainingDemoCommand>
{
	#region Constructors

	/// <summary>The same rules as when the demo was uploaded.</summary>
	public UpdateTrainingDemoCommandValidator()
	{
		RuleFor(x => x.PlayedAtUtc).MatchDate();
		RuleFor(x => x.Source).DemoSource();
	}

	#endregion
}
