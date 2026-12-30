#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Which stored pro demo a timeline came from.</summary>
public record PlayDemo(Guid Id, DateTime PlayedAtUtc, string MatchKey, string SeriesKey);

/// <summary>Reduces one timeline to the little the engine keeps in memory.</summary>
public static class PlayExtractor
{
	#region Private Fields

	private const float TableStepSeconds = 10f;
	private const string Awp = "awp";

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

	/// <summary>Every plant with a site letter and a position.</summary>
	public static IEnumerable<KnownPlant> Plants(DemoTimeline timeline) =>
		timeline.Rounds
			.Where(r => r.BombPlant is { Site: not null })
			.Select(r => ToSpot(r.BombPlant!.Position) is { } at ? new KnownPlant(r.BombPlant.Site!.Value, at) : null)
			.OfType<KnownPlant>();

	/// <summary>The rounds of <paramref name="side"/>, whichever team played it.</summary>
	public static List<SideRound> SideRounds(
		DemoTimeline timeline,
		IReadOnlyList<RoundStateExtractor.UsableRound> rounds,
		MapSide side,
		PlayDemo demo,
		RoundKind kind = RoundKind.Any)
	{
		var effects = new ThrowEffects(timeline);
		var grenades = timeline.Grenades.ToLookup(g => g.RoundNumber);
		var tracks = timeline.Positions.ToLookup(t => t.RoundNumber);
		var kills = timeline.Kills.ToLookup(k => k.RoundNumber);
		var economy = timeline.Economy.ToLookup(e => e.RoundNumber);

		return rounds
			.Select(round =>
			{
				var roundTracks = tracks[round.Number].ToLookup(t => t.SteamId64);
				var roundKills = kills[round.Number]
					.Where(k => !k.IsTeamKill && k.SecondsIntoRound <= round.Duration)
					.OrderBy(k => k.SecondsIntoRound)
					.ToList();
				var throws = grenades[round.Number]
					.Where(g => g.ThrowerSide == side && g.SecondsIntoRound < round.Duration)
					.OrderBy(g => g.SecondsIntoRound)
					.ThenBy(g => g.Id)
					.Select(g => ToThrow(g, round, effects, roundTracks, roundKills))
					.OfType<PlayThrow>()
					.ToList();

				return new SideRound(
					demo.MatchKey,
					demo.SeriesKey,
					round.Number,
					round.TerroristsWon == (side == MapSide.T),
					throws,
					ToPlay(timeline, round, side, demo, kind, grenades[round.Number], roundTracks, roundKills,
						economy[round.Number].FirstOrDefault()));
			})
			.ToList();
	}

	#endregion

	#region Private Methods

	private static PlayThrow? ToThrow(
		DemoGrenade grenade,
		RoundStateExtractor.UsableRound round,
		ThrowEffects effects,
		ILookup<long, DemoPlayerTrack> tracks,
		IReadOnlyList<DemoKill> kills)
	{
		if (GrenadeLibraryComparer.ToLibraryType(grenade.Type) is not { } type
			|| grenade.ThrowerSteamId64 is not { } thrower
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
			thrower,
			grenade.SecondsIntoRound,
			detonation,
			land,
			from,
			grenade.Lineup,
			Approach(grenade, tracks[thrower]),
			round.StateAt(Math.Max(0f, grenade.SecondsIntoRound - BeforeThrowSeconds)),
			after >= round.Duration ? null : round.StateAt(after),
			enemies,
			mates,
			effects.Damage(grenade),
			type == GrenadeType.Flash ? FlashKiller(thrower, detonation, kills) : null);
	}

	// Where the thrower came from; null when they stood still or the second before is unknown.
	private static Spot? Approach(DemoGrenade grenade, IEnumerable<DemoPlayerTrack> tracks)
	{
		if (grenade.Lineup is not { } lineup || lineup.Speed < BestPlaysRules.StandingSpeed)
		{
			return null;
		}

		var second = (int)MathF.Floor(grenade.SecondsIntoRound - 1f);
		return tracks.Select(t => t.At(second)).FirstOrDefault(s => s is not null) is { RadarX: { } x, RadarY: { } y } sample
			? new Spot(sample.WorldX, sample.WorldY, sample.WorldZ, x, y)
			: null;
	}

	private static long? FlashKiller(long thrower, float detonation, IReadOnlyList<DemoKill> kills) =>
		kills.FirstOrDefault(k => k.AssistedFlash
			&& k.Assister?.SteamId64 == thrower
			&& k.SecondsIntoRound >= detonation
			&& k.SecondsIntoRound <= detonation + BestPlaysRules.FlashKillSeconds)?.Killer?.SteamId64;

	private static RoundPlay? ToPlay(
		DemoTimeline timeline,
		RoundStateExtractor.UsableRound round,
		MapSide side,
		PlayDemo demo,
		RoundKind kind,
		IEnumerable<DemoGrenade> grenades,
		ILookup<long, DemoPlayerTrack> tracks,
		IReadOnlyList<DemoKill> kills,
		DemoRoundEconomy? economy)
	{
		var start = round.StateAt(0f);
		var (buy, enemyBuy) = side == MapSide.T ? (start.TBuy, start.CtBuy) : (start.CtBuy, start.TBuy);
		if (round.Round.FreezeEndTime is null || !kind.Matches(buy))
		{
			return null;
		}

		var awps = (economy?.Players ?? []).Where(p => p.PrimaryWeapon == Awp).Select(p => p.SteamId64).ToHashSet();
		List<PlayerLine> Lines(IReadOnlyList<long> ids) =>
			ids.Order().Select(id => new PlayerLine(id, awps.Contains(id), tracks[id])).ToList();

		var terrorists = Lines(round.Round.TerroristSteamIds);
		var counterTerrorists = Lines(round.Round.CounterTerroristSteamIds);

		return new RoundPlay(
			demo.Id,
			demo.PlayedAtUtc,
			side,
			start,
			buy,
			enemyBuy,
			round.Duration,
			round.Round.EndReason,
			side == MapSide.T ? terrorists : counterTerrorists,
			side == MapSide.T ? counterTerrorists : terrorists,
			grenades
				.Where(g => g.ThrowerSide == MapSide.T && g.Type != DemoGrenadeType.Decoy && g.SecondsIntoRound < round.Duration)
				.OrderBy(g => g.SecondsIntoRound)
				.Select(g => ToSpot(g.Landing) is { } land ? new LandedThrow(g.SecondsIntoRound, land) : null)
				.OfType<LandedThrow>()
				.ToList(),
			kills.Select(k => new PlayKill(k.SecondsIntoRound, k.Killer?.SteamId64, k.Victim.SteamId64)).ToList(),
			round.Plant is { } plant
				? new PlayPlant(
					plant.SecondsIntoRound, plant.PlayerSteamId64, MatchTimelineMapper.ResolveSite(plant, timeline.MapName), ToSpot(plant.Position))
				: null)
		{
			Kind = kind
		};
	}

	private static Spot? ToSpot(DemoPosition? position) =>
		position is { RadarX: { } x, RadarY: { } y }
			? new Spot(position.WorldX, position.WorldY, position.WorldZ, x, y)
			: null;

	#endregion
}
