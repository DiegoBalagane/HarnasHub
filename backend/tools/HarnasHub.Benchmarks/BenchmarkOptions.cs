#region Usings

using System.Globalization;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>A problem with what the user passed in; the message is shown as is.</summary>
public sealed class BenchmarkInputException(string message) : Exception(message);

/// <summary>Command line of the benchmark tool. Both folders must lie outside any git repository, so demos, parsed
/// timelines and results can't end up committed.</summary>
public record BenchmarkOptions(string DemoFolder, string OutputFolder, string? RolesFile, int MinimumPlayers)
{
	#region Public Fields

	/// <summary>Fewest players with a big enough sample a group needs before it gets a value (a starting estimate).</summary>
	public const int DefaultMinimumPlayers = 5;

	/// <summary>How to call the tool.</summary>
	public const string Usage = "Użycie: HarnasHub.Benchmarks <folder z demkami> <folder wyników> [--roles <plik.json>] [--min-players <n>]";

	#endregion

	#region Public Methods

	/// <summary>Parses and checks the arguments; throws <see cref="BenchmarkInputException"/> when they can't be used.</summary>
	public static BenchmarkOptions Parse(IReadOnlyList<string> args)
	{
		var folders = new List<string>();
		string? roles = null;
		var minimumPlayers = DefaultMinimumPlayers;

		for (var i = 0; i < args.Count; i++)
		{
			switch (args[i])
			{
				case "--roles" when i + 1 < args.Count:
					roles = Path.GetFullPath(args[++i]);
					break;
				case "--min-players" when i + 1 < args.Count
					&& int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count > 0:
					minimumPlayers = count;
					i++;
					break;
				default:
					if (args[i].StartsWith('-'))
					{
						throw new BenchmarkInputException($"Nieznana lub niepełna opcja: {args[i]}\n{Usage}");
					}

					folders.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[i])));
					break;
			}
		}

		if (folders.Count != 2)
		{
			throw new BenchmarkInputException(Usage);
		}

		if (!Directory.Exists(folders[0]))
		{
			throw new BenchmarkInputException($"Folder z demkami nie istnieje: {folders[0]}");
		}

		if (roles is not null && !File.Exists(roles))
		{
			throw new BenchmarkInputException($"Plik ról nie istnieje: {roles}");
		}

		foreach (var folder in folders)
		{
			if (FindRepository(folder) is { } repository)
			{
				throw new BenchmarkInputException(
					$"Folder {folder} leży w repozytorium git ({repository}). Demki i wyniki trzymaj poza repo.");
			}
		}

		return new BenchmarkOptions(folders[0], folders[1], roles, minimumPlayers);
	}

	#endregion

	#region Private Methods

	// .git is a directory in a normal clone and a file in a worktree.
	private static string? FindRepository(string folder)
	{
		for (var current = new DirectoryInfo(folder); current is not null; current = current.Parent)
		{
			var git = Path.Combine(current.FullName, ".git");
			if (Directory.Exists(git) || File.Exists(git))
			{
				return current.FullName;
			}
		}

		return null;
	}

	#endregion
}
