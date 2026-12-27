namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Finds the maximal combinations: sets of items that repeat in enough rows and cannot take another item
/// without losing a row (closed frequent itemsets).</summary>
public static class ClosedSetMiner
{
	#region Public Methods

	/// <summary>Every closed set of at least <paramref name="minItems"/> items found in at least
	/// <paramref name="minRows"/> rows, with the indices of those rows.</summary>
	public static List<(List<int> Items, List<int> Rows)> Mine(IReadOnlyList<IReadOnlySet<int>> rows, int minRows, int minItems)
	{
		var found = new List<(List<int>, List<int>)>();
		if (rows.Count < minRows)
		{
			return found;
		}

		var holders = new SortedDictionary<int, List<int>>();
		for (var row = 0; row < rows.Count; row++)
		{
			foreach (var item in rows[row])
			{
				if (!holders.TryGetValue(item, out var list))
				{
					holders[item] = list = [];
				}

				list.Add(row);
			}
		}

		var frequent = holders.Where(h => h.Value.Count >= minRows).Select(h => h.Key).ToList();
		var all = Enumerable.Range(0, rows.Count).ToList();
		Extend(Closure(rows, all), all, int.MinValue);
		return found;

		// Each closed set is reached once: an extension is kept only if it adds no item smaller than the one added.
		void Extend(List<int> set, List<int> support, int core)
		{
			if (set.Count >= minItems)
			{
				found.Add((set, support));
			}

			foreach (var item in frequent)
			{
				if (item <= core || set.Contains(item))
				{
					continue;
				}

				var narrowed = support.Where(row => rows[row].Contains(item)).ToList();
				if (narrowed.Count < minRows)
				{
					continue;
				}

				var closed = Closure(rows, narrowed);
				if (closed.Where(i => i < item).All(set.Contains))
				{
					Extend(closed, narrowed, item);
				}
			}
		}
	}

	#endregion

	#region Private Methods

	private static List<int> Closure(IReadOnlyList<IReadOnlySet<int>> rows, List<int> support)
	{
		var common = new HashSet<int>(rows[support[0]]);
		foreach (var row in support.Skip(1))
		{
			common.IntersectWith(rows[row]);
		}

		return common.Order().ToList();
	}

	#endregion
}
