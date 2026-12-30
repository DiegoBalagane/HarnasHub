#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>A round turned into the moments, players and grenades of a tactic. <paramref name="Verdicts"/> say for every
/// grenade of the side why it is shown or not.</summary>
public record BuiltRound(
	string Name,
	string? EntryZone,
	IReadOnlyList<PlayPlayerDto> Players,
	IReadOnlyList<PlayStepDto> Steps,
	IReadOnlyList<(PlayThrow Throw, ThrowVerdict Verdict)> Verdicts);

/// <summary>Builds the shown tactic from one real round.</summary>
public static class StepBuilder
{
	#region Public Methods

	/// <summary>The whole round as moments, or null when it has too few of them.</summary>
	public static BuiltRound? Build(
		SideRound round, RoundPhases phases, MapLayout layout, IReadOnlyDictionary<int, ThrowRepetition> repetitions)
	{
		var play = round.Play!;
		var verdicts = round.Throws
			.Select(t => (Throw: t, Verdict: ThrowRelevance.Judge(t, Context(t, play, phases, layout, repetitions))))
			.ToList();
		var relevant = verdicts.Where(v => v.Verdict.Keep).Select(v => v.Throw).ToList();

		var setup = PhaseDetector.SetupSecond(play, phases, relevant.Count > 0 ? relevant[0].Second : null);
		var steps = StepSchedule.Arrange(phases, setup, play.Duration);
		if (steps.Count < (play.Kind.ByFrequency() ? BestPlaysRules.FrequentMinSteps : BestPlaysRules.MinSteps))
		{
			return null;
		}

		var throws = Limit(relevant, steps, repetitions);
		var roles = RoleAssigner.Assign(play, phases, layout, setup, throws.Where(t => IsEntry(steps, t)).ToList());
		var texts = new StepTexts(round, phases, layout, roles, throws);

		return new BuiltRound(
			// A cheap play is its kind of round, so a retake merged with the plant still names it.
			PlayTexts.TacticName(
				play.Side,
				phases,
				play.Kind.ByFrequency() ? [.. steps, .. phases.Starts.Where(s => s.Phase == PlayPhase.Retake)] : steps),
			texts.EntryZone,
			roles.Select(r => new PlayPlayerDto(r.Slot, r.Label, texts.Task(r, setup), r.SuggestedRole)).ToList(),
			steps.Select((step, i) => Step(step, i)).ToList(),
			verdicts);

		PlayStepDto Step(PhaseStart step, int index)
		{
			var next = index + 1 < steps.Count ? steps[index + 1].Second : (int?)null;
			var own = throws.Where(t => StepSchedule.IndexAt(steps, t.Second) == index).ToList();
			var bomb = play.Plant is { At: { } at } plant && step.Second >= MathF.Floor(plant.Second) ? at : null;
			return new PlayStepDto(
				step.Phase,
				step.Second,
				PlayTexts.StepTitle(step, play.Side, phases.Site, phases.Reached),
				texts.Step(step, next, own),
				Fraction(bomb?.RadarX),
				Fraction(bomb?.RadarY),
				roles
					.Select(r => Position(r, play, phases, layout, step.Second, next, index == 0))
					.OfType<PlayPositionDto>()
					.ToList(),
				own.Select(t => Throw(t, play, phases, layout, step.Phase, roles, repetitions)).ToList());
		}
	}

	#endregion

	#region Private Methods

	private static ThrowContext Context(
		PlayThrow thrown,
		RoundPlay play,
		RoundPhases phases,
		MapLayout layout,
		IReadOnlyDictionary<int, ThrowRepetition> repetitions)
	{
		var bomb = BombAt(play, layout, phases, thrown.Second);
		var targets = new List<Spot> { bomb ?? layout.Site(phases.Site)! };
		if (thrown.Second < phases.EntryStart)
		{
			// A cheap CT setup has a handful of grenades all over the map; each of them is a part of it.
			if (play.Side == MapSide.CT && play.Kind.ByFrequency())
			{
				targets.AddRange(new[] { layout.A, layout.B, layout.Mid }.OfType<Spot>());
			}

			// The T side goes through or past mid whatever the target is; the CT side only sometimes takes it.
			if ((play.Side == MapSide.T || phases.Has(PlayPhase.MidControl)) && layout.Mid is { } mid)
			{
				targets.Add(mid);
			}

			// Grenades on the other site are the fake itself.
			if (play.Side == MapSide.T
				&& phases.Starts.FirstOrDefault(s => s.Phase == PlayPhase.Rotation) is { } turned
				&& thrown.Second < turned.Second
				&& layout.Site(phases.Site == DemoBombSite.A ? DemoBombSite.B : DemoBombSite.A) is { } other)
			{
				targets.Add(other);
			}
		}

		return new ThrowContext(
			play.Duration,
			targets,
			bomb,
			repetitions.GetValueOrDefault(thrown.Id))
		{
			Cheap = play.Kind.ByFrequency()
		};
	}

	private static Spot? BombAt(RoundPlay play, MapLayout layout, RoundPhases phases, float second) =>
		play.Plant is { } plant && second >= plant.Second ? plant.At ?? layout.Site(phases.Site) : null;

	private static bool IsEntry(IReadOnlyList<PhaseStart> steps, PlayThrow thrown) =>
		steps[StepSchedule.IndexAt(steps, thrown.Second)].Phase is PlayPhase.ExecuteA or PlayPhase.ExecuteB or PlayPhase.Hold;

	// The entry first, then what repeats most, then what did most.
	private static List<PlayThrow> Limit(
		IReadOnlyList<PlayThrow> throws, IReadOnlyList<PhaseStart> steps, IReadOnlyDictionary<int, ThrowRepetition> repetitions) =>
		throws
			.OrderByDescending(t => IsEntry(steps, t))
			.ThenByDescending(t => repetitions.GetValueOrDefault(t.Id)?.Share ?? 0d)
			.ThenByDescending(ThrowRelevance.Effect)
			.ThenBy(t => t.Second)
			.GroupBy(t => StepSchedule.IndexAt(steps, t.Second))
			.SelectMany(step => step.Take(BestPlaysRules.MaxStepThrows))
			.OrderByDescending(t => IsEntry(steps, t))
			.ThenByDescending(t => repetitions.GetValueOrDefault(t.Id)?.Share ?? 0d)
			.ThenByDescending(ThrowRelevance.Effect)
			.ThenBy(t => t.Second)
			.Take(BestPlaysRules.MaxTacticThrows)
			.OrderBy(t => t.Second)
			.ThenBy(t => t.Id)
			.ToList();

	private static PlayPositionDto? Position(
		PlayerRole role, RoundPlay play, RoundPhases phases, MapLayout layout, int second, int? next, bool isFirst)
	{
		var player = play.Team.First(p => p.Id == role.PlayerId);
		if (player.At(second) is not { } start)
		{
			return null;
		}

		if (next is not { } until)
		{
			return new PlayPositionDto(role.Slot, Fraction(start.RadarX)!.Value, Fraction(start.RadarY)!.Value, [], false, null);
		}

		var walked = Enumerable.Range(second, until - second + 1).Select(player.At).OfType<Spot>().ToList();
		var end = player.At(until);
		// Someone who dies on the way has no place in the next step, so the last point seen belongs to the path.
		var path = PathSimplifier.Between(walked, end is null ? BestPlaysRules.MaxPathPoints - 1 : BestPlaysRules.MaxPathPoints);
		if (end is null && walked.Count > 1)
		{
			path.Add(walked[^1]);
		}

		var rotates = !isFirst
			&& end is not null
			&& Rotates(role, play, phases, layout, second, start, end)
			&& walked.Zip(walked.Skip(1), (a, b) => a.DistanceTo(b)).Sum() >= BestPlaysRules.RotationDistance;

		return new PlayPositionDto(
			role.Slot,
			Fraction(start.RadarX)!.Value,
			Fraction(start.RadarY)!.Value,
			path.SelectMany(p => new[] { Fraction(p.RadarX)!.Value, Fraction(p.RadarY)!.Value }).ToList(),
			rotates,
			rotates ? $"Przechodzi na {(layout.Area(end!) is MapArea.Mid ? "mid" : layout.Area(end!))}." : null);
	}

	// Changing the part of the map towards the target. Going from mid to the site is how the T side attacks, so for them
	// only leaving the other site or joining as the lurker counts, and nothing after the plant.
	private static bool Rotates(
		PlayerRole role, RoundPlay play, RoundPhases phases, MapLayout layout, int second, Spot start, Spot end)
	{
		var target = layout.Site(phases.Site)!;
		if (layout.Area(start) is not { } from
			|| layout.Area(end) is not { } to
			|| from == to
			|| target.DistanceTo(start) - target.DistanceTo(end) < BestPlaysRules.RotationApproach)
		{
			return false;
		}

		return play.Side == MapSide.CT
			|| ((play.Plant is null || second < play.Plant.Second)
				&& (role.Role == PlayRole.Lurk || (from != MapArea.Mid && to != MapArea.Mid)));
	}

	private static PlayThrowDto Throw(
		PlayThrow thrown,
		RoundPlay play,
		RoundPhases phases,
		MapLayout layout,
		PlayPhase phase,
		IReadOnlyList<PlayerRole> roles,
		IReadOnlyDictionary<int, ThrowRepetition> repetitions)
	{
		var moment = phase switch
		{
			PlayPhase.MidControl when layout.OnMid(thrown.Land) => ThrowMoment.MidControl,
			PlayPhase.ExecuteA or PlayPhase.ExecuteB => ThrowMoment.Entry,
			PlayPhase.Setup or PlayPhase.Hold when play.Side == MapSide.CT => ThrowMoment.Defence,
			_ => ThrowMoment.Other
		};
		return new PlayThrowDto(
			roles.First(r => r.PlayerId == thrown.ThrowerId).Slot,
			thrown.Type,
			Fraction(thrown.From.RadarX)!.Value,
			Fraction(thrown.From.RadarY)!.Value,
			Fraction(thrown.Land.RadarX)!.Value,
			Fraction(thrown.Land.RadarY)!.Value,
			MathF.Floor(thrown.Second * 10f) / 10f,
			ThrowPurpose.Describe(
				thrown.Type,
				play.Side,
				thrown.Land,
				layout,
				moment,
				phases.Site,
				BombAt(play, layout, phases, thrown.Second),
				roles.FirstOrDefault(r => r.PlayerId == thrown.FlashKillerId)?.Label),
			ThrowSelection.Lineup(thrown),
			repetitions.TryGetValue(thrown.Id, out var repetition) ? Math.Round(repetition.Share, 2) : null,
			PlayTexts.Effect(thrown));
	}

	// A saved tactic accepts nothing outside the radar image.
	private static float? Fraction(float? value) => value is { } v ? Math.Clamp(v, 0f, 1f) : null;

	#endregion
}
