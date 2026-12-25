#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>Validation rules for what the manager types in about a demo.</summary>
public static class TrainingDemoRules
{
	#region Private Fields

	// CS2 came out in 2023; anything earlier is a typo.
	private static readonly DateTime Earliest = new(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	#endregion

	#region Public Methods

	/// <summary>A UTC match date between 2023 and tomorrow.</summary>
	public static IRuleBuilderOptions<T, DateTime> MatchDate<T>(this IRuleBuilder<T, DateTime> rule) => rule
		.Must(date => date.Kind == DateTimeKind.Utc && date >= Earliest && date <= DateTime.UtcNow.AddDays(1))
		.WithMessage("Podaj datę meczu od 2023 roku do dzisiaj.");

	/// <summary>Where the demo came from, up to 100 characters.</summary>
	public static IRuleBuilderOptions<T, string> DemoSource<T>(this IRuleBuilder<T, string> rule) => rule
		.NotEmpty().WithMessage("Podaj źródło demki.")
		.MaximumLength(100).WithMessage("Źródło może mieć maksymalnie 100 znaków.");

	#endregion
}
