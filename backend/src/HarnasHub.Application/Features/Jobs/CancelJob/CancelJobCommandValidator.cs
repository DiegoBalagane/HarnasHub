#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.Jobs.CancelJob;

/// <summary>Validation rules for <see cref="CancelJobCommand"/>.</summary>
public class CancelJobCommandValidator : AbstractValidator<CancelJobCommand>
{
	#region Constructors

	/// <summary>Requires a job id.</summary>
	public CancelJobCommandValidator()
	{
		RuleFor(x => x.JobId).NotEmpty().WithMessage("Brak identyfikatora zadania.");
	}

	#endregion
}
