#region Usings

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Files of one evaluation: a frozen copy of the export, the split, paid results and the coach's worksheets.</summary>
public class EvalWorkspace
{
	#region Private Fields

	private const decimal HoldoutShare = 0.3m;

	private static readonly JsonSerializerOptions Line = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
	};

	private static readonly JsonSerializerOptions Indented = new(Line) { WriteIndented = true };

	private readonly string _folder;

	#endregion

	#region Private Constructors

	private EvalWorkspace(string folder, InsightTestSetDto export, EvalSplit split)
	{
		_folder = folder;
		Export = export;
		Split = split;
	}

	#endregion

	#region Public Properties

	/// <summary>The frozen export.</summary>
	public InsightTestSetDto Export { get; }

	/// <summary>The fixed split.</summary>
	public EvalSplit Split { get; }

	#endregion

	#region Public Methods

	/// <summary>Creates the folder; refuses one that already has a split, so the held-out matches can't change.</summary>
	public static EvalWorkspace Create(string folder, string exportFile)
	{
		if (File.Exists(Path.Combine(folder, "split.json")))
		{
			throw new EvalInputException("Ten folder ma już podział. Dla nowego eksportu użyj nowego folderu.");
		}

		var export = Read<InsightTestSetDto>(exportFile);
		if (export.Matches is not { Count: > 0 })
		{
			throw new EvalInputException("Eksport nie zawiera meczów.");
		}

		var split = CreateSplit(export);
		Directory.CreateDirectory(folder);
		File.Copy(exportFile, Path.Combine(folder, "export.json"), overwrite: true);
		File.WriteAllText(Path.Combine(folder, "split.json"), JsonSerializer.Serialize(split, Indented));
		return new EvalWorkspace(folder, export, split);
	}

	/// <summary>Opens a folder made by <see cref="Create"/>.</summary>
	public static EvalWorkspace Open(string folder)
	{
		var split = Path.Combine(folder, "split.json");
		return File.Exists(split)
			? new EvalWorkspace(folder, Read<InsightTestSetDto>(Path.Combine(folder, "export.json")), Read<EvalSplit>(split))
			: throw new EvalInputException($"Folder {folder} nie jest zainicjowany. Zacznij od polecenia init.");
	}

	/// <summary>The newest 30% of usable matches are held out. The export lists matches oldest first, so adding newer
	/// matches later never moves a tuning match into the held-out set.</summary>
	public static EvalSplit CreateSplit(InsightTestSetDto export)
	{
		var usable = export.Matches.Where(m => m.AiInput is { Players.Count: > 0 }).Select(m => m.Match).ToList();
		if (usable.Count < 2)
		{
			throw new EvalInputException(
				$"Tylko {usable.Count} z {export.Matches.Count} meczów ma dane dla modelu (aiInput). Eksport starszy niż wersja 2 trzeba pobrać ponownie.");
		}

		var held = (int)Math.Ceiling(usable.Count * HoldoutShare);
		return new EvalSplit(
			usable[..^held], usable[^held..], export.Matches.Select(m => m.Match).Except(usable).ToList());
	}

	/// <summary>Matches of the tuning or held-out set.</summary>
	public IReadOnlyList<TestSetMatchDto> Matches(string set)
	{
		var names = set == EvalOptions.Holdout ? Split.Holdout : Split.Dev;
		return Export.Matches.Where(m => names.Contains(m.Match)).ToList();
	}

	/// <summary>All stored answers for the matches of a set.</summary>
	public IReadOnlyList<EvalRow> Rows(string set) => ReadLines<EvalRow>(ResultsFile, set, r => r.Match);

	/// <summary>All stored judge answers for the matches of a set.</summary>
	public IReadOnlyList<JudgeRow> JudgeRows(string set) => ReadLines<JudgeRow>(JudgeFile, set, r => r.Match);

	/// <summary>Saves an answer at once, so an interrupted run loses nothing already paid for.</summary>
	public void Append(EvalRow row) => File.AppendAllText(ResultsFile, JsonSerializer.Serialize(row, Line) + "\n");

	/// <summary>Saves a judge answer at once.</summary>
	public void Append(JudgeRow row) => File.AppendAllText(JudgeFile, JsonSerializer.Serialize(row, Line) + "\n");

	/// <summary>The worksheet of a set, or null before the first <c>review</c>.</summary>
	public ReviewBook? LoadReview(string set) => File.Exists(ReviewFile(set)) ? Read<ReviewBook>(ReviewFile(set)) : null;

	/// <summary>Writes the worksheet and returns its path.</summary>
	public string SaveReview(string set, ReviewBook book)
	{
		File.WriteAllText(ReviewFile(set), JsonSerializer.Serialize(book, Indented));
		return ReviewFile(set);
	}

	/// <summary>Writes the report and returns its path.</summary>
	public string SaveReport(string set, string markdown)
	{
		var file = Path.Combine(_folder, $"report-{set}.md");
		File.WriteAllText(file, markdown);
		return file;
	}

	#endregion

	#region Private Methods

	private string ResultsFile => Path.Combine(_folder, "results.jsonl");

	private string JudgeFile => Path.Combine(_folder, "judge.jsonl");

	private string ReviewFile(string set) => Path.Combine(_folder, $"review-{set}.json");

	private IReadOnlyList<T> ReadLines<T>(string file, string set, Func<T, string> match)
	{
		var names = Matches(set).Select(m => m.Match).ToHashSet();
		return File.Exists(file)
			? File.ReadLines(file).Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<T>(l, Line)!)
				.Where(r => names.Contains(match(r))).ToList()
			: [];
	}

	private static T Read<T>(string file)
	{
		try
		{
			return JsonSerializer.Deserialize<T>(File.ReadAllText(file), Line) ?? throw new JsonException("pusty plik");
		}
		catch (JsonException ex)
		{
			throw new EvalInputException($"Nie można odczytać {file}: {ex.Message}");
		}
	}

	#endregion
}
