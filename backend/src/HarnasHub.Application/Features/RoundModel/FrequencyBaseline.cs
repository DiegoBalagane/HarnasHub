namespace HarnasHub.Application.Features.RoundModel;

/// <summary>Observed T wins out of the training states that fell into one cell.</summary>
public record BaselineCell(int Wins, int Total);

/// <summary>The opponent the model has to beat: a plain table of how often T won. The round start is keyed by both buy
/// types, every later state by (T alive, CT alive, bomb). Thin cells are pulled towards the overall rate.</summary>
public record FrequencyBaseline(double OverallRate, IReadOnlyDictionary<string, BaselineCell> Cells)
{
	#region Private Fields

	// How many "overall rate" observations every cell starts with.
	private const double Smoothing = 4d;

	#endregion

	#region Public Methods

	/// <summary>Builds the table from the undecided states of the training rounds.</summary>
	public static FrequencyBaseline Fit(IEnumerable<ExtractedRound> rounds)
	{
		var cells = new SortedDictionary<string, BaselineCell>(StringComparer.Ordinal);
		int wins = 0, total = 0;

		foreach (var round in rounds)
		{
			total++;
			wins += round.TerroristsWon ? 1 : 0;
			foreach (var moment in round.Moments.Where(m => m.State.DecidedTerroristWin is null))
			{
				var key = Key(moment.State);
				var cell = cells.GetValueOrDefault(key) ?? new BaselineCell(0, 0);
				cells[key] = new BaselineCell(cell.Wins + (round.TerroristsWon ? 1 : 0), cell.Total + 1);
			}
		}

		return new FrequencyBaseline(total == 0 ? 0.5 : (double)wins / total, cells);
	}

	/// <summary>The T win probability the table gives for a state.</summary>
	public double Predict(RoundState state)
	{
		if (state.DecidedTerroristWin is { } decided)
		{
			return decided ? 1d : 0d;
		}

		var cell = Cells.GetValueOrDefault(Key(state)) ?? new BaselineCell(0, 0);
		return (cell.Wins + Smoothing * OverallRate) / (cell.Total + Smoothing);
	}

	#endregion

	#region Private Methods

	private static string Key(RoundState state) => state is { TAlive: 5, CtAlive: 5, BombPlanted: false, SecondsIntoRound: 0f }
		? $"start:{state.TBuy}:{state.CtBuy}"
		: $"alive:{state.TAlive}:{state.CtAlive}:{(state.BombPlanted ? 1 : 0)}";

	#endregion
}
