#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

/// <summary>Stored timelines and rows for the handler tests of the model panel.</summary>
public static class TrainingTimelines
{
	/// <summary>Two usable rounds with real-looking SteamIDs and names; <paramref name="variant"/> makes it another game.</summary>
	public static DemoTimeline Game(int variant = 0, long idOffset = 76561198000000000, string namePrefix = "Secret")
	{
		long[] teamA = [.. RoundTimelineFactory.TeamA.Select(id => idOffset + id)];
		long[] teamB = [.. RoundTimelineFactory.TeamB.Select(id => idOffset + id)];
		DemoKillParticipant Person(long id) => new(id, $"{namePrefix}{id}", null, null);
		var rounds = new[] { 2, 3 }
			.Select(n => new DemoTimelineRound(
				n, 0f, 15f, 115f, n == 2 ? MapSide.T : MapSide.CT, DemoRoundEndReason.Elimination, teamA, teamB,
				new DemoBombEvent(30f, teamA[0], $"{namePrefix}bomb", 7, null), null))
			.ToList();

		return new DemoTimeline("de_mirage", MapName.Mirage, true, null, rounds, [])
		{
			Kills = [new DemoKill(2, 20f + variant, Person(teamA[0]), Person(teamB[0]), Person(teamA[1]),
				"ak47", false, false, false, false, false, false, true, false)],
			Economy = rounds.Select(r => new DemoRoundEconomy(r.Number,
				teamA.Concat(teamB).Select(id => new DemoPlayerEconomy(
					id, $"{namePrefix}{id}", teamA.Contains(id) ? MapSide.T : MapSide.CT, 4000, 0, 0, 100, true, false, null)).ToList()))
				.ToList(),
			Positions = rounds.SelectMany(r => teamA.Concat(teamB)
				.Select(id => new DemoPlayerTrack(r.Number, id, MapSide.T, 0, [0, 0, 0], null, [100], []))).ToList(),
			Damage = [new DemoRoundDamage(2, teamA[0], 100)]
		};
	}

	/// <summary>Puts a timeline into the fake storage under <paramref name="key"/>.</summary>
	public static async Task StoreAsync(TestFileStorage storage, string key, DemoTimeline timeline)
	{
		using var buffer = new MemoryStream();
		await DemoTimelineSerializer.SerializeAsync(buffer, timeline, DemoTimelineSerializer.CurrentParserVersion, CancellationToken.None);
		storage.Objects[key] = buffer.ToArray();
	}

	/// <summary>A demo row pointing at a stored timeline.</summary>
	public static TrainingDemo Demo(int number, int rounds = 20) => new()
	{
		Id = Guid.NewGuid(),
		MapName = MapName.Mirage,
		RoundsCount = rounds,
		PlayedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(number),
		Source = "HLTV",
		TimelineObjectKey = $"training/demos/{number}.json.gz",
		ContentHash = $"hash-{number}",
		GameSignature = $"game-{number}",
		SeriesKey = $"series-{number}",
		CreatedAtUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(number)
	};
}
