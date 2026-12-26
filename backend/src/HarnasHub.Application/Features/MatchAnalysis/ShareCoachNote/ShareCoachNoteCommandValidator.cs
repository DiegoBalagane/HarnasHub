#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ShareCoachNote;

/// <summary>Validation rules for <see cref="ShareCoachNoteCommand"/>.</summary>
public class ShareCoachNoteCommandValidator : AbstractValidator<ShareCoachNoteCommand>
{
	#region Constructors

	/// <summary>Requires both ids.</summary>
	public ShareCoachNoteCommandValidator()
	{
		RuleFor(x => x.MatchResultId).NotEmpty().WithMessage("Brak identyfikatora meczu.");
		RuleFor(x => x.RatingId).NotEmpty().WithMessage("Brak identyfikatora wniosku.");
	}

	#endregion
}
