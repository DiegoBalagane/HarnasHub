using FluentValidation;

namespace HarnasHub.Application.Features.Nades.SetNadeSkill;

/// <summary>Validation rules for <see cref="SetNadeSkillCommand"/>.</summary>
public class SetNadeSkillCommandValidator : AbstractValidator<SetNadeSkillCommand>
{
	#region Constructors

	public SetNadeSkillCommandValidator()
	{
		RuleFor(x => x.Level).IsInEnum().WithMessage("Nieprawidłowy poziom.");
	}

	#endregion
}
