#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>A grenade set that passed the thresholds; <paramref name="Items"/> are spot ids.</summary>
internal sealed record Candidate(
	List<int> Items,
	List<int> Rows,
	List<SideRound> Rounds,
	int Series,
	double Score,
	double WinRate,
	double ExpectedWinRate,
	EstimateDto Difference);

/// <summary>Turns a chosen grenade set into the result shown to the user.</summary>
internal static class TacticBuilder
{
	#region Public Methods

	/// <summary>Places occupied in most of the rounds, most common first.</summary>
	public static List<TacticPositionDto> Positions(IReadOnlyList<SideRound> rounds, MapName map)
	{
		var samples = rounds
			.SelectMany((round, index) => round.Window!.Positions.Select(p => (Round: index, Spot: p)))
			.ToList();

		return SpotClusterer
			.Cluster(samples, s => s.Spot, BestPlaysRules.PositionRadius, BestPlaysRules.SpotHeight)
			.Select(cluster =>
			{
				var x = cluster.Average(s => (double)s.Spot.X);
				var y = cluster.Average(s => (double)s.Spot.Y);
				var middle = cluster.MinBy(s => Math.Pow(s.Spot.X - x, 2) + Math.Pow(s.Spot.Y - y, 2)).Spot;
				var share = (double)cluster.Select(s => s.Round).Distinct().Count() / rounds.Count;
				return new TacticPositionDto(
					middle.RadarX, middle.RadarY, PlayTexts.Zone(map, middle.RadarX, middle.RadarY), share);
			})
			.Where(p => p.Share >= BestPlaysRules.PositionShare)
			.OrderByDescending(p => p.Share)
			.ThenBy(p => p.X)
			.ThenBy(p => p.Y)
			.Take(BestPlaysRules.MaxPositions)
			.ToList();
	}

	/// <summary>The finished tactic.</summary>
	public static BestTacticDto Build(
		int id,
		Candidate candidate,
		IReadOnlyList<Dictionary<int, PlayThrow>> spots,
		IReadOnlyList<TacticPositionDto> positions,
		MapName map,
		MapSide side,
		PlaySource source)
	{
		var nades = candidate.Items
			.Select(item => Nade(candidate.Rows.Select(row => spots[item][row]).ToList(), map))
			.OrderBy(n => n.Second)
			.ThenBy(n => n.Type)
			.ThenBy(n => n.LandX)
			.ToList();
		var rounds = candidate.Rounds;
		var mainSite = side == MapSide.T
			? rounds.Where(r => r.Site is not null)
				.GroupBy(r => r.Site!)
				.OrderByDescending(g => g.Count())
				.ThenBy(g => g.Key, StringComparer.Ordinal)
				.Select(g => g.Key)
				.FirstOrDefault()
			: null;

		return new BestTacticDto(
			id,
			PlayTexts.TacticName(side, mainSite, nades[0].Second, nades.Count),
			Economy(rounds),
			PlayTexts.TacticNote(source, rounds.Count, candidate.Series, candidate.Difference.Value),
			nades,
			positions,
			rounds.Count,
			candidate.Series,
			candidate.WinRate,
			candidate.ExpectedWinRate,
			candidate.Difference,
			side == MapSide.T ? rounds.Average(r => r.Planted ? 1d : 0d) : null,
			mainSite,
			Uncertainty.Label(rounds.Count, candidate.Series, candidate.Difference));
	}

	#endregion

	#region Private Methods

	private static TacticNadeDto Nade(List<PlayThrow> throws, MapName map)
	{
		var thrown = ThrowSelection.Representative(throws);
		var second = ThrowSelection.Median(throws.Select(t => t.Second));
		return new TacticNadeDto(
			thrown.Type,
			PlayTexts.NadeTitle(
				thrown.Type,
				PlayTexts.Zone(map, thrown.From.RadarX, thrown.From.RadarY),
				PlayTexts.Zone(map, thrown.Land.RadarX, thrown.Land.RadarY),
				second),
			PlayTexts.TacticNadeDescription(second, ThrowSelection.Lineup(thrown.Lineup)),
			thrown.From.RadarX,
			thrown.From.RadarY,
			thrown.Land.RadarX,
			thrown.Land.RadarY,
			second);
	}

	// The buy most of the set's rounds had; ties go to the enum order.
	private static EconomyType Economy(IReadOnlyList<SideRound> rounds) =>
		rounds
			.Select(r => (r.Window!.Buy, r.Window.EnemyBuy) switch
			{
				(BuyType.Full, BuyType.Eco or BuyType.SemiEco) => EconomyType.AntiEco,
				(BuyType.Full, _) => EconomyType.FullBuy,
				(BuyType.Eco, _) => EconomyType.Eco,
				_ => EconomyType.ForceBuy
			})
			.GroupBy(e => e)
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key)
			.First()
			.Key;

	#endregion
}
