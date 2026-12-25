#region Usings

using FluentValidation;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ApproveKeyMoments;

/// <summary>Bounds what a client may send before anything is computed.</summary>
public class ApproveKeyMomentsCommandValidator : AbstractValidator<ApproveKeyMomentsCommand>
{
	#region Constructors

	/// <summary>Sets up the rules.</summary>
	public ApproveKeyMomentsCommandValidator()
	{
		RuleFor(c => c.Fingerprint)
			.NotEmpty().WithMessage("Brak danych akceptacji.")
			.MaximumLength(64).WithMessage("Nieprawidłowe dane akceptacji.");
		RuleFor(c => c.MomentIds)
			.NotNull().WithMessage("Brak listy momentów.")
			.Must(ids => ids is null || ids.Count <= KeyMomentsBuilder.MaxLosses + KeyMomentsBuilder.MaxGains)
			.WithMessage("Za dużo momentów.");
	}

	#endregion
}
