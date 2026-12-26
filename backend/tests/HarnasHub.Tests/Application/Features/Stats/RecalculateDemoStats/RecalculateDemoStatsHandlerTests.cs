#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Stats.RecalculateDemoStats;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.Stats.RecalculateDemoStats;

public class RecalculateDemoStatsHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task PreviewReportsTheChangeAndWritesNothing()
	{
		var (dbContext, storage, row) = await ArrangeAsync(adr: 100);

		var result = await Handler(dbContext, storage).Handle(new RecalculateDemoStatsCommand(false), CancellationToken.None);

		var change = Assert.Single(result.Value.Changes);
		Assert.Equal(0, change.OldKast);
		Assert.Equal(100, change.NewKast);
		// Every number a run may rewrite is in the preview, not only the headline ones.
		Assert.Equal((row.Assists, row.EntryKills, row.EntryDeaths), (change.OldAssists, change.OldEntryKills, change.OldEntryDeaths));
		Assert.Equal((0, 0, 1), (change.NewAssists, change.NewEntryKills, change.NewEntryDeaths));
		// The report names the player and the match, so a manager can tell what would change.
		Assert.NotEmpty(change.PlayerName);
		Assert.Equal(row.MatchResultId, Assert.Single(result.Value.Matches).MatchResultId);
		Assert.Equal(0, (await dbContext.PlayerMatchStats.AsNoTracking().SingleAsync(s => s.Id == row.Id)).KastPercentage);
	}

	[Fact]
	public async Task ApplyRewritesTheRowFromTheStoredTimeline()
	{
		var (dbContext, storage, row) = await ArrangeAsync(adr: 100);

		await Handler(dbContext, storage).Handle(new RecalculateDemoStatsCommand(true), CancellationToken.None);

		var saved = await dbContext.PlayerMatchStats.AsNoTracking().SingleAsync(s => s.Id == row.Id);
		Assert.Equal(100, saved.KastPercentage);
		Assert.Equal(1, saved.Deaths);
	}

	[Fact]
	public async Task RowWithADifferentAdrIsLeftAlone()
	{
		var (dbContext, storage, row) = await ArrangeAsync(adr: 55);

		var result = await Handler(dbContext, storage).Handle(new RecalculateDemoStatsCommand(true), CancellationToken.None);

		Assert.Empty(result.Value.Changes);
		Assert.Equal(row.Id, Assert.Single(result.Value.Skipped).StatId);
	}

	#endregion

	#region Private Methods

	private static RecalculateDemoStatsHandler Handler(IApplicationDbContext dbContext, TestFileStorage storage) =>
		new(dbContext, storage, new TestRealtimeNotifier(), NullLogger<RecalculateDemoStatsHandler>.Instance);

	// Player 1 dies and is traded, so the stored "0% KAST" is what the old counting produced.
	private static async Task<(TestApplicationDbContext, TestFileStorage, PlayerMatchStat)> ArrangeAsync(double adr)
	{
		var dbContext = new TestApplicationDbContext(new DbContextOptionsBuilder<TestApplicationDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
		var storage = new TestFileStorage();
		var match = MatchTimelineFactory.Result();
		var timeline = MatchTimelineFactory.Timeline(
			[MatchTimelineFactory.Round(1, MapSide.CT)],
			kills: [MatchTimelineFactory.Kill(1, 3, 1, seconds: 10f), MatchTimelineFactory.Kill(1, 2, 3, seconds: 12f)]) with
		{
			Stats = new DemoParseResult(1, MapName.Mirage,
				[new DemoPlayerStats(1, "p1", 0, 1, 0, 0, 100, 0, 1, 0, 0, 0, new Dictionary<int, int>(), [])], [])
		};

		await MatchTimelineAttacher.AttachAsync(dbContext, storage, match.Id, timeline, DemoTimelineSerializer.CurrentParserVersion, [1, 2], CancellationToken.None);
		var row = new PlayerMatchStat
		{
			Id = Guid.NewGuid(),
			MatchResultId = match.Id,
			DemoPlayerName = "p1",
			Deaths = 1,
			Adr = adr,
			EntryDeaths = 1,
			KastPercentage = 0,
			CreatedAtUtc = DateTime.UtcNow
		};
		dbContext.MatchResults.Add(match);
		dbContext.PlayerMatchStats.Add(row);
		await dbContext.SaveChangesAsync();

		return (dbContext, storage, row);
	}

	#endregion
}
