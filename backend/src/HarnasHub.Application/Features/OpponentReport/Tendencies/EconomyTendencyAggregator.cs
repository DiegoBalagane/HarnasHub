#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Tendencies;

/// <summary>Rounds played and won with one buy type (<c>BuyType</c> name).</summary>
public record BuyOutcomeDto(string Buy, int Rounds, int Wins);

/// <summary>The opponent's economy across all maps: results per buy type and what they bought after a lost pistol round.</summary>
public record EconomyTendenciesDto(
	List<BuyOutcomeDto> Buys,
	int LostPistols,
	List<TendencyShareDto> AfterLostPistolBuys,
	int Demos);

/// <summary>Pure aggregation of the buy types and round results of every demo, whatever the map.</summary>
public static class EconomyTendencyAggregator
{
	#region Public Methods

	/// <summary>Buys with a known result, most frequent first, and the buys right after lost pistol rounds.</summary>
	public static EconomyTendenciesDto Aggregate(IReadOnlyList<OpponentDemoFacts> demos)
	{
		var buys = demos
			.SelectMany(d => d.Rounds)
			.Where(r => r.Buy is not null && r.Won is not null)
			.GroupBy(r => r.Buy!)
			.Select(g => new BuyOutcomeDto(g.Key, g.Count(), g.Count(r => r.Won == true)))
			.OrderByDescending(b => b.Rounds)
			.ThenBy(b => b.Buy, StringComparer.Ordinal)
			.ToList();

		var lostPistols = 0;
		var after = new List<string>();
		foreach (var demo in demos)
		{
			var byNumber = demo.Rounds.ToDictionary(r => r.Number);
			foreach (var pistol in demo.Rounds.Where(r => BuyTypeClassifier.IsPistolRound(r.Number) && r.Won == false))
			{
				lostPistols++;
				if (byNumber.GetValueOrDefault(pistol.Number + 1)?.Buy is { } buy)
				{
					after.Add(buy);
				}
			}
		}

		return new EconomyTendenciesDto(
			buys,
			lostPistols,
			TSideTendencyAggregator.Shares(after),
			demos.Count(d => d.Rounds.Any(r => r.Buy is not null)));
	}

	#endregion
}
