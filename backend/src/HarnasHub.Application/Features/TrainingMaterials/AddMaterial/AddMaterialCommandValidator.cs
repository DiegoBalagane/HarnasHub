using FluentValidation;
using HarnasHub.Application.Common;

namespace HarnasHub.Application.Features.TrainingMaterials.AddMaterial;

/// <summary>Validation rules for <see cref="AddMaterialCommand"/>.</summary>
public class AddMaterialCommandValidator : AbstractValidator<AddMaterialCommand>
{
	#region Constructors

	public AddMaterialCommandValidator()
	{
		RuleFor(x => x.Title)
			.NotEmpty().WithMessage("Tytuł jest wymagany.")
			.MaximumLength(150).WithMessage("Tytuł może mieć maksymalnie 150 znaków.");

		RuleFor(x => x.Url)
			.NotEmpty().WithMessage("Link jest wymagany.")
			.Must(url => LinkRules.IsWebLink(url))
			.WithMessage("Link musi być poprawnym adresem URL (http lub https).")
			.MaximumLength(500).WithMessage("Link może mieć maksymalnie 500 znaków.");
	}

	#endregion
}
