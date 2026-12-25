#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

/// <summary>Made-up matches where rounds are played out duel by duel: better equipment and more players win more often.</summary>
public static class SyntheticMatches
{
	private static readonly DateTime FirstDay = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	/// <summary>With <paramref name="randomLabels"/> the winner is a coin flip unrelated to what happened.</summary>
	public static List<RoundModelMatch> Create(int matches, int rounds = 24, bool randomLabels = false, int ownEvery = 0, int seed = 1)
	{
		var random = new Random(seed);
		return Enumerable.Range(0, matches)
			.Select(i => new RoundModelMatch(
				$"match-{i:D4}",
				// Pairs of matches form one series.
				$"series-{i / 2:D4}",
				FirstDay.AddDays(i),
				ownEvery > 0 && i % ownEvery == 0,
				(MapName)(i % 3),
				Enumerable.Range(1, rounds).Select(n => Round(n, (MapName)(i % 3), random, randomLabels)).ToList()))
			.ToList();
	}

	private static ExtractedRound Round(int number, MapName map, Random random, bool randomLabels)
	{
		var tEach = random.Next(1, 7) * 900;
		var ctEach = random.Next(1, 7) * 900;
		int t = 5, ct = 5;
		var second = 0f;
		var moments = new List<RoundMoment> { new(RoundMomentKind.Start, 0f, State(map, t, ct, tEach, ctEach, 0f), null) };

		while (t > 0 && ct > 0)
		{
			var tStrikes = 1d / (1d + Math.Exp(-(0.9 * (tEach - ctEach) / 1000d + 0.15 * (t - ct))));
			if (random.NextDouble() < tStrikes)
			{
				ct--;
			}
			else
			{
				t--;
			}

			second += 8f;
			moments.Add(new RoundMoment(RoundMomentKind.Kill, second, State(map, t, ct, tEach, ctEach, second), null));
		}

		var won = randomLabels ? random.Next(2) == 0 : t > 0;
		return new ExtractedRound(number, won, moments);
	}

	private static RoundState State(MapName map, int t, int ct, int tEach, int ctEach, float second) => new(
		map, t, ct, t * tEach, ct * ctEach, t, ct, ct / 2, t * 100, ct * 100, second, null,
		BuyTypeClassifier.Classify(2, 5 * tEach, 5), BuyTypeClassifier.Classify(2, 5 * ctEach, 5));
}
