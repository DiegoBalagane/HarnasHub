using FluentValidation;

namespace HarnasHub.Application.Features.RoundComments.AddRoundComment;

/// <summary>Validates <see cref="AddRoundCommentCommand"/>.</summary>
public class AddRoundCommentValidator : AbstractValidator<AddRoundCommentCommand>
{
	#region Constructors

	public AddRoundCommentValidator()
	{
		RuleFor(c => c.RoundNumber).InclusiveBetween(1, 100).WithMessage("Nieprawidłowy numer rundy.");
		RuleFor(c => c.Text)
			.NotEmpty().WithMessage("Wpisz treść komentarza.")
			.MaximumLength(500).WithMessage("Komentarz może mieć najwyżej 500 znaków.");
	}

	#endregion
}
