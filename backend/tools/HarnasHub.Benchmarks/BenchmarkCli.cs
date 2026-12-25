#region Usings

using System.Text;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Infrastructure.Demos;

#endregion

namespace HarnasHub.Benchmarks;

// Entry point. Deliberately not top-level statements: the test project also references the API's global Program class.
internal static class BenchmarkCli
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
			var options = BenchmarkOptions.Parse(args);
			var run = new BenchmarkRun(new DemoFileParser(), Console.Out);
			var report = await run.ExecuteAsync(options, cancellation.Token);
			return report.Demos.Count > 0 ? 0 : 1;
		}
		catch (Exception ex) when (ex is BenchmarkInputException or RoleFileException)
		{
			Console.Error.WriteLine(ex.Message);
			return 2;
		}
		catch (OperationCanceledException)
		{
			Console.Error.WriteLine("Przerwano.");
			return 130;
		}
	}

	#endregion
}
