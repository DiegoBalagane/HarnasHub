#region Usings

using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Benchmarks;
using HarnasHub.Infrastructure.Demos;
using HarnasHub.Tests.Application.Features.MatchAnalysis;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Tools.Benchmarks;

public sealed class BenchmarkRunTests : IDisposable
{
	#region Private Fields

	private readonly string _root = Directory.CreateTempSubdirectory("harnashub-bench-").FullName;

	#endregion

	#region Constructors

	public BenchmarkRunTests() => Directory.CreateDirectory(Demos);

	#endregion

	#region Private Properties

	private string Demos => Path.Combine(_root, "demos");

	private string Output => Path.Combine(_root, "out");

	#endregion

	#region Public Methods

	public void Dispose() => Directory.Delete(_root, recursive: true);

	[Fact]
	public async Task Execute_SkipsAndReportsUnusableFiles()
	{
		Demo("a.dem", "good");
		Demo("b-copy.dem", "good");
		Demo("c.dem", "damaged");
		Demo("d.dem", "empty");
		Demo("e.dem", "newer");
		Demo("f.dem.zst", "packed");
		Demo("notes.txt", "ignored");

		var report = await RunAsync(new FakeParser());

		Assert.Equal("a.dem", Assert.Single(report.Demos).File);
		Assert.Equal(["b-copy.dem", "c.dem", "d.dem", "e.dem", "f.dem.zst"], report.Skipped.Select(s => s.File));
		Assert.True(File.Exists(Path.Combine(Output, "benchmarks.json")));
		Assert.True(File.Exists(Path.Combine(Output, "report.json")));
		Assert.Single(Directory.GetFiles(Path.Combine(Output, "timelines")));
	}

	[Fact]
	public async Task Execute_ReusesTheStoredTimeline_WithPositions()
	{
		Demo("a.dem", "good");
		var parser = new FakeParser();

		await RunAsync(parser);
		var second = await RunAsync(parser);

		Assert.Equal(1, parser.Calls);
		var demo = Assert.Single(second.Demos);
		Assert.True(demo.FromCache);
		Assert.Equal(2, demo.PositionSamples);
		Assert.Equal(DemoCollectors.Positions, parser.Options!.Collectors & DemoCollectors.Positions);
	}

	[Fact]
	public async Task Execute_WritesNoNamesOrSteamIdsIntoTheValues()
	{
		Demo("a.dem", "good");

		await RunAsync(new FakeParser());

		var values = await File.ReadAllTextAsync(Path.Combine(Output, "benchmarks.json"));
		Assert.DoesNotContain("steam", values, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("\"p1\"", values);
		Assert.Contains("brak danych", values);
		var template = await File.ReadAllTextAsync(Path.Combine(Output, "roles.template.json"));
		Assert.NotNull(RoleMap.Parse(template));
		Assert.Contains("\"1\": \"\"", template);
	}

	[Fact]
	public async Task Execute_KeepsEarlierValues_WhenNoDemoIsUsable()
	{
		Demo("a.dem", "damaged");
		Directory.CreateDirectory(Output);
		var values = Path.Combine(Output, "benchmarks.json");
		await File.WriteAllTextAsync(values, "earlier");

		var report = await RunAsync(new FakeParser());

		Assert.Empty(report.Demos);
		Assert.Equal("earlier", await File.ReadAllTextAsync(values));
	}

	[Fact]
	public async Task Execute_SkipsAFileTheRealParserCannotRead()
	{
		Demo("garbage.dem", "this is not a demo at all");

		var report = await RunAsync(new DemoFileParser());

		Assert.Empty(report.Demos);
		Assert.Equal("garbage.dem", Assert.Single(report.Skipped).File);
	}

	[Fact]
	public void Calculate_GivesEachTeamTheNumbersOfItsOwnAnalysis()
	{
		var timeline = FakeParser.Timeline();

		var both = ProDemoMetrics.Calculate(timeline);

		Assert.Equal([1L, 2L, 3L, 4L], both.Players.Select(p => p.SteamId64));
		foreach (var team in new[] { DemoTimelineFactory.TeamA, DemoTimelineFactory.TeamB })
		{
			var own = HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics.PlayerMetricCalculator.Calculate(
				HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis.AnalysisContext.Create(timeline, team), []);
			foreach (var player in own.Players)
			{
				Assert.Equal(player.Metrics, both.Players.Single(p => p.SteamId64 == player.SteamId64).Metrics);
			}
		}
	}

	[Fact]
	public void Parse_RejectsFoldersInsideAGitRepository()
	{
		var repository = Path.Combine(_root, "repo");
		Directory.CreateDirectory(Path.Combine(repository, ".git"));

		var error = Assert.Throws<BenchmarkInputException>(() => BenchmarkOptions.Parse([Demos, Path.Combine(repository, "out")]));

		Assert.Contains("poza repo", error.Message);
	}

	[Theory]
	[InlineData("--min-players", "0")]
	[InlineData("--unknown", "x")]
	public void Parse_RejectsBadOptions(string option, string value) =>
		Assert.Throws<BenchmarkInputException>(() => BenchmarkOptions.Parse([Demos, Output, option, value]));

	#endregion

	#region Private Methods

	private void Demo(string name, string content) => File.WriteAllText(Path.Combine(Demos, name), content);

	private Task<RunReport> RunAsync(IDemoParser parser) =>
		new BenchmarkRun(parser, TextWriter.Null).ExecuteAsync(BenchmarkOptions.Parse([Demos, Output]), CancellationToken.None);

	#endregion

	#region Private Types

	// Answers by what the file says, standing in for the parsing library.
	private sealed class FakeParser : IDemoParser
	{
		public int Calls { get; private set; }

		public DemoParseOptions? Options { get; private set; }

		public static DemoTimeline Timeline() =>
			MatchTimelineFactory.Timeline(
				[MatchTimelineFactory.Round(1, MapSide.T), MatchTimelineFactory.Round(2, MapSide.CT, teamAOnT: false)],
				[MatchTimelineFactory.Economy(1, 800, 800), MatchTimelineFactory.Economy(2, 5000, 5000, teamAOnT: false)],
				[
					MatchTimelineFactory.Kill(1, 1, 3, isOpening: true),
					MatchTimelineFactory.Kill(1, 4, 1, seconds: 12f),
					MatchTimelineFactory.Kill(2, 3, 2, isOpening: true, teamAOnT: false)
				]) with
			{
				Positions = [new DemoPlayerTrack(1, 1, MapSide.T, 0, [0, 0, 0, 10, 0, 0], null, [100, 100], ["ak47", "ak47"])]
			};

		public Task<DemoParseResult> ParseAsync(Stream demoStream, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public async Task<DemoTimeline> ParseAsync(Stream demoStream, DemoParseOptions options, CancellationToken cancellationToken)
		{
			Calls++;
			Options = options;
			using var reader = new StreamReader(demoStream, Encoding.UTF8);

			return await reader.ReadToEndAsync(cancellationToken) switch
			{
				"good" => Timeline(),
				"empty" => Timeline() with { Kills = [] },
				"newer" => throw new UnsupportedDemoVersionException(99999, new InvalidOperationException()),
				_ => throw new EndOfStreamException("truncated")
			};
		}
	}

	#endregion
}
