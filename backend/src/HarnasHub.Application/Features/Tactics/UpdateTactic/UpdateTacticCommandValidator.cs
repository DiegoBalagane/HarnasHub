using FluentValidation;
using HarnasHub.Application.Features.Tactics.Shared;

namespace HarnasHub.Application.Features.Tactics.UpdateTactic;

/// <summary>Validation rules for <see cref="UpdateTacticCommand"/>.</summary>
public class UpdateTacticCommandValidator : AbstractValidator<UpdateTacticCommand>
{
	#region Constructors

	public UpdateTacticCommandValidator()
	{
		RuleFor(x => x.Economy).IsInEnum().WithMessage("Nieprawidłowy typ ekonomii.");

		RuleFor(x => x.Name)
			.NotEmpty().WithMessage("Nazwa taktyki jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.Note)
			.MaximumLength(500).WithMessage("Notatka może mieć maksymalnie 500 znaków.");

		RuleFor(x => x.Players)
			.NotNull().WithMessage(TacticContentRules.PlayersMessage)
			.SetValidator(new TacticPlayersValidator());

		RuleFor(x => x.Steps)
			.NotNull().WithMessage(TacticContentRules.StepsMessage)
			.SetValidator(new TacticStepsValidator());
	}

	#endregion
}
