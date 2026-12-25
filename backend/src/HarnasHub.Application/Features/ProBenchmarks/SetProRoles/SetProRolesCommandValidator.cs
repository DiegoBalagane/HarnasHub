#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.SetProRoles;

/// <summary>Validation rules for <see cref="SetProRolesCommand"/>.</summary>
public class SetProRolesCommandValidator : AbstractValidator<SetProRolesCommand>
{
	#region Public Fields

	/// <summary>Longest role file accepted, in characters.</summary>
	public const int MaxLength = 100_000;

	#endregion

	#region Constructors

	/// <summary>Only the size; the content is checked while parsing.</summary>
	public SetProRolesCommandValidator()
	{
		RuleFor(x => x.Content)
			.NotEmpty().WithMessage("Wybierz plik ról.")
			.MaximumLength(MaxLength).WithMessage("Plik ról jest za duży.");
	}

	#endregion
}
