using FluentValidation;

namespace HarnasHub.Application.Features.Goals.SetPlayerGoal;

/// <summary>Validation rules for <see cref="SetPlayerGoalCommand"/>.</summary>
public class SetPlayerGoalCommandValidator : AbstractValidator<SetPlayerGoalCommand>
{
	#region Constructors

	public SetPlayerGoalCommandValidator()
	{
		RuleFor(x => x.Metric).IsInEnum().WithMessage("Nieprawidłowa statystyka.");
		RuleFor(x => x.Target).InclusiveBetween(0.01, 300).WithMessage("Próg musi być od 0,01 do 300.");
		RuleFor(x => x.Matches).InclusiveBetween(1, 20).WithMessage("Liczba meczów musi być od 1 do 20.");
	}

	#endregion
}
