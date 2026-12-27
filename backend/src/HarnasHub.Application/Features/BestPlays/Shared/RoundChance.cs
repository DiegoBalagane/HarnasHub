#region Usings

using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Where the win chance came from.</summary>
public enum ChanceSource
{
	Model = 0,
	Table = 1
}

/// <summary>The chance that a side wins the round from a state.</summary>
public interface IRoundChance
{
	#region Public Properties

	/// <summary>What is used.</summary>
	ChanceSource Source { get; }

	#endregion

	#region Public Methods

	/// <summary>T win probability; <paramref name="seriesKey"/> is the series being judged.</summary>
	double Terrorist(RoundState state, string seriesKey);

	/// <summary>Win probability of <paramref name="side"/>.</summary>
	double For(MapSide side, RoundState state, string seriesKey) =>
		side == MapSide.T ? Terrorist(state, seriesKey) : 1d - Terrorist(state, seriesKey);

	#endregion
}

/// <summary>The switched-on round win model.</summary>
public sealed class ModelChance(RoundWinModel model) : IRoundChance
{
	#region Public Properties

	/// <inheritdoc />
	public ChanceSource Source => ChanceSource.Model;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public double Terrorist(RoundState state, string seriesKey) => model.PredictTerroristWin(state);

	#endregion
}

/// <summary>Observed T win frequency by bomb, players alive, economy edge and round phase, leaving the judged series'
/// own rounds out. Every round weighs one, however many states it gave.</summary>
public sealed class TableChance : IRoundChance
{
	#region Private Fields

	// Observations of the less detailed value every cell starts with (estimate).
	private const double CellSmoothing = 20d;
	private const double ParentSmoothing = 4d;
	private const string Overall = "all";

	private readonly Dictionary<string, (double Wins, double Total)> _all = new(StringComparer.Ordinal);
	private readonly Dictionary<(string Series, string Key), (double Wins, double Total)> _bySeries = [];

	#endregion

	#region Constructors

	/// <summary>Learns the table.</summary>
	public TableChance(IEnumerable<TableRound> rounds)
	{
		foreach (var round in rounds)
		{
			if (round.States.Count == 0)
			{
				continue;
			}

			var weight = 1d / round.States.Count;
			var wins = round.TerroristsWon ? weight : 0d;
			foreach (var state in round.States)
			{
				foreach (var key in new[] { Overall, Parent(state), Cell(state) })
				{
					var all = _all.GetValueOrDefault(key);
					_all[key] = (all.Wins + wins, all.Total + weight);
					var own = _bySeries.GetValueOrDefault((round.SeriesKey, key));
					_bySeries[(round.SeriesKey, key)] = (own.Wins + wins, own.Total + weight);
				}
			}
		}
	}

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public ChanceSource Source => ChanceSource.Table;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public double Terrorist(RoundState state, string seriesKey)
	{
		if (state.DecidedTerroristWin is { } decided)
		{
			return decided ? 1d : 0d;
		}

		var overall = Without(Overall, seriesKey);
		var rate = overall.Total > 1e-9 ? overall.Wins / overall.Total : 0.5;
		var parent = Without(Parent(state), seriesKey);
		var parentRate = (parent.Wins + ParentSmoothing * rate) / (parent.Total + ParentSmoothing);
		var cell = Without(Cell(state), seriesKey);
		return (cell.Wins + CellSmoothing * parentRate) / (cell.Total + CellSmoothing);
	}

	/// <summary>Round phase: 0–30, 30–60, 60–90 and 90+ seconds.</summary>
	public static int Phase(float second) => Math.Clamp((int)(second / 30f), 0, 3);

	#endregion

	#region Private Methods

	private (double Wins, double Total) Without(string key, string seriesKey)
	{
		var all = _all.GetValueOrDefault(key);
		var own = _bySeries.GetValueOrDefault((seriesKey, key));
		return (Math.Max(0d, all.Wins - own.Wins), Math.Max(0d, all.Total - own.Total));
	}

	private static string Parent(RoundState state) => $"{(state.BombPlanted ? 1 : 0)}:{state.TAlive}:{state.CtAlive}";

	private static string Cell(RoundState state) =>
		$"{Parent(state)}:{state.TBuy.CompareTo(state.CtBuy) switch { > 0 => 1, < 0 => -1, _ => 0 }}:{Phase(state.SecondsIntoRound)}";

	#endregion
}
