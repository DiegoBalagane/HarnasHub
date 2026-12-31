using FluentValidation;

namespace HarnasHub.Application.Features.PlaybookRules.SetPlaybookRule;

/// <summary>Validation rules for <see cref="SetPlaybookRuleCommand"/>.</summary>
public class SetPlaybookRuleCommandValidator : AbstractValidator<SetPlaybookRuleCommand>
{
	#region Constructors

	public SetPlaybookRuleCommandValidator()
	{
		RuleFor(x => x.MapName).IsInEnum().WithMessage("Nieprawidłowa mapa.");

		RuleFor(x => x.Topic).IsInEnum().WithMessage("Nieprawidłowy temat zasady.");

		RuleFor(x => x.Text).MaximumLength(1000).WithMessage("Zasada może mieć maksymalnie 1000 znaków.");
	}

	#endregion
}
