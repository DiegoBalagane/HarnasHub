#region Usings

using FluentValidation;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Limits and validators of a tactic's players and steps, used when it is created and when it is saved.</summary>
public static class TacticContentRules
{
	#region Constants

	public const int PlayerCount = 5;
	public const int MaxSteps = 20;
	public const int MaxLabelLength = 40;
	public const int MaxTitleLength = 80;
	public const int MaxPathValues = 24;
	public const int MaxThrowsPerStep = 10;
	public const int MaxThrows = 40;
	public const int MaxPoints = 100;
	public const int MaxSecond = 200;
	public const int MaxPurposeLength = 200;

	public const string PlayersMessage = "Taktyka musi mieć pięciu graczy.";
	public const string StepsMessage = "Taktyka może mieć od 1 do 20 momentów.";

	#endregion
}

/// <summary>Exactly five players in slots 1–5.</summary>
public class TacticPlayersValidator : AbstractValidator<List<TacticPlayerDto>>
{
	#region Constructors

	public TacticPlayersValidator()
	{
		RuleFor(x => x)
			.Must(players => players.Count == TacticContentRules.PlayerCount
				&& players.All(p => p is not null)
				&& players.Select(p => p.Slot).Order().SequenceEqual(Enumerable.Range(1, TacticContentRules.PlayerCount)))
			.WithName("Players")
			.WithMessage(TacticContentRules.PlayersMessage);

		RuleForEach(x => x).ChildRules(player =>
		{
			player.RuleFor(p => p.Label)
				.MaximumLength(TacticContentRules.MaxLabelLength).WithMessage("Nazwa gracza może mieć maksymalnie 40 znaków.");
			player.RuleFor(p => p.Task).MaximumLength(300).WithMessage("Zadanie może mieć maksymalnie 300 znaków.");
			player.RuleFor(p => p.AssignedRole).IsInEnum().WithMessage("Nieprawidłowa rola.");
			player.RuleFor(p => p.AssignedRole)
				.Null().When(p => p.AssignedUserId is not null)
				.WithMessage("Gracz może mieć przypisaną osobę albo rolę, nie obie naraz.");
		});
	}

	#endregion
}

/// <summary>1–20 steps in time order with their positions, throws and points.</summary>
public class TacticStepsValidator : AbstractValidator<List<TacticStepDto>>
{
	#region Constructors

	public TacticStepsValidator()
	{
		RuleFor(x => x)
			.Must(steps => steps.Count is >= 1 and <= TacticContentRules.MaxSteps && steps.All(s => s is not null))
			.WithName("Steps")
			.WithMessage(TacticContentRules.StepsMessage);

		RuleFor(x => x)
			.Must(steps =>
			{
				var seconds = steps.Where(s => s?.Second is not null).Select(s => s.Second!.Value).ToList();
				return seconds.SequenceEqual(seconds.Order());
			})
			.WithName("Steps")
			.WithMessage("Moment nie może być wcześniejszy niż poprzedni.");

		RuleFor(x => x)
			.Must(steps => steps.Sum(s => s?.Throws.Count ?? 0) <= TacticContentRules.MaxThrows)
			.WithName("Steps")
			.WithMessage("Za dużo rzutów w taktyce.");

		RuleFor(x => x)
			.Must(steps => steps.Sum(s => s?.Points.Count ?? 0) <= TacticContentRules.MaxPoints)
			.WithName("Steps")
			.WithMessage($"Taktyka może mieć maksymalnie {TacticContentRules.MaxPoints} punktów.");

		RuleForEach(x => x).SetValidator(new TacticStepValidator());
	}

	#endregion
}

/// <summary>One step with everything in it.</summary>
public class TacticStepValidator : AbstractValidator<TacticStepDto>
{
	#region Constructors

	public TacticStepValidator()
	{
		RuleFor(s => s.Phase).IsInEnum().WithMessage("Nieprawidłowa faza.");
		RuleFor(s => s.Title)
			.NotEmpty().WithMessage("Moment musi mieć tytuł.")
			.MaximumLength(TacticContentRules.MaxTitleLength).WithMessage("Tytuł momentu może mieć maksymalnie 80 znaków.");
		RuleFor(s => s.Description).MaximumLength(500).WithMessage("Opis momentu może mieć maksymalnie 500 znaków.");
		RuleFor(s => s.Second)
			.InclusiveBetween(0, TacticContentRules.MaxSecond).WithMessage("Czas momentu musi mieścić się w czasie rundy.");
		RuleFor(s => s.BombX).InclusiveBetween(0f, 1f).WithMessage("Pozycja bomby musi mieścić się w zakresie mapy.");
		RuleFor(s => s.BombY).InclusiveBetween(0f, 1f).WithMessage("Pozycja bomby musi mieścić się w zakresie mapy.");
		RuleFor(s => s)
			.Must(s => s.BombX is null == s.BombY is null)
			.WithName("Bomb").WithMessage("Bomba potrzebuje obu współrzędnych.");

		RuleFor(s => s.Positions)
			.Must(p => p.All(x => x is not null) && p.Select(x => x.Slot).Distinct().Count() == p.Count)
			.WithMessage("Gracz może mieć jedną pozycję w momencie.");
		RuleForEach(s => s.Positions).ChildRules(position =>
		{
			position.RuleFor(p => p.Slot)
				.InclusiveBetween(1, TacticContentRules.PlayerCount).WithMessage("Nieprawidłowy numer gracza.");
			position.RuleFor(p => p.X).InclusiveBetween(0f, 1f).WithMessage("Pozycja X musi mieścić się w zakresie mapy.");
			position.RuleFor(p => p.Y).InclusiveBetween(0f, 1f).WithMessage("Pozycja Y musi mieścić się w zakresie mapy.");
			position.RuleFor(p => p.Path)
				.Must(path => path.Count % 2 == 0 && path.Count <= TacticContentRules.MaxPathValues)
				.WithMessage("Droga gracza ma za dużo punktów.");
			position.RuleForEach(p => p.Path).InclusiveBetween(0f, 1f).WithMessage("Droga gracza musi mieścić się w zakresie mapy.");
			position.RuleFor(p => p.Note).MaximumLength(200).WithMessage("Notatka gracza może mieć maksymalnie 200 znaków.");
		});

		RuleFor(s => s.Throws)
			.Must(t => t.Count <= TacticContentRules.MaxThrowsPerStep && t.All(x => x is not null))
			.WithMessage("Za dużo rzutów w taktyce.");
		RuleForEach(s => s.Throws).ChildRules(grenade =>
		{
			grenade.RuleFor(t => t.Slot)
				.InclusiveBetween(1, TacticContentRules.PlayerCount).WithMessage("Nieprawidłowy numer gracza.");
			grenade.RuleFor(t => t.Type).IsInEnum().WithMessage("Nieprawidłowy typ granatu.");
			grenade.RuleFor(t => t.ThrowX).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
			grenade.RuleFor(t => t.ThrowY).InclusiveBetween(0f, 1f).WithMessage("Pozycja rzutu musi mieścić się w zakresie mapy.");
			grenade.RuleFor(t => t)
				.Must(t => t.ThrowX is null == t.ThrowY is null)
				.WithName("Throw").WithMessage("Miejsce rzutu potrzebuje obu współrzędnych.");
			grenade.RuleFor(t => t.LandX).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
			grenade.RuleFor(t => t.LandY).InclusiveBetween(0f, 1f).WithMessage("Pozycja lądowania musi mieścić się w zakresie mapy.");
			grenade.RuleFor(t => t.Second)
				.InclusiveBetween(0f, TacticContentRules.MaxSecond).WithMessage("Czas rzutu musi mieścić się w czasie rundy.");
			grenade.RuleFor(t => t.Purpose)
				.MaximumLength(TacticContentRules.MaxPurposeLength).WithMessage("Cel rzutu może mieć maksymalnie 200 znaków.");
			grenade.RuleFor(t => t.Lineup!).ChildRules(lineup =>
			{
				lineup.RuleFor(l => l.Movement).IsInEnum().WithMessage("Nieprawidłowy sposób rzutu.");
				lineup.RuleFor(l => l.ApproachX).InclusiveBetween(0f, 1f).WithMessage("Start nabiegu musi mieścić się w zakresie mapy.");
				lineup.RuleFor(l => l.ApproachY).InclusiveBetween(0f, 1f).WithMessage("Start nabiegu musi mieścić się w zakresie mapy.");
				lineup.RuleFor(l => l)
					.Must(l => l.ApproachX is null == l.ApproachY is null)
					.WithName("Approach").WithMessage("Start nabiegu potrzebuje obu współrzędnych.");
			}).When(t => t.Lineup is not null);
		});

		RuleFor(s => s.Points).Must(p => p.All(x => x is not null)).WithMessage("Punkt nie może być pusty.");
		RuleForEach(s => s.Points).ChildRules(point =>
		{
			point.RuleFor(p => p.X).InclusiveBetween(0f, 1f).WithMessage("Pozycja X musi mieścić się w zakresie mapy.");
			point.RuleFor(p => p.Y).InclusiveBetween(0f, 1f).WithMessage("Pozycja Y musi mieścić się w zakresie mapy.");
			point.RuleFor(p => p.Description).MaximumLength(300).WithMessage("Opis punktu może mieć maksymalnie 300 znaków.");
			point.RuleFor(p => p.AssignedRole).IsInEnum().WithMessage("Nieprawidłowa rola.");
			point.RuleFor(p => p.AssignedRole)
				.Null().When(p => p.AssignedUserId is not null).WithMessage("Punkt może być dla gracza albo dla roli, nie obu naraz.");
		});
	}

	#endregion
}
