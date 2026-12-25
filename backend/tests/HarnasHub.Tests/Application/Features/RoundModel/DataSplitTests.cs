#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.RoundModel;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class DataSplitTests
{
	[Fact]
	public void Create_PutsTheNewestSeriesInTestAndNeverCutsASeries()
	{
		var matches = SyntheticMatches.Create(20, rounds: 1);

		var split = DataSplit.Create(matches, DataSplit.Empty);

		Assert.Equal(matches.Skip(14).Select(m => m.MatchKey), matches.Where(m => split.IsTest(m.MatchKey)).Select(m => m.MatchKey));
		Assert.All(split.Entries.GroupBy(e => e.SeriesKey), g => Assert.Single(g.Select(e => e.IsTest).Distinct()));
	}

	[Fact]
	public void Create_KeepsEarlierAssignmentsAndSplitsOnlyNewSeries()
	{
		var all = SyntheticMatches.Create(60, rounds: 1);
		var first = DataSplit.Create(all.Take(20).ToList(), DataSplit.Empty);

		var second = DataSplit.Create(all, first);

		Assert.All(all.Take(20), m => Assert.Equal(first.IsTest(m.MatchKey), second.IsTest(m.MatchKey)));
		Assert.Equal(12, all.Skip(20).Count(m => second.IsTest(m.MatchKey)));
		Assert.All(second.Entries.GroupBy(e => e.SeriesKey), g => Assert.Single(g.Select(e => e.IsTest).Distinct()));
	}

	[Fact]
	public void Create_GrowsTheTestPartWhenSeriesAreAddedOneAtATime()
	{
		var all = SyntheticMatches.Create(80, rounds: 1);
		var split = DataSplit.Create(all.Take(20).ToList(), DataSplit.Empty);

		for (var count = 22; count <= all.Count; count += 2)
		{
			var next = DataSplit.Create(all.Take(count).ToList(), split);

			Assert.All(all.Take(count - 2), m => Assert.Equal(split.IsTest(m.MatchKey), next.IsTest(m.MatchKey)));
			split = next;
		}

		// 30% of 80, give or take the last whole series.
		Assert.InRange(all.Count(m => split.IsTest(m.MatchKey)), 24, 25);
	}

	[Fact]
	public void Create_RemembersTestMatchesThatWereRemovedAndUploadedAgain()
	{
		var matches = SyntheticMatches.Create(20, rounds: 1);
		var tested = matches[^1];
		var first = DataSplit.Create(matches, DataSplit.Empty);

		var without = DataSplit.Create(matches.Take(18).ToList(), first);
		// Same game again, older date and a different series key.
		var again = tested with { SeriesKey = "changed", PlayedAtUtc = matches[0].PlayedAtUtc.AddDays(-1) };
		var last = DataSplit.Create([.. matches.Take(18), again], DataSplit.FromJson(without.ToJson()));

		Assert.True(last.IsTest(tested.MatchKey));
	}

	[Fact]
	public void Create_PutsANewMatchOfATestedSeriesInTest()
	{
		var matches = SyntheticMatches.Create(20, rounds: 1);
		var first = DataSplit.Create(matches, DataSplit.Empty);
		var rematch = matches[^1] with { MatchKey = "rematch", PlayedAtUtc = matches[0].PlayedAtUtc };

		Assert.True(DataSplit.Create([.. matches, rematch], first).IsTest("rematch"));
	}

	[Fact]
	public void FromJson_RoundTripsAndRefusesDamagedData()
	{
		var split = DataSplit.Create(SyntheticMatches.Create(10, rounds: 1), DataSplit.Empty);

		Assert.Equal(split.Entries, DataSplit.FromJson(split.ToJson()).Entries);
		Assert.Throws<JsonException>(() => DataSplit.FromJson("{}"));
	}
}
