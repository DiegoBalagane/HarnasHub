#region Usings

using FluentValidation;
using HarnasHub.Application.Features.Nades.Shared;

#endregion

namespace HarnasHub.Application.Features.Nades.UpdateNade;

/// <summary>Validation rules for <see cref="UpdateNadeCommand"/>.</summary>
public class UpdateNadeCommandValidator : AbstractValidator<UpdateNadeCommand>
{
	#region Constructors

	public UpdateNadeCommandValidator()
	{
		RuleFor(x => x.Type).IsInEnum().WithMessage("Nieprawidłowy typ granatu.");

		RuleFor(x => x.Side).IsInEnum().WithMessage("Nieprawidłowa strona.");

		RuleFor(x => x.Title).NadeTitle();

		RuleFor(x => x.YoutubeUrl).NadeVideoLink();
	}

	#endregion
}
