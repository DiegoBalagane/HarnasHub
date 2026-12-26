using FluentValidation;
using HarnasHub.Application.Features.Nades.Shared;

namespace HarnasHub.Application.Features.Nades.AddNade;

/// <summary>Validation rules for <see cref="AddNadeCommand"/>.</summary>
public class AddNadeCommandValidator : AbstractValidator<AddNadeCommand>
{
	#region Constructors

	public AddNadeCommandValidator()
	{
		RuleFor(x => x.MapName).IsInEnum().WithMessage("Nieprawidłowa mapa.");

		RuleFor(x => x.Type).IsInEnum().WithMessage("Nieprawidłowy typ granatu.");

		RuleFor(x => x.Side).IsInEnum().WithMessage("Nieprawidłowa strona.");

		RuleFor(x => x.Title).NadeTitle();

		RuleFor(x => x.YoutubeUrl).NadeVideoLink();
	}

	#endregion
}
