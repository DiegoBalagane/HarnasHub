#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.RoundModel.Shared;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>Where one match was put.</summary>
public record SplitEntry(string MatchKey, string SeriesKey, bool IsTest);

/// <summary>The remembered train/test assignment of every match ever split. Entries of matches that are gone are kept, so
/// a match that was once tested on can never come back as training data.</summary>
public record DataSplit(IReadOnlyList<SplitEntry> Entries)
{
	#region Public Fields

	/// <summary>Share of all matches the test part aims for.</summary>
	public const double TestShare = 0.3;

	/// <summary>A split with no history.</summary>
	public static DataSplit Empty { get; } = new([]);

	#endregion

	#region Public Methods

	/// <summary>Extends <paramref name="previous"/> with <paramref name="matches"/>. Matches linked by series or match key
	/// move together: a known group keeps its part (test wins), and of the new groups the newest go to test until the test
	/// part holds <see cref="TestShare"/> of all the matches given.</summary>
	public static DataSplit Create(IReadOnlyList<RoundModelMatch> matches, DataSplit previous)
	{
		var groups = Group(
			[.. previous.Entries.Select(e => (e.MatchKey, e.SeriesKey)), .. matches.Select(m => (m.MatchKey, m.SeriesKey))]);
		var testGroups = previous.Entries.Where(e => e.IsTest).Select(e => groups[e.MatchKey]).ToHashSet();
		var knownGroups = previous.Entries.Select(e => groups[e.MatchKey]).ToHashSet();

		var newGroups = matches
			.DistinctBy(m => m.MatchKey)
			.GroupBy(m => groups[m.MatchKey])
			.Where(g => !knownGroups.Contains(g.Key))
			.OrderByDescending(g => g.Max(m => m.PlayedAtUtc))
			.ThenBy(g => g.Key, StringComparer.Ordinal)
			.ToList();

		// The target counts every match of this run, old and new, so demos added a few at a time still grow the test part.
		var sizes = matches.DistinctBy(m => m.MatchKey).CountBy(m => groups[m.MatchKey]).ToDictionary();
		var target = (int)Math.Round(sizes.Values.Sum() * TestShare, MidpointRounding.AwayFromZero);
		var taken = sizes.Where(g => testGroups.Contains(g.Key)).Sum(g => g.Value);
		foreach (var group in newGroups.TakeWhile(_ => taken < target))
		{
			taken += group.Count();
			testGroups.Add(group.Key);
		}

		var entries = previous.Entries
			.Select(e => e with { IsTest = testGroups.Contains(groups[e.MatchKey]) })
			.Concat(matches.Select(m => new SplitEntry(m.MatchKey, m.SeriesKey, testGroups.Contains(groups[m.MatchKey]))))
			.Distinct()
			.OrderBy(e => e.MatchKey, StringComparer.Ordinal)
			.ThenBy(e => e.SeriesKey, StringComparer.Ordinal)
			.ToList();

		return new DataSplit(entries);
	}

	/// <summary>Whether the match belongs to the test part; false for a match this split has never seen.</summary>
	public bool IsTest(string matchKey) => Entries.Any(e => e.MatchKey == matchKey && e.IsTest);

	/// <summary>JSON form for storage.</summary>
	public string ToJson() => JsonSerializer.Serialize(this, RoundModelJson.Options);

	/// <summary>Reads a stored split; throws <see cref="JsonException"/> on damaged data, because silently starting an
	/// empty one would let test matches back into training.</summary>
	public static DataSplit FromJson(string json) =>
		JsonSerializer.Deserialize<DataSplit>(json, RoundModelJson.Options) is { Entries: not null } split
			? split
			: throw new JsonException("Zapisany podział danych jest pusty.");

	#endregion

	#region Private Methods

	// Union-find over match and series keys; returns the group label of every match key.
	private static Dictionary<string, string> Group(List<(string MatchKey, string SeriesKey)> pairs)
	{
		var parent = new Dictionary<string, string>(StringComparer.Ordinal);

		string Find(string node)
		{
			parent.TryAdd(node, node);
			while (parent[node] != node)
			{
				node = parent[node] = parent[parent[node]];
			}

			return node;
		}

		foreach (var (match, series) in pairs)
		{
			var a = Find("m:" + match);
			var b = Find("s:" + series);
			if (a != b)
			{
				parent[a] = b;
			}
		}

		return pairs.Select(p => p.MatchKey).Distinct().ToDictionary(k => k, k => Find("m:" + k));
	}

	#endregion
}
