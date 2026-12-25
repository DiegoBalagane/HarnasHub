namespace HarnasHub.Application.Features.OpponentReport.Tendencies;

/// <summary>Pure detection of the same game analysed twice: same map, same (round, side, won) sequence and at least
/// <see cref="MinSharedPlayers"/> common opponent players.</summary>
public static class OpponentDemoDeduplicator
{
	#region Public Fields

	/// <summary>Common opponent SteamID64s needed to call two demos the same game.</summary>
	public const int MinSharedPlayers = 3;

	#endregion

	#region Public Methods

	/// <summary>Marks every later copy as <see cref="OpponentSourceStatus.Duplicate"/>; the order of
	/// <paramref name="items"/> decides which one is kept.</summary>
	public static List<OpponentFactsItem> Mark(IReadOnlyList<OpponentFactsItem> items)
	{
		var kept = new List<OpponentFactsItem>();
		var result = new List<OpponentFactsItem>(items.Count);

		foreach (var item in items)
		{
			if (item.Status != OpponentSourceStatus.Included)
			{
				result.Add(item);
			}
			else if (kept.Any(other => IsSameGame(other, item)))
			{
				result.Add(item with { Status = OpponentSourceStatus.Duplicate, Facts = null });
			}
			else
			{
				kept.Add(item);
				result.Add(item);
			}
		}

		return result;
	}

	#endregion

	#region Private Methods

	private static bool IsSameGame(OpponentFactsItem first, OpponentFactsItem second)
	{
		if (first.Map != second.Map || first.Facts is not { } a || second.Facts is not { } b || a.Rounds.Count == 0)
		{
			return false;
		}

		return a.Rounds.Select(r => (r.Number, r.Side, r.Won)).SequenceEqual(b.Rounds.Select(r => (r.Number, r.Side, r.Won)))
			&& a.Players.Select(p => p.SteamId64).Intersect(b.Players.Select(p => p.SteamId64)).Count() >= MinSharedPlayers;
	}

	#endregion
}
