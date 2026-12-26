#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Deterministic, rule-based insights from one match timeline: buy-type win rates, pistol rounds, opening duels
/// by side and zone, post-plant conversion / retakes, anti-eco losses, trades, clutches and entry duels. Every rule needs a minimum sample before it
/// says anything; problems come first.</summary>
public static partial class MatchInsightRules
{
	#region Public Fields

	/// <summary>Version of these rules, stored with every coach rating; bump it whenever a threshold or a text changes.</summary>
	public const int Version = 3;

	/// <summary>Code of the notice shown when our team is unknown — not a conclusion, so it cannot be rated.</summary>
	public const string TeamUnknownCode = "team-unknown";

	/// <summary>Upper bound of insights returned for one match.</summary>
	public const int MaxInsights = 6;

	/// <summary>Minimum rounds/duels a rule needs before it reports anything.</summary>
	public const int MinSample = 2;

	/// <summary>Minimum duels in one side+zone bucket before it can be called out.</summary>
	public const int MinZoneSample = 3;

	/// <summary>Insights resting on fewer rounds, duels or deaths than this are marked as a small sample.</summary>
	public const int SmallSampleSize = 5;

	/// <summary>Deaths needed before trading is judged.</summary>
	public const int MinTradeDeaths = 10;

	/// <summary>Share of traded deaths at or below which trading is a problem.</summary>
	public const double PoorTradeRate = 0.2;

	/// <summary>Share of traded deaths from which trading is a strength.</summary>
	public const double GoodTradeRate = 0.35;

	/// <summary>Clutches needed before they are judged.</summary>
	public const int MinClutches = 3;

	/// <summary>Share of won clutches at or below which they are a problem.</summary>
	public const double PoorClutchRate = 0.15;

	/// <summary>Share of won clutches from which they are a strength.</summary>
	public const double GoodClutchRate = 0.4;

	/// <summary>Opening duels one player needs before they are judged.</summary>
	public const int MinEntryDuels = 4;

	/// <summary>Share of won opening duels at or below which a player's entries are a problem.</summary>
	public const double PoorEntryRate = 0.34;

	#endregion

	#region Public Methods

	/// <summary>Builds up to <see cref="MaxInsights"/> insights, negative first, then positive, then neutral.</summary>
	public static IReadOnlyList<MatchInsightDto> Build(MatchTimelineDto timeline) => BuildAll(timeline).Take(MaxInsights).ToList();

	/// <summary>Builds every insight the rules find, in the same order as <see cref="Build"/> but without its cap.</summary>
	public static IReadOnlyList<MatchInsightDto> BuildAll(MatchTimelineDto timeline)
	{
		if (!timeline.OurTeamResolved)
		{
			return [new MatchInsightDto(TeamUnknownCode, InsightTone.Neutral, "Nie rozpoznano naszej drużyny",
				"Żaden gracz z demki nie ma połączonego konta Steam, a wynik nie wskazał drużyny — poproś graczy o połączenie konta Steam w ustawieniach.", 0)];
		}

		var rounds = timeline.Rounds.Where(r => r.WeWon is not null && r.OurSide is not null).ToList();

		return BuyTypeInsights(rounds)
			.Concat(PistolInsights(rounds))
			.Concat(OpeningInsights(rounds))
			.Concat(BombInsights(rounds))
			.Concat(AntiEcoInsights(rounds))
			.Concat(TradeInsights(rounds))
			.Concat(ClutchInsights(rounds))
			.Concat(EntryInsights(rounds))
			.OrderBy(i => i.Tone switch { InsightTone.Negative => 0, InsightTone.Positive => 1, _ => 2 })
			.ThenByDescending(i => i.SampleSize)
			.ToList();
	}

	#endregion

	#region Private Methods

	// The rounds that back a conclusion: the lost ones for a problem, the won ones for a strength, else the whole sample.
	private static IReadOnlyList<int> Evidence(InsightTone tone, IEnumerable<MatchRoundDto> sample) =>
		sample
			.Where(r => tone == InsightTone.Neutral || r.WeWon == (tone == InsightTone.Positive))
			.Select(r => r.Number)
			.Order()
			.ToList();

	private static string Percent(int part, int total) => $"{Math.Round(100.0 * part / Math.Max(total, 1))}%";

	#endregion
}
