#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>Pure selection of a match's key moments from the model's estimate of each round state, always from our team's
/// point of view. The texts describe how the chance changed, never who was at fault.</summary>
public static class KeyMomentsBuilder
{
	#region Public Fields

	/// <summary>Most moments that lowered our chance.</summary>
	public const int MaxLosses = 3;

	/// <summary>Most moments that raised our chance.</summary>
	public const int MaxGains = 2;

	/// <summary>A lost round counts as winnable when our chance reached this value.</summary>
	public const double WinnableChance = 0.75;

	#endregion

	#region Public Methods

	/// <summary>Builds the moments of <paramref name="timeline"/> (exclusions already applied), with at most one moment per
	/// round. <paramref name="terroristWinChance"/> is the model's estimate for the T side.</summary>
	public static KeyMomentsAnalysis Build(
		DemoTimeline timeline, IReadOnlySet<long> ourTeam, Func<RoundState, double> terroristWinChance)
	{
		var rounds = timeline.Rounds.ToDictionary(r => r.Number);
		var kills = timeline.Kills.ToLookup(k => k.RoundNumber);
		var candidates = new List<Candidate>();
		var winnable = new List<int>();
		var untraded = new List<UntradedDeath>();
		var rated = 0;

		foreach (var round in RoundStateExtractor.Extract(timeline))
		{
			if (TimelineTeamResolver.OurSide(rounds[round.RoundNumber], ourTeam) is not { } side)
			{
				continue;
			}

			rated++;
			var chances = round.Moments
				.Select(m => side == MapSide.T ? terroristWinChance(m.State) : 1 - terroristWinChance(m.State))
				.ToList();

			if (round.TerroristsWon != (side == MapSide.T) && chances.Max() >= WinnableChance)
			{
				winnable.Add(round.RoundNumber);
			}

			var enemyKills = kills[round.RoundNumber]
				.Where(k => k.Killer is not null && !k.IsTeamKill)
				.OrderBy(k => k.SecondsIntoRound)
				.ToList();

			for (var i = 1; i < round.Moments.Count; i++)
			{
				var moment = round.Moments[i];
				var id = $"r{round.RoundNumber}-{i}";
				var isUntraded = moment.Kill is { Killer: not null, IsTeamKill: false } kill
					&& ourTeam.Contains(kill.Victim.SteamId64)
					&& TradeAnalyzer.FindAvenger(enemyKills, kill) is null;

				if (isUntraded)
				{
					untraded.Add(new UntradedDeath(id, Math.Max(0, chances[i - 1] - chances[i])));
				}

				if (Percent(chances[i - 1]) != Percent(chances[i]))
				{
					candidates.Add(new Candidate(
						id, round.RoundNumber, chances[i] - chances[i - 1],
						Describe(id, round.RoundNumber, moment, round.Moments[i - 1].State, side, ourTeam, isUntraded, chances[i - 1], chances[i])));
				}
			}
		}

		return new KeyMomentsAnalysis(Select(candidates), winnable, untraded, rated);
	}

	#endregion

	#region Private Methods

	// Losses are picked first; a round already used by a loss gives no gain.
	private static List<KeyMomentDto> Select(List<Candidate> candidates)
	{
		var used = new HashSet<int>();
		return Take(candidates.Where(c => c.Change < 0).OrderBy(c => c.Change), MaxLosses, used)
			.Concat(Take(candidates.Where(c => c.Change > 0).OrderByDescending(c => c.Change), MaxGains, used))
			.ToList();
	}

	private static List<KeyMomentDto> Take(IOrderedEnumerable<Candidate> ordered, int limit, HashSet<int> used)
	{
		var taken = new List<KeyMomentDto>();
		foreach (var candidate in ordered.ThenBy(c => c.RoundNumber))
		{
			if (taken.Count < limit && used.Add(candidate.RoundNumber))
			{
				taken.Add(candidate.Moment);
			}
		}

		return taken;
	}

	private static int Percent(double chance) => (int)Math.Round(chance * 100, MidpointRounding.AwayFromZero);

	private static KeyMomentDto Describe(
		string id, int roundNumber, RoundMoment moment, RoundState before, MapSide side,
		IReadOnlySet<long> ourTeam, bool isUntraded, double chanceBefore, double chanceAfter)
	{
		var (ours, theirs) = side == MapSide.T ? (before.TAlive, before.CtAlive) : (before.CtAlive, before.TAlive);
		var what = moment.Kill is not { } kill
			? $"{(side == MapSide.T ? "podłożenie naszej bomby" : "podłożenie bomby przez rywali")} w {ours}v{theirs}"
			: ourTeam.Contains(kill.Victim.SteamId64)
				? $"strata zawodnika w {ours}v{theirs}{(isUntraded ? " bez pomszczenia" : "")}"
				: $"eliminacja rywala w {ours}v{theirs}";
		var second = (int)moment.Second;
		var falls = chanceAfter < chanceBefore;

		return new KeyMomentDto(
			id,
			roundNumber,
			falls ? KeyMomentKind.Loss : KeyMomentKind.Gain,
			$"Runda {roundNumber}, {second / 60}:{second % 60:00}: {what}.",
			$"Szansa na rundę {(falls ? "spadła" : "wzrosła")} z {Percent(chanceBefore)}% do {Percent(chanceAfter)}%.");
	}

	#endregion

	#region Private Types

	private sealed record Candidate(string Id, int RoundNumber, double Change, KeyMomentDto Moment);

	#endregion
}
