using FluentValidation;
using HarnasHub.Application.Features.OpponentReport.Shared;

namespace HarnasHub.Application.Features.OpponentReport.PreviewFaceitLink;

/// <summary>Validation rules for <see cref="PreviewFaceitLinkQuery"/>.</summary>
public class PreviewFaceitLinkQueryValidator : AbstractValidator<PreviewFaceitLinkQuery>
{
	#region Constructors

	public PreviewFaceitLinkQueryValidator()
	{
		RuleFor(x => x.Source)
			.MaximumLength(1000).WithMessage("Wklejony tekst może mieć maksymalnie 1000 znaków.")
			.Must(source => FaceitLinkParser.Parse(source) is not null)
			.WithMessage("Nie rozpoznano linku FACEIT.");
	}

	#endregion
}
