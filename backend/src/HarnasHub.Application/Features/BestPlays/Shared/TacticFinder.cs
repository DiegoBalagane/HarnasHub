#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Finds the tactics worth showing: repeated patterns first, single rounds when too little repeats.</summary>
public static class TacticFinder
{
	#region Public Methods

	/// <summary>At most <paramref name="count"/> tactics. <paramref name="rounds"/> must be in an order that depends only on
	/// the data.</summary>
	public static List<BestTacticDto> Find(
		IReadOnlyList<SideRound> rounds,
		MapLayout layout,
		IRoundChance chance,
		MapSide side,
		int count,
		RoundKind kind = RoundKind.Any)
	{
		if (count == 0)
		{
			return [];
		}

		var outlines = rounds
			.Select(r => (Round: r, PhaseDetector.Detect(r, layout).Phases))
			.Where(x => x.Phases is not null)
			.Select(x => RoundOutline.Create(x.Round, x.Phases!))
			.ToList();

		var patterns = kind.ByFrequency() ? PatternFinder.Frequent(outlines, side) : PatternFinder.Find(outlines, chance, side);
		var kindRounds = rounds.Count(r => r.Play is not null);
		var chosen = patterns
			.Select(pattern => (Pattern: pattern, Shown: Shown(pattern, layout)))
			.Where(x => x.Shown is not null)
			.Take(count)
			.Select(x => (x.Pattern, x.Shown!.Value.Model, x.Shown.Value.Built))
			.ToList();
		var names = PlayTexts.Distinct(chosen.Select(c => (c.Built.Name, c.Built.EntryZone)).ToList());

		return chosen
			.Select((c, i) => ToDto(i + 1, names[i], c.Pattern, c.Model, c.Built, side, kind, kindRounds) with
			{
				TotalRounds = kindRounds,
				ModelWon = c.Model.Round.Won
			})
			.ToList();
	}

	#endregion

	#region Private Methods

	// The most typical won round that can be told as a whole.
	private static (RoundOutline Model, BuiltRound Built)? Shown(RoundPattern pattern, MapLayout layout)
	{
		foreach (var model in pattern.Models)
		{
			if (StepBuilder.Build(model.Round, model.Phases, layout, pattern.Repetitions(model)) is { } built)
			{
				return (model, built);
			}
		}

		return null;
	}

	private static BestTacticDto ToDto(
		int id,
		string name,
		RoundPattern pattern,
		RoundOutline model,
		BuiltRound built,
		MapSide side,
		RoundKind kind,
		int kindRounds)
	{
		var site = side == MapSide.T ? model.Phases.Site.ToString() : null;
		if (pattern.ByFrequency)
		{
			return new BestTacticDto(
				id,
				name,
				Economy(pattern.Rounds, kind),
				Uncertainty.FrequencyLabel(pattern.Rounds.Count, kindRounds),
				built.Players,
				built.Steps,
				model.Play.DemoId,
				model.Round.Number,
				pattern.Rounds.Count,
				pattern.Rounds.Count(r => r.Round.Won),
				pattern.Series,
				null,
				null,
				site,
				side == MapSide.T ? PlantShare(pattern.Rounds) : null);
		}

		if (pattern.Difference is not { } difference)
		{
			return new BestTacticDto(
				id, name, Economy([model], kind), EvidenceLevel.Example, built.Players, built.Steps, model.Play.DemoId,
				model.Round.Number, 1, null, null, null, null, site, null);
		}

		return new BestTacticDto(
			id,
			name,
			Economy(pattern.Rounds, kind),
			Uncertainty.Label(pattern.Rounds.Count, pattern.Series, difference),
			built.Players,
			built.Steps,
			model.Play.DemoId,
			model.Round.Number,
			pattern.Rounds.Count,
			pattern.Rounds.Count(r => r.Round.Won),
			pattern.Series,
			pattern.ExpectedWinRate,
			difference,
			site,
			side == MapSide.T ? PlantShare(pattern.Rounds) : null);
	}

	private static double PlantShare(IReadOnlyList<RoundOutline> rounds) => rounds.Average(r => r.Play.Plant is null ? 0d : 1d);

	// The asked kind is kept; without one the buy most of the rounds had, ties going to the enum order.
	private static EconomyType Economy(IReadOnlyList<RoundOutline> rounds, RoundKind kind) => kind switch
	{
		RoundKind.Pistol => EconomyType.Pistol,
		RoundKind.Eco => EconomyType.Eco,
		RoundKind.Force => EconomyType.ForceBuy,
		RoundKind.Full => EconomyType.FullBuy,
		_ => CommonEconomy(rounds)
	};

	private static EconomyType CommonEconomy(IReadOnlyList<RoundOutline> rounds) =>
		rounds
			.Select(r => (r.Play.Buy, r.Play.EnemyBuy) switch
			{
				(BuyType.Full, BuyType.Eco or BuyType.SemiEco) => EconomyType.AntiEco,
				(BuyType.Full, _) => EconomyType.FullBuy,
				_ => EconomyType.ForceBuy
			})
			.GroupBy(e => e)
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key)
			.First()
			.Key;

	#endregion
}
