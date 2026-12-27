#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Reduces one timeline to the little the engine keeps in memory.</summary>
public static class PlayExtractor
{
	#region Private Fields

	private const float TableStepSeconds = 10f;

	// "Just before the throw".
	private const float BeforeThrowSeconds = 0.01f;

	#endregion

	#region Public Methods

	/// <summary>The states of every usable round, sampled every ten seconds.</summary>
	public static IEnumerable<TableRound> TableRounds(IReadOnlyList<RoundStateExtractor.UsableRound> rounds, string seriesKey)
	{
		foreach (var round in rounds)
		{
			var states = new List<RoundState>();
			for (var second = 0f; second < round.Duration; second += TableStepSeconds)
			{
				var state = round.StateAt(second);
				if (state.DecidedTerroristWin is null)
				{
					states.Add(state);
				}
			}

			yield return new TableRound(seriesKey, round.TerroristsWon, states);
		}
	}

	/// <summary>The rounds of <paramref name="side"/>: of both teams when <paramref name="team"/> is null (pro demos),
	/// otherwise only the rounds that team played on that side.</summary>
	public static List<SideRound> SideRounds(
		DemoTimeline timeline,
		IReadOnlyList<RoundStateExtractor.UsableRound> rounds,
		MapSide side,
		IReadOnlySet<long>? team,
		string matchKey,
		string seriesKey)
	{
		var effects = new ThrowEffects(timeline);
		var grenades = timeline.Grenades.ToLookup(g => g.RoundNumber);
		var tracks = timeline.Positions.ToLookup(t => t.RoundNumber);
		var result = new List<SideRound>();

		foreach (var round in rounds)
		{
			if (team is not null && TimelineTeamResolver.OurSide(round.Round, team) != side)
			{
				continue;
			}

			var throws = grenades[round.Number]
				.Where(g => g.ThrowerSide == side
					&& g.SecondsIntoRound < round.Duration
					&& (team is null || (g.ThrowerSteamId64 is { } id && team.Contains(id))))
				.OrderBy(g => g.SecondsIntoRound)
				.ThenBy(g => g.Id)
				.Select(g => ToThrow(g, round, effects))
				.OfType<PlayThrow>()
				.ToList();

			var won = round.TerroristsWon == (side == MapSide.T);
			var plant = round.Plant;
			result.Add(new SideRound(
				matchKey,
				seriesKey,
				round.Number,
				won,
				throws,
				Window(round, side, throws, tracks[round.Number]),
				plant is not null,
				plant is null ? null : Site(plant, timeline.MapName)));
		}

		return result;
	}

	#endregion

	#region Private Methods

	private static PlayThrow? ToThrow(DemoGrenade grenade, RoundStateExtractor.UsableRound round, ThrowEffects effects)
	{
		if (GrenadeLibraryComparer.ToLibraryType(grenade.Type) is not { } type
			|| ToSpot(grenade.Landing) is not { } land
			|| ToSpot(grenade.Throw) is not { } from)
		{
			return null;
		}

		var detonation = grenade.DetonationSecond ?? grenade.SecondsIntoRound + GrenadeLifetimes.DefaultFuseSeconds(grenade.Type);
		var after = detonation + BestPlaysRules.AfterDetonationSeconds;
		var (enemies, mates) = effects.Blinded(grenade);

		return new PlayThrow(
			grenade.Id,
			type,
			grenade.SecondsIntoRound,
			land,
			from,
			grenade.Lineup,
			round.StateAt(Math.Max(0f, grenade.SecondsIntoRound - BeforeThrowSeconds)),
			after >= round.Duration ? null : round.StateAt(after),
			enemies,
			mates,
			effects.Damage(grenade));
	}

	private static Spot? ToSpot(DemoPosition? position) =>
		position is { RadarX: { } x, RadarY: { } y }
			? new Spot(position.WorldX, position.WorldY, position.WorldZ, x, y)
			: null;

	private static PlayWindow? Window(
		RoundStateExtractor.UsableRound round, MapSide side, List<PlayThrow> throws, IEnumerable<DemoPlayerTrack> tracks)
	{
		if (BuyTypeClassifier.IsPistolRound(round.Number))
		{
			return null;
		}

		float start;
		int positionSecond;
		List<PlayThrow> inWindow;
		if (side == MapSide.T)
		{
			var before = throws.Where(t => round.Plant is not { } plant || t.Second < plant.SecondsIntoRound).ToList();
			if (before.Count == 0)
			{
				return null;
			}

			// MaxBy keeps the first of equal counts, so a tie goes to the earliest window.
			start = before.MaxBy(first => before.Count(t => IsWithin(t, first.Second)))!.Second;
			inWindow = before.Where(t => IsWithin(t, start)).ToList();
			positionSecond = (int)MathF.Floor(Math.Max(0f, start));
		}
		else
		{
			start = 0f;
			inWindow = throws.Where(t => t.Second < BestPlaysRules.CounterTerroristWindowSeconds).ToList();
			positionSecond = BestPlaysRules.CounterTerroristPositionSecond;
		}

		var state = round.StateAt(Math.Max(0f, start - BeforeThrowSeconds));
		var (buy, enemyBuy) = side == MapSide.T ? (state.TBuy, state.CtBuy) : (state.CtBuy, state.TBuy);
		var positions = tracks
			.Where(t => t.Side == side && t.Radar is not null)
			.OrderBy(t => t.SteamId64)
			.Select(t => t.At(positionSecond))
			.Where(s => s is { RadarX: not null, RadarY: not null })
			.Select(s => new Spot(s!.WorldX, s.WorldY, s.WorldZ, s.RadarX!.Value, s.RadarY!.Value))
			.ToList();

		return new PlayWindow(state, buy, enemyBuy, inWindow, positions);
	}

	private static bool IsWithin(PlayThrow thrown, float start) =>
		thrown.Second >= start && thrown.Second < start + BestPlaysRules.TerroristWindowSeconds;

	private static string? Site(DemoBombEvent plant, MapName? map) =>
		plant.Site?.ToString()
		?? PlayTexts.Zone(map, plant.Position?.RadarX, plant.Position?.RadarY) switch
		{
			"A" => "A",
			"B" => "B",
			_ => null
		};

	#endregion
}
