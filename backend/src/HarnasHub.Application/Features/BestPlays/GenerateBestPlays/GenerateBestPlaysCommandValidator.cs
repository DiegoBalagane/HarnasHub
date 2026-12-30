#region Usings

using FluentValidation;
using HarnasHub.Application.Common.Maps;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GenerateBestPlays;

/// <summary>Validation rules for <see cref="GenerateBestPlaysCommand"/>.</summary>
public class GenerateBestPlaysCommandValidator : AbstractValidator<GenerateBestPlaysCommand>
{
	#region Constants

	/// <summary>Most grenades one request may ask for.</summary>
	public const int MaxNades = 20;

	/// <summary>Most tactics one request may ask for.</summary>
	public const int MaxTactics = 10;

	#endregion

	#region Constructors

	/// <summary>Known enums, a map with a verified radar and at least one result asked for.</summary>
	public GenerateBestPlaysCommandValidator()
	{
		RuleFor(x => x.MapName)
			.Cascade(CascadeMode.Stop)
			.IsInEnum().WithMessage("Nieprawidłowa mapa.")
			.Must(map => MapRadarSupport.HasVerifiedRadar(map)).WithMessage("Radar tej mapy nie jest jeszcze sprawdzony");

		RuleFor(x => x.Side).IsInEnum().WithMessage("Nieprawidłowa strona.");

		RuleFor(x => x.RoundKind).IsInEnum().WithMessage("Nieprawidłowy rodzaj rundy.");

		RuleFor(x => x.NadeCount)
			.InclusiveBetween(0, MaxNades).WithMessage($"Liczba granatów musi być z zakresu 0–{MaxNades}.");

		RuleFor(x => x.TacticCount)
			.InclusiveBetween(0, MaxTactics).WithMessage($"Liczba taktyk musi być z zakresu 0–{MaxTactics}.");

		RuleFor(x => x)
			.Must(x => x.NadeCount > 0 || x.TacticCount > 0).WithMessage("Wybierz co najmniej jeden granat lub taktykę.");
	}

	#endregion
}
