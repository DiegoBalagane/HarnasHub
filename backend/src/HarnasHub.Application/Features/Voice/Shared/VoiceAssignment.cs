using ErrorOr;
using FluentValidation;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Rules of the "who is this?" choice: a team member or a typed name, never both; neither means automatic.</summary>
public static class VoiceAssignment
{
	#region Public Fields

	public const int MaxAliasLength = 50;

	#endregion

	#region Public Methods

	/// <summary>The typed name as it is stored: trimmed, empty means none.</summary>
	public static string? CleanAlias(string? alias) => string.IsNullOrWhiteSpace(alias) ? null : alias.Trim();

	/// <summary>Fails unless <paramref name="userId"/> is null or belongs to a team member.</summary>
	public static async Task<ErrorOr<Success>> CheckMemberAsync(
		IApplicationDbContext dbContext, Guid? userId, CancellationToken cancellationToken) =>
		userId is { } id && !await dbContext.Users.AnyAsync(u => u.Id == id && u.AccessLevel != AccessLevel.Guest, cancellationToken)
			? VoiceErrors.UnknownPerson
			: Result.Success;

	/// <summary>Shared validation of the two assignment commands.</summary>
	public static void AddAssignmentRules<T>(
		this AbstractValidator<T> validator, Func<T, Guid?> userId, Func<T, string?> alias)
	{
		validator.RuleFor(x => x)
			.Must(x => userId(x) is null || CleanAlias(alias(x)) is null)
			.WithMessage("Wybierz osobę z drużyny albo wpisz nazwę, nie oba naraz.")
			.OverridePropertyName("UserId");
		validator.RuleFor(x => x)
			.Must(x => (CleanAlias(alias(x))?.Length ?? 0) <= MaxAliasLength)
			.WithMessage($"Nazwa może mieć najwyżej {MaxAliasLength} znaków.")
			.OverridePropertyName("Alias");
	}

	#endregion
}
