#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>Turns a stored timeline into the sampled states of its rounds: the start (after the buy), every death and the
/// bomb plant. Nothing after the round end is read, and each state uses only what happened up to its own moment — except
/// equipment, which is the buy-phase snapshot (taken up to about 20 s into the round).</summary>
public static class RoundStateExtractor
{
	#region Private Fields

	private const int TeamSize = 5;
	private const int FullHealth = 100;

	// Float noise between a round-ending event and the round's own end time.
	private const float EndTolerance = 0.01f;

	// A position sample labelled s is taken just after second s begins, so it may only be used a moment later.
	private const float SampleDelay = 0.05f;

	#endregion

	#region Public Methods

	/// <summary>Usable rounds in order. A round is skipped when it has no winner or was surrendered, is not 5v5 after
	/// <see cref="RoundParticipants.Filter"/>, lacks a loadout for any of the ten players, or has no position samples
	/// (timelines older than parser version 4 cannot give health and must be re-uploaded).</summary>
	public static IReadOnlyList<ExtractedRound> Extract(DemoTimeline timeline)
	{
		timeline = RoundParticipants.Filter(timeline);

		var economy = timeline.Economy.ToLookup(e => e.RoundNumber);
		var kills = timeline.Kills.ToLookup(k => k.RoundNumber);
		var tracks = timeline.Positions.ToLookup(t => t.RoundNumber);
		var rounds = new List<ExtractedRound>();

		foreach (var round in timeline.Rounds.OrderBy(r => r.Number))
		{
			var loadouts = economy[round.Number].FirstOrDefault()?.Players;
			if (round.WinnerSide is not { } winner
				|| round.EndReason == DemoRoundEndReason.Surrender
				|| (round.FreezeEndTime ?? round.StartTime) is not { } origin
				|| loadouts is null
				|| !tracks[round.Number].Any()
				|| !IsFullTeam(round.TerroristSteamIds)
				|| !IsFullTeam(round.CounterTerroristSteamIds))
			{
				continue;
			}

			var byPlayer = loadouts.GroupBy(p => p.SteamId64).ToDictionary(g => g.Key, g => g.First());
			if (!round.TerroristSteamIds.Concat(round.CounterTerroristSteamIds).All(byPlayer.ContainsKey))
			{
				continue;
			}

			var context = new RoundContext(timeline.MapName, round, byPlayer, tracks[round.Number].ToLookup(t => t.SteamId64));
			rounds.Add(new ExtractedRound(round.Number, winner == MapSide.T, Sample(context, kills[round.Number], round.EndTime - origin)));
		}

		return rounds;
	}

	#endregion

	#region Private Methods

	// Bots share SteamID 0, so a roster with two of them cannot be told apart and is rejected by the distinct count.
	private static bool IsFullTeam(IReadOnlyList<long> ids) => ids.Count == TeamSize && ids.Distinct().Count() == TeamSize;

	private static List<RoundMoment> Sample(RoundContext context, IEnumerable<DemoKill> roundKills, float duration)
	{
		var plant = context.Round.BombPlant is { } bomb && bomb.SecondsIntoRound <= duration + EndTolerance ? bomb : null;
		var events = roundKills
			.Where(k => k.SecondsIntoRound <= duration + EndTolerance)
			.Select(k => (Second: k.SecondsIntoRound, Kind: RoundMomentKind.Kill, Kill: (DemoKill?)k))
			.ToList();
		if (plant is not null)
		{
			events.Add((plant.SecondsIntoRound, RoundMomentKind.BombPlant, null));
		}

		var alive = context.Round.TerroristSteamIds.Concat(context.Round.CounterTerroristSteamIds).ToHashSet();
		var moments = new List<RoundMoment> { new(RoundMomentKind.Start, 0f, context.State(alive, 0f, null), null) };
		float? plantedAt = null;

		// OrderBy is stable, so simultaneous events keep the order the demo recorded them in.
		foreach (var (second, kind, kill) in events.OrderBy(e => e.Second))
		{
			if (kind == RoundMomentKind.BombPlant)
			{
				plantedAt = second;
			}
			else if (!alive.Remove(kill!.Victim.SteamId64))
			{
				continue;
			}

			moments.Add(new RoundMoment(kind, second, context.State(alive, second, plantedAt), kill));
		}

		return moments;
	}

	#endregion

	#region Private Types

	private sealed record RoundContext(
		MapName? Map,
		DemoTimelineRound Round,
		IReadOnlyDictionary<long, DemoPlayerEconomy> Loadouts,
		ILookup<long, DemoPlayerTrack> Tracks)
	{
		/// <summary>Builds the state for whoever is in <paramref name="alive"/> at <paramref name="second"/>.</summary>
		public RoundState State(HashSet<long> alive, float second, float? plantedAt)
		{
			var t = Round.TerroristSteamIds.Where(alive.Contains).ToList();
			var ct = Round.CounterTerroristSteamIds.Where(alive.Contains).ToList();

			return new RoundState(
				Map,
				t.Count,
				ct.Count,
				t.Sum(id => Loadouts[id].EquipmentValue),
				ct.Sum(id => Loadouts[id].EquipmentValue),
				t.Count(id => Loadouts[id].HasHelmet),
				ct.Count(id => Loadouts[id].HasHelmet),
				ct.Count(id => Loadouts[id].HasDefuser),
				t.Sum(id => Health(id, second)),
				ct.Sum(id => Health(id, second)),
				second,
				plantedAt is { } planted ? second - planted : null,
				Buy(Round.TerroristSteamIds),
				Buy(Round.CounterTerroristSteamIds));
		}

		private BuyType Buy(IReadOnlyList<long> team) =>
			BuyTypeClassifier.Classify(Round.Number, team.Sum(id => Loadouts[id].EquipmentValue), team.Count);

		private int Health(long steamId64, float second)
		{
			var latest = (int)MathF.Floor(second - SampleDelay);
			var sampled = -1;
			var health = FullHealth;
			foreach (var track in Tracks[steamId64])
			{
				var index = Math.Min(latest - track.StartSecond, track.Health.Count - 1);
				if (index >= 0 && track.StartSecond + index > sampled)
				{
					sampled = track.StartSecond + index;
					health = track.Health[index];
				}
			}

			return health;
		}
	}

	#endregion
}
