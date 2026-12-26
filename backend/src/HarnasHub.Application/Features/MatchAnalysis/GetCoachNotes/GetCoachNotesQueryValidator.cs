#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetCoachNotes;

/// <summary>Validation rules for <see cref="GetCoachNotesQuery"/>.</summary>
public class GetCoachNotesQueryValidator : AbstractValidator<GetCoachNotesQuery>
{
	#region Constructors

	/// <summary>Requires the match id.</summary>
	public GetCoachNotesQueryValidator()
	{
		RuleFor(x => x.MatchResultId).NotEmpty().WithMessage("Brak identyfikatora meczu.");
	}

	#endregion
}
