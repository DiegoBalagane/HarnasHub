namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Groups points by distance, starting from the densest spot. Equal densities are settled by input order, so the
/// caller must pass the items in an order that depends only on their content.</summary>
public static class SpotClusterer
{
	#region Public Methods

	/// <summary>Disjoint groups: each is the still free neighbours of the densest remaining item.</summary>
	public static List<List<T>> Cluster<T>(IReadOnlyList<T> items, Func<T, Spot> at, float radius, float height)
	{
		var neighbours = Neighbours(items.Select(at).ToList(), radius, height);
		var counts = neighbours.Select(n => n.Count).ToArray();
		var taken = new bool[items.Count];
		var clusters = new List<List<T>>();
		var left = items.Count;

		while (left > 0)
		{
			var seed = -1;
			for (var i = 0; i < items.Count; i++)
			{
				if (!taken[i] && (seed < 0 || counts[i] > counts[seed]))
				{
					seed = i;
				}
			}

			var members = neighbours[seed].Where(i => !taken[i]).ToList();
			foreach (var member in members)
			{
				taken[member] = true;
				foreach (var other in neighbours[member])
				{
					counts[other]--;
				}
			}

			left -= members.Count;
			clusters.Add(members.Select(i => items[i]).ToList());
		}

		return clusters;
	}

	#endregion

	#region Private Methods

	// Every item counts itself as a neighbour; a grid of radius-sized cells keeps the search local.
	private static List<List<int>> Neighbours(List<Spot> spots, float radius, float height)
	{
		var grid = new Dictionary<(int, int), List<int>>();
		(int X, int Y) CellOf(Spot s) => ((int)MathF.Floor(s.X / radius), (int)MathF.Floor(s.Y / radius));

		for (var i = 0; i < spots.Count; i++)
		{
			var cell = CellOf(spots[i]);
			if (!grid.TryGetValue(cell, out var list))
			{
				grid[cell] = list = [];
			}

			list.Add(i);
		}

		var neighbours = new List<List<int>>(spots.Count);
		foreach (var spot in spots)
		{
			var (x, y) = CellOf(spot);
			var near = new List<int>();
			for (var dx = -1; dx <= 1; dx++)
			{
				for (var dy = -1; dy <= 1; dy++)
				{
					if (!grid.TryGetValue((x + dx, y + dy), out var list))
					{
						continue;
					}

					near.AddRange(list.Where(j =>
						MathF.Abs(spots[j].Z - spot.Z) <= height
						&& MathF.Pow(spots[j].X - spot.X, 2) + MathF.Pow(spots[j].Y - spot.Y, 2) <= radius * radius));
				}
			}

			near.Sort();
			neighbours.Add(near);
		}

		return neighbours;
	}

	#endregion
}
