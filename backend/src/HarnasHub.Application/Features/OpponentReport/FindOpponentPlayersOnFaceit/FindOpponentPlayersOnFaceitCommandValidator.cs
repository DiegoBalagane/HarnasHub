#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.FindOpponentPlayersOnFaceit;

/// <summary>Validation rules for <see cref="FindOpponentPlayersOnFaceitCommand"/>.</summary>
public class FindOpponentPlayersOnFaceitCommandValidator : AbstractValidator<FindOpponentPlayersOnFaceitCommand>
{
	#region Constructors

	public FindOpponentPlayersOnFaceitCommandValidator()
	{
		RuleFor(x => x.OpponentName)
			.NotEmpty().WithMessage("Nazwa przeciwnika jest wymagana.")
			.MaximumLength(100).WithMessage("Nazwa przeciwnika może mieć maksymalnie 100 znaków.");
	}

	#endregion
}
