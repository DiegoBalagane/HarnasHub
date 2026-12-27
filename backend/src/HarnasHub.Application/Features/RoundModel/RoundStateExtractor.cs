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
	public static IReadOnlyList<ExtractedRound> Extract(DemoTimeline timeline) =>
		Rounds(timeline).Select(r => new ExtractedRound(r.Number, r.TerroristsWon, r.Moments())).ToList();

	/// <summary>The same usable rounds, able to give their state at any second.</summary>
	public static IReadOnlyList<UsableRound> Rounds(DemoTimeline timeline)
	{
		timeline = RoundParticipants.Filter(timeline);

		var economy = timeline.Economy.ToLookup(e => e.RoundNumber);
		var kills = timeline.Kills.ToLookup(k => k.RoundNumber);
		var tracks = timeline.Positions.ToLookup(t => t.RoundNumber);
		var rounds = new List<UsableRound>();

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
			rounds.Add(new UsableRound(context, kills[round.Number], winner == MapSide.T, round.EndTime - origin));
		}

		return rounds;
	}

	#endregion

	#region Public Types

	/// <summary>One usable round of a timeline.</summary>
	public sealed class UsableRound
	{
		#region Private Fields

		private readonly RoundContext _context;
		private readonly List<DemoKill> _kills;

		#endregion

		#region Constructors

		internal UsableRound(RoundContext context, IEnumerable<DemoKill> kills, bool terroristsWon, float duration)
		{
			_context = context;
			TerroristsWon = terroristsWon;
			Duration = duration;

			// OrderBy is stable, so simultaneous events keep the order the demo recorded them in.
			_kills = kills.Where(k => k.SecondsIntoRound <= duration + EndTolerance).OrderBy(k => k.SecondsIntoRound).ToList();
		}

		#endregion

		#region Public Properties

		/// <summary>1-based round number within the match.</summary>
		public int Number => _context.Round.Number;

		/// <summary>Whether the T side won.</summary>
		public bool TerroristsWon { get; }

		/// <summary>Seconds from the round's time origin to its end.</summary>
		public float Duration { get; }

		/// <summary>The timeline round itself.</summary>
		public DemoTimelineRound Round => _context.Round;

		/// <summary>The bomb plant, when it happened before the round ended.</summary>
		public DemoBombEvent? Plant =>
			_context.Round.BombPlant is { } bomb && bomb.SecondsIntoRound <= Duration + EndTolerance ? bomb : null;

		#endregion

		#region Public Methods

		/// <summary>The state right after everything that happened up to <paramref name="second"/>.</summary>
		public RoundState StateAt(float second)
		{
			var alive = Everyone();
			foreach (var kill in _kills.TakeWhile(k => k.SecondsIntoRound <= second))
			{
				alive.Remove(kill.Victim.SteamId64);
			}

			var planted = Plant is { } plant && plant.SecondsIntoRound <= second ? plant.SecondsIntoRound : (float?)null;
			return _context.State(alive, second, planted);
		}

		/// <summary>The sampled moments: the start, every death and the bomb plant.</summary>
		public IReadOnlyList<RoundMoment> Moments()
		{
			var events = _kills
				.Select(k => (Second: k.SecondsIntoRound, Kind: RoundMomentKind.Kill, Kill: (DemoKill?)k))
				.ToList();
			if (Plant is { } plant)
			{
				events.Add((plant.SecondsIntoRound, RoundMomentKind.BombPlant, null));
			}

			var alive = Everyone();
			var moments = new List<RoundMoment> { new(RoundMomentKind.Start, 0f, _context.State(alive, 0f, null), null) };
			float? plantedAt = null;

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

				moments.Add(new RoundMoment(kind, second, _context.State(alive, second, plantedAt), kill));
			}

			return moments;
		}

		#endregion

		#region Private Methods

		private HashSet<long> Everyone() =>
			_context.Round.TerroristSteamIds.Concat(_context.Round.CounterTerroristSteamIds).ToHashSet();

		#endregion
	}

	#endregion

	#region Private Methods

	// Bots share SteamID 0, so a roster with two of them cannot be told apart and is rejected by the distinct count.
	private static bool IsFullTeam(IReadOnlyList<long> ids) => ids.Count == TeamSize && ids.Distinct().Count() == TeamSize;

	#endregion

	#region Private Types

	internal sealed record RoundContext(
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
