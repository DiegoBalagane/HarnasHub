#region Usings

using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.PlayDiagnostics;

// Shows what the best-plays engine makes of real demos, so its thresholds can be checked. Not a test: nothing is asserted.
internal static class DiagnosticsCli
{
	#region Private Fields

	private const string Usage =
		"Użycie: HarnasHub.PlayDiagnostics <folder na timeline'y> <mapa> <T|CT> <plik .dem lub timeline> [...] [--rounds] "
		+ "[--kind=Any|Pistol|Eco|Force|Full]";

	private const string KindOption = "--kind=";

	#endregion

	#region Public Methods

	public static async Task<int> Main(string[] args)
	{
		Console.OutputEncoding = Encoding.UTF8;
		var showRounds = args.Contains("--rounds");
		var values = args.Where(a => a != "--rounds" && !a.StartsWith(KindOption, StringComparison.Ordinal)).ToList();
		var kind = RoundKind.Any;
		var option = args.FirstOrDefault(a => a.StartsWith(KindOption, StringComparison.Ordinal));
		if (values.Count < 4
			|| (option is not null && !Enum.TryParse(option[KindOption.Length..], ignoreCase: true, out kind))
			|| !Enum.TryParse<MapName>(values[1], ignoreCase: true, out var map)
			|| !Enum.TryParse<MapSide>(values[2], ignoreCase: true, out var side))
		{
			Console.Error.WriteLine(Usage);
			return 2;
		}

		var cacheFolder = Path.GetFullPath(values[0]);
		if (IsInRepository(cacheFolder))
		{
			Console.Error.WriteLine("Folder na timeline'y leży w repozytorium git. Wybierz inny, żeby nic z demek nie trafiło do commita.");
			return 2;
		}

		var timelines = await TimelineCache.ReadAsync(values.Skip(3).ToList(), cacheFolder, CancellationToken.None);
		var (rounds, plants, table) = Extract(timelines, map, side, kind);
		var layout = SiteLocator.Locate(map, plants, rounds);
		var report = new DiagnosticsReport(Console.Out, layout, side, kind);

		report.Layout(plants);
		if (showRounds)
		{
			report.Rounds(rounds);
		}

		report.Summary(rounds);
		report.Results(rounds, new TableChance(table));
		return 0;
	}

	#endregion

	#region Private Methods

	// The same steps as BestPlaysLoader, without the database and the storage.
	private static (List<SideRound>, List<KnownPlant>, List<TableRound>) Extract(
		IEnumerable<(string Name, DemoTimeline Timeline)> timelines, MapName map, MapSide side, RoundKind kind)
	{
		var rounds = new List<SideRound>();
		var plants = new List<KnownPlant>();
		var table = new List<TableRound>();
		foreach (var (name, timeline) in timelines)
		{
			var usable = RoundStateExtractor.Rounds(timeline);
			// Anonymised players have the numbers 1-10 in every demo, so the file stands for the series.
			table.AddRange(PlayExtractor.TableRounds(usable, name));
			if (timeline.MapName == map)
			{
				plants.AddRange(PlayExtractor.Plants(timeline));
				rounds.AddRange(PlayExtractor
					.SideRounds(timeline, usable, side, new PlayDemo(Guid.Empty, DateTime.UnixEpoch, name, name), kind)
					.OfKind(kind));
			}
		}

		return (rounds, plants, table);
	}

	private static bool IsInRepository(string folder)
	{
		for (var current = new DirectoryInfo(folder); current is not null; current = current.Parent)
		{
			// A directory in a normal clone and a file in a worktree.
			if (Path.Exists(Path.Combine(current.FullName, ".git")))
			{
				return true;
			}
		}

		return false;
	}

	#endregion
}
