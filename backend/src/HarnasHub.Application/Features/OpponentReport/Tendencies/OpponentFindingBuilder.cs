#region Usings

using System.Globalization;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Tendencies;

/// <summary>One conclusion about the opponent with the sample behind it: <paramref name="Count"/> of <paramref name="Sample"/>
/// <paramref name="Unit"/> across <paramref name="Demos"/> demos. <paramref name="Category"/> is "T", "CT", "Economy",
/// "Grenades" or "Players"; <paramref name="MapName"/> is null for findings over all maps.</summary>
public record OpponentFindingDto(
	string Key,
	string Category,
	string? MapName,
	string Text,
	int Count,
	int Sample,
	string Unit,
	int Demos,
	string Confidence);

/// <summary>Pure merge of the per-map anti-strat suggestions and the all-maps economy into one ranked list.</summary>
public static class OpponentFindingBuilder
{
	#region Private Fields

	private static readonly HashSet<string> AfterPistolKinds = ["ForceAfterPistol", "EcoAfterPistol"];

	#endregion

	#region Public Methods

	/// <summary>Findings ordered by confidence, then sample, then key.</summary>
	public static List<OpponentFindingDto> Build(IReadOnlyList<MapTendenciesDto> maps, EconomyTendenciesDto economy)
	{
		var afterPistol = AfterLostPistol(economy);
		var findings = new List<OpponentFindingDto>(BuyResults(economy));
		if (afterPistol is not null)
		{
			findings.Add(afterPistol);
		}

		foreach (var map in maps)
		{
			var suggestions = map.Suggestions
				.Where(s => s.Sample > 0 && (afterPistol is null || !AfterPistolKinds.Contains(s.Kind)))
				.GroupBy(s => s.Kind)
				.SelectMany(g => g.Select((s, i) => (Suggestion: s, Key: i == 0 ? g.Key : $"{g.Key}:{i + 1}")));

			findings.AddRange(suggestions.Select(x => new OpponentFindingDto(
				$"{map.MapName}:{x.Key}",
				x.Suggestion.Kind == "TStandardSmoke" ? "Grenades" : x.Suggestion.Side,
				map.MapName,
				x.Suggestion.Text,
				x.Suggestion.Count,
				x.Suggestion.Sample,
				x.Suggestion.Unit,
				map.Demos,
				x.Suggestion.Confidence)));
		}

		return findings
			.OrderByDescending(f => Rank(f.Confidence))
			.ThenByDescending(f => f.Sample)
			.ThenBy(f => f.Key, StringComparer.Ordinal)
			.ToList();
	}

	#endregion

	#region Private Methods

	private static IEnumerable<OpponentFindingDto> BuyResults(EconomyTendenciesDto economy) =>
		economy.Buys
			.Where(b => b.Rounds >= AntiStratRules.MinRounds && BuyName(b.Buy) is not null)
			.Select(b => new OpponentFindingDto(
				$"Economy:Buy:{b.Buy}",
				"Economy",
				null,
				$"{BuyName(b.Buy)}: wygrywają {P(TendencyConfidence.Percent(b.Wins, b.Rounds))} takich rund.",
				b.Wins,
				b.Rounds,
				"rund z tym zakupem",
				economy.Demos,
				TendencyConfidence.For(b.Rounds)));

	private static OpponentFindingDto? AfterLostPistol(EconomyTendenciesDto economy)
	{
		if (economy.LostPistols < 2)
		{
			return null;
		}

		var sample = economy.AfterLostPistolBuys.Sum(s => s.Count);
		var force = economy.AfterLostPistolBuys.FirstOrDefault(s => s.Label is "Force" or "SemiEco");
		var eco = economy.AfterLostPistolBuys.FirstOrDefault(s => s.Label == "Eco");

		var (count, text) = force is { Percent: >= 50 }
			? (force.Count, $"Po przegranym pistolu zwykle force'ują ({P(force.Percent)}) → w 2. rundzie grajcie z dystansu, nie dawajcie im bliskich kątów.")
			: eco is { Percent: >= 60 }
				? (eco.Count, $"Po przegranym pistolu ecują ({P(eco.Percent)}) → w 2. rundzie grajcie agresywniej i wychodźcie po info.")
				: (0, null);

		return text is null
			? null
			: new OpponentFindingDto(
				"Economy:AfterLostPistol", "Economy", null, text, count, sample, "przegranych pistolówek", economy.Demos,
				TendencyConfidence.For(sample * 4));
	}

	private static string? BuyName(string buy) => buy switch
	{
		"Pistol" => "Pistolówki",
		"Eco" => "Eco",
		"SemiEco" => "Półzakup",
		"Force" => "Force",
		"Full" => "Pełny zakup",
		_ => null
	};

	private static int Rank(string confidence) => confidence == "High" ? 2 : confidence == "Medium" ? 1 : 0;

	private static string P(double percent) => $"{Math.Round(percent).ToString(CultureInfo.InvariantCulture)}%";

	#endregion
}
