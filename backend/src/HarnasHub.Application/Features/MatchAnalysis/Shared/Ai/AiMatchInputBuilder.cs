#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>Turns a match timeline into the pseudonymised model input.</summary>
public static class AiMatchInputBuilder
{
	#region Public Methods

	/// <summary>Builds the input for our players; <paramref name="random"/> decides who gets which pseudonym.
	/// No players when our team is unknown, so opponents are never profiled.</summary>
	public static AiMatchInputResult Build(StoredDemoTimeline stored, IReadOnlyList<long> ourTeam, IReadOnlyList<LibraryNade> library, Random random)
	{
		var context = AnalysisContext.Create(stored.Timeline, ourTeam);
		var metrics = PlayerMetricCalculator.Calculate(context, library);
		var rounds = MatchTimelineMapper.Map(stored, ourTeam.ToList()).Rounds;
		var rosters = context.Timeline.Rounds.ToDictionary(r => r.Number);
		var rawKills = context.Timeline.Kills.ToLookup(k => k.RoundNumber);

		var shuffled = metrics.Players.ToArray();
		random.Shuffle(shuffled);

		var ids = new Dictionary<string, long>();
		var players = new List<AiPlayerInput>();
		foreach (var player in shuffled)
		{
			var label = $"P{players.Count + 1}";
			ids[label] = player.SteamId64;

			var facts = rounds
				.Where(r => rosters.ContainsKey(r.Number))
				.Select(r => Fact(r, rosters[r.Number], rawKills[r.Number], player.SteamId64))
				.OfType<AiRoundFact>()
				.ToList();
			var counted = player.Metrics
				.Where(m => m.Collected && m.SampleSize > 0)
				.Select(m => new AiMetricInput(MetricKey(m), m.Numerator, m.SampleSize, m.MinimumSample))
				.ToList();

			players.Add(new AiPlayerInput(label, counted, facts));
		}

		return new AiMatchInputResult(new AiMatchInput(metrics.MapName?.ToString(), players), ids);
	}

	#endregion

	#region Private Methods

	private static string MetricKey(PlayerMetric metric) =>
		metric.Variant is null ? $"{metric.Id}:{metric.Side}" : $"{metric.Id}:{metric.Side}:{metric.Variant}";

	// Null when the player didn't take part in the round.
	private static AiRoundFact? Fact(MatchRoundDto round, DemoTimelineRound roster, IEnumerable<DemoKill> rawKills, long steamId64)
	{
		var onT = roster.TerroristSteamIds.Contains(steamId64);
		if (!onT && !roster.CounterTerroristSteamIds.Contains(steamId64))
		{
			return null;
		}

		var id = steamId64.ToString();
		var kills = round.Kills.Where(k => k.KillerSteamId64 == id && !k.IsTeamKill).ToList();
		var death = round.Kills.FirstOrDefault(k => k.VictimSteamId64 == id);
		// Same rule as TradeAnalyzer: a teammate kills the killer within the window.
		var traded = death is { KillerSteamId64: not null, IsTeamKill: false } && round.Kills.Any(k =>
			k.VictimSteamId64 == death.KillerSteamId64
			&& k.KillerSide == death.VictimSide
			&& k.SecondsIntoRound >= death.SecondsIntoRound
			&& k.SecondsIntoRound - death.SecondsIntoRound <= TradeAnalyzer.WindowSeconds);

		return new AiRoundFact(
			round.Number,
			onT ? "T" : "CT",
			round.WeWon,
			round.OurEconomy?.BuyType.ToString(),
			kills.Count,
			rawKills.Count(k => k.Assister?.SteamId64 == steamId64),
			kills.Any(k => k.IsOpening),
			death is { IsOpening: true },
			death is not null,
			death is null ? null : (int)death.SecondsIntoRound,
			death?.VictimZone,
			traded,
			round.Bomb is not null);
	}

	#endregion
}

/// <summary>The model input and the pseudonym → SteamID64 map, which never leaves the server.</summary>
public record AiMatchInputResult(AiMatchInput Input, IReadOnlyDictionary<string, long> SteamIds);
