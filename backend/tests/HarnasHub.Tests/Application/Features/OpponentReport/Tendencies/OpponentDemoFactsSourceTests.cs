#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentMatchRows;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Tendencies;

public class OpponentDemoFactsSourceTests
{
	#region Public Methods

	[Fact]
	public async Task Should_count_our_match_without_faceit_taking_the_other_team_through_a_side_swap()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedMatchAsync(dbContext, storage, Timeline([Round(1, MapSide.T, MapSide.T), Round(13, MapSide.CT, MapSide.T)]));

		var set = await LoadAsync(dbContext, storage);

		var item = Assert.Single(set.Included);
		Assert.Equal(OpponentSourceKind.Match, item.Kind);
		Assert.Equal([MapSide.T, MapSide.CT], item.Facts!.Rounds.Select(r => r.Side));
		Assert.Equal(Them, item.Facts.Players.Select(p => p.SteamId64).Order());
		Assert.Equal((1, 1), (set.Matches, set.MatchesWithDemo));
	}

	[Fact]
	public async Task Should_leave_out_excluded_players_and_other_opponents()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var timeline = Timeline([Round(1, MapSide.T, MapSide.T)]);
		await SeedMatchAsync(dbContext, storage, timeline, excluded: [11]);
		await SeedMatchAsync(dbContext, storage, timeline, opponent: "Someone else");

		var set = await LoadAsync(dbContext, storage);

		var item = Assert.Single(set.Items);
		Assert.DoesNotContain(item.Facts!.Players, p => p.SteamId64 == 11);
		Assert.Equal(1, set.Matches);
	}

	[Fact]
	public async Task Should_say_the_team_is_unknown_when_neither_side_can_be_placed()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedMatchAsync(dbContext, storage, Timeline([Round(1, MapSide.T, MapSide.T)]), ourTeam: [99]);

		var set = await LoadAsync(dbContext, storage);

		Assert.Equal(OpponentSourceStatus.TeamUnknown, Assert.Single(set.Items).Status);
	}

	[Fact]
	public async Task Should_mark_an_unreadable_timeline_and_keep_the_others()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var broken = await SeedMatchAsync(dbContext, storage, Timeline([Round(1, MapSide.T, MapSide.T)]));
		await SeedMatchAsync(dbContext, storage, Timeline([Round(1, MapSide.T, MapSide.CT)]));
		storage.Objects[dbContext.MatchDemoAnalyses.Single(a => a.MatchResultId == broken.Id).ObjectKey] = [1, 2, 3];

		var fresh = new TestFileStorage();
		foreach (var (key, bytes) in storage.Objects)
		{
			fresh.Objects[key] = bytes;
		}

		var set = await LoadAsync(dbContext, fresh);

		Assert.Equal(OpponentSourceStatus.Unreadable, set.Items.Single(i => i.SourceId == broken.Id).Status);
		Assert.Single(set.Included);
	}

	[Fact]
	public async Task Should_read_only_the_newest_matches()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		for (var i = 0; i <= OpponentDemoFactsSource.MaxMatches; i++)
		{
			var winners = Enumerable.Range(1, i + 1).Select(n => Round(n, MapSide.T, MapSide.T)).ToList();
			await SeedMatchAsync(dbContext, storage, Timeline(winners), playedAtUtc: start.AddDays(i));
		}

		var set = await LoadAsync(dbContext, storage);

		Assert.Equal(OpponentDemoFactsSource.MaxMatches, set.Items.Count);
		Assert.Equal(OpponentDemoFactsSource.MaxMatches + 1, set.MatchesWithDemo);
		Assert.DoesNotContain(set.Items, i => i.RoundsCount == 1);
	}

	[Fact]
	public async Task Should_count_an_uploaded_copy_of_our_match_only_once()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedMatchAsync(dbContext, storage, Timeline([Round(1, MapSide.T, MapSide.T)]));
		var copy = OpponentFactsExtractor.Extract(Timeline([Round(1, MapSide.T, MapSide.T)]), Them.ToHashSet());
		dbContext.OpponentDemoAnalyses.Add(OpponentDemoRows.Row(copy));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var set = await LoadAsync(dbContext, storage);

		Assert.Equal(OpponentSourceKind.Match, Assert.Single(set.Included).Kind);
		Assert.Equal(OpponentSourceStatus.Duplicate, set.Items.Single(i => i.Kind == OpponentSourceKind.Upload).Status);
	}

	#endregion

	#region Private Methods

	private static Task<OpponentFactsSet> LoadAsync(TestApplicationDbContext dbContext, TestFileStorage storage) =>
		OpponentDemoFactsSource.LoadAsync(dbContext, storage, NullLogger.Instance, "team x", CancellationToken.None);

	#endregion
}
