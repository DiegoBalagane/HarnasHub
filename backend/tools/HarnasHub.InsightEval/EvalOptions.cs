#region Usings

using System.Globalization;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>A problem with what the user passed in; the message is shown as is.</summary>
public sealed class EvalInputException(string message) : Exception(message);

/// <summary>Command line of the evaluation tool. The work folder must lie outside any git repository, because it holds
/// coach comments.</summary>
public record EvalOptions(string Command, string Folder, string? ExportFile, string Set, string? Model, string Effort, decimal? MaxUsd)
{
	#region Public Fields

	/// <summary>Matches used for tuning.</summary>
	public const string Dev = "dev";

	/// <summary>Newest matches, set aside for the final check only.</summary>
	public const string Holdout = "holdout";

	/// <summary>How to call the tool.</summary>
	public const string Usage = """
		Użycie: HarnasHub.InsightEval <polecenie> <folder roboczy> [opcje]
		  init <folder> --export <plik.json>                       podział na dev i holdout (bez opłat)
		  estimate <folder> [--set dev|holdout]                    szacowany koszt (bez opłat)
		  run <folder> --model <id> --max-usd <kwota> [--set ...] [--effort medium]   PŁATNE wywołania API
		  judge <folder> --max-usd <kwota> [--set ...]             PŁATNE oceny modelu-sędziego
		  review <folder> [--set ...]                              opcjonalny arkusz ocen trenera (bez opłat)
		  report <folder> [--set ...]                              wyniki (bez opłat)
		""";

	#endregion

	#region Public Methods

	/// <summary>Parses and checks the arguments; throws <see cref="EvalInputException"/> when they can't be used.</summary>
	public static EvalOptions Parse(IReadOnlyList<string> args)
	{
		if (args.Count < 2 || args[0] is not ("init" or "estimate" or "run" or "judge" or "review" or "report") || args[1].StartsWith('-'))
		{
			throw new EvalInputException(Usage);
		}

		var options = new EvalOptions(args[0], Path.GetFullPath(args[1]), null, Dev, null, "medium", null);
		for (var i = 2; i < args.Count; i += 2)
		{
			var value = i + 1 < args.Count ? args[i + 1] : throw new EvalInputException($"Brak wartości opcji {args[i]}\n{Usage}");
			options = args[i] switch
			{
				"--export" => options with { ExportFile = Path.GetFullPath(value) },
				"--set" when value is Dev or Holdout => options with { Set = value },
				"--model" => options with { Model = value },
				"--effort" when value is "low" or "medium" or "high" or "xhigh" or "max" => options with { Effort = value },
				"--max-usd" when decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var usd) && usd > 0 =>
					options with { MaxUsd = usd },
				_ => throw new EvalInputException($"Nieznana opcja lub wartość: {args[i]} {value}\n{Usage}")
			};
		}

		if (options.Command == "init" && !File.Exists(options.ExportFile))
		{
			throw new EvalInputException($"Plik eksportu nie istnieje: {options.ExportFile ?? "(nie podano --export)"}");
		}

		if (options.Command == "run" && (options.Model is null || options.MaxUsd is null))
		{
			throw new EvalInputException("Płatne polecenie run wymaga --model i --max-usd.");
		}

		if (options.Command == "judge" && options.MaxUsd is null)
		{
			throw new EvalInputException("Płatne polecenie judge wymaga --max-usd.");
		}

		if (InRepository(options.Folder))
		{
			throw new EvalInputException($"Folder {options.Folder} leży w repozytorium git. Oceny trenera trzymaj poza repo.");
		}

		return options;
	}

	#endregion

	#region Private Methods

	// .git is a directory in a normal clone and a file in a worktree.
	private static bool InRepository(string folder)
	{
		for (var current = new DirectoryInfo(folder); current is not null; current = current.Parent)
		{
			if (Path.Exists(Path.Combine(current.FullName, ".git")))
			{
				return true;
			}
		}

		return false;
	}

	#endregion
}
