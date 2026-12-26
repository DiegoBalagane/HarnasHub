using FluentValidation;

namespace HarnasHub.Application.Features.OpponentManagement.RenameOpponent;

/// <summary>Validation rules for <see cref="RenameOpponentCommand"/>; the 100-character cap matches the name columns.</summary>
public class RenameOpponentCommandValidator : AbstractValidator<RenameOpponentCommand>
{
	#region Constructors

	public RenameOpponentCommandValidator()
	{
		RuleFor(x => x.From)
			.NotEmpty().WithMessage("Nazwa rywala jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa rywala może mieć maksymalnie 100 znaków.");

		RuleFor(x => x.To)
			.NotEmpty().WithMessage("Nowa nazwa rywala jest wymagana.")
			.MaximumLength(100).WithMessage("Nowa nazwa rywala może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
