#region Usings

using System.Text;
using HarnasHub.Infrastructure.Ai;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.InsightEval;

// Entry point. Deliberately not top-level statements: the test project also references the API's global Program class.
internal static class EvalCli
{
	#region Public Methods

	public static async Task<int> Main(string[] args)
	{
		Console.OutputEncoding = Encoding.UTF8;
		using var cancellation = new CancellationTokenSource();
		Console.CancelKeyPress += (_, e) =>
		{
			e.Cancel = true;
			cancellation.Cancel();
		};

		try
		{
			return await ExecuteAsync(EvalOptions.Parse(args), Console.Out, cancellation.Token);
		}
		catch (EvalInputException ex)
		{
			Console.Error.WriteLine(ex.Message);
			return 2;
		}
		catch (OperationCanceledException)
		{
			Console.Error.WriteLine("Przerwano. Zapytanie w toku mogło zostać naliczone.");
			return 130;
		}
	}

	#endregion

	#region Private Methods

	private static async Task<int> ExecuteAsync(EvalOptions options, TextWriter output, CancellationToken cancellationToken)
	{
		if (options.Command == "init")
		{
			var split = EvalWorkspace.Create(options.Folder, options.ExportFile!).Split;
			output.WriteLine($"Strojenie (dev): {split.Dev.Count}, kontrolne (holdout): {split.Holdout.Count}, bez danych dla modelu: {split.Unusable.Count}");
			return 0;
		}

		var workspace = EvalWorkspace.Open(options.Folder);
		var runner = new EvalRunner(
			workspace, settings => new ClaudeInsightGenerator(Options.Create(settings), new StderrLogger()), output);
		var judge = new JudgeRunner(workspace, new ClaudeJudge(Console.Error), output);
		var matches = workspace.Matches(options.Set);
		switch (options.Command)
		{
			case "estimate":
				runner.Estimate(options.Set, options.Effort);
				judge.Estimate(options.Set);
				return 0;
			case "run":
				return await runner.RunAsync(options.Set, options.Model!, options.Effort, options.MaxUsd!.Value, cancellationToken) ? 0 : 1;
			case "judge":
				return await judge.RunAsync(options.Set, options.MaxUsd!.Value, cancellationToken) ? 0 : 1;
			case "review":
				var book = EvalScorer.BuildReview(matches, workspace.Rows(options.Set), workspace.LoadReview(options.Set));
				var open = book.Matches.Sum(m => m.Findings.Count(f => f.Verdict is null));
				output.WriteLine($"{workspace.SaveReview(options.Set, book)}: {open} wniosków do oceny");
				return 0;
			default:
				var review = workspace.LoadReview(options.Set);
				var labels = EvalScorer.JudgeLabels(workspace.JudgeRows(options.Set));
				var scores = EvalScorer.Score(matches, workspace.Rows(options.Set), review, labels);
				var report = EvalReport.Render(options.Set, matches, scores, EvalScorer.Agreement(matches, review, labels));
				output.WriteLine(report);
				output.WriteLine(workspace.SaveReport(options.Set, report));
				return 0;
		}
	}

	#endregion

	#region Private Types

	private sealed class StderrLogger : ILogger<ClaudeInsightGenerator>
	{
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			if (IsEnabled(logLevel))
			{
				Console.Error.WriteLine($"{formatter(state, exception)} {exception?.Message}");
			}
		}
	}

	#endregion
}
