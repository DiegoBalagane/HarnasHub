#region Usings

using HarnasHub.Application.Features.MatchAnalysis.ExcludePlayer;
using HarnasHub.Application.Features.MatchAnalysis.IncludePlayer;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.Results.DeleteResult;
using HarnasHub.Application.Features.Roster.DeleteTeamMember;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Stored metrics follow the match's timeline: attach, re-attach, exclusions and deletion.</summary>
public class PlayerMetricStoreTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Attaching_stores_every_metric_of_our_players_only()
	{
		var match = await SeedAsync(DemoTimelineFactory.TeamA);

		var rows = _db.PlayerMatchMetrics.Where(m => m.MatchResultId == match.Id).ToList();

		Assert.Equal(DemoTimelineFactory.TeamA, rows.Select(r => r.SteamId64).Distinct().Order());
		var opening = Assert.Single(rows, r => r.SteamId64 == 1 && r.MetricId == (int)PlayerMetricId.OpeningSuccess);
		Assert.Equal((MapSide.T, 1, 1, true), (opening.Side, opening.Numerator, opening.SampleSize, opening.Collected));
	}

	[Fact]
	public async Task Attaching_again_replaces_the_rows()
	{
		var match = await SeedAsync(DemoTimelineFactory.TeamA);
		var before = _db.PlayerMatchMetrics.Count();

		await AttachAsync(match.Id, DemoTimelineFactory.TeamA);

		Assert.Equal(before, _db.PlayerMatchMetrics.Count());
	}

	[Fact]
	public async Task Unresolved_team_stores_nothing()
	{
		await SeedAsync([]);

		Assert.Empty(_db.PlayerMatchMetrics);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Excluding_removes_the_player_and_including_brings_them_back(bool storageReadable)
	{
		var match = await SeedAsync(DemoTimelineFactory.TeamA);
		var storage = storageReadable ? _storage : new TestFileStorage(isConfigured: false);

		await new ExcludePlayerHandler(_db, storage, NullLogger<ExcludePlayerHandler>.Instance)
			.Handle(new ExcludePlayerCommand(match.Id, 2), CancellationToken.None);

		Assert.Equal([1L], _db.PlayerMatchMetrics.Select(m => m.SteamId64).Distinct().ToList());

		await new IncludePlayerHandler(_db, _storage, NullLogger<IncludePlayerHandler>.Instance)
			.Handle(new IncludePlayerCommand(match.Id, 2), CancellationToken.None);

		Assert.Equal([1L, 2L], _db.PlayerMatchMetrics.Select(m => m.SteamId64).Distinct().ToList().Order());
	}

	[Fact]
	public async Task Deleting_the_match_deletes_its_metrics()
	{
		var match = await SeedAsync(DemoTimelineFactory.TeamA);

		await new DeleteResultHandler(_db, new TestRealtimeNotifier(), _storage)
			.Handle(new DeleteResultCommand(match.Id), CancellationToken.None);

		Assert.Empty(_db.PlayerMatchMetrics);
	}

	[Fact]
	public async Task Deleting_an_account_deletes_only_that_players_metrics()
	{
		await SeedAsync(DemoTimelineFactory.TeamA);
		var user = new User { Id = Guid.NewGuid(), SteamId64 = "1" };
		_db.Users.Add(user);
		await _db.SaveChangesAsync(CancellationToken.None);

		await new DeleteTeamMemberHandler(_db, new TestCurrentUserService(Guid.NewGuid(), "Manager"), new TestRealtimeNotifier(), new TestFileStorage(), new TestStorageOwnership())
			.Handle(new DeleteTeamMemberCommand(user.Id), CancellationToken.None);

		Assert.Equal([2L], _db.PlayerMatchMetrics.Select(m => m.SteamId64).Distinct().ToList());
	}

	#endregion

	#region Private Methods

	private async Task<MatchResult> SeedAsync(long[] ourTeam)
	{
		var match = MatchTimelineFactory.Result(1, 0);
		_db.MatchResults.Add(match);
		await _db.SaveChangesAsync(CancellationToken.None);
		await AttachAsync(match.Id, ourTeam);
		return match;
	}

	private Task AttachAsync(Guid matchId, long[] ourTeam)
	{
		var timeline = MatchTimelineFactory.Timeline(
			[MatchTimelineFactory.Round(1, MapSide.T)],
			[MatchTimelineFactory.Economy(1, 800, 800)],
			[MatchTimelineFactory.Kill(1, 1, 3, isOpening: true)]);

		return MatchTimelineAttacher.AttachAsync(
			_db, _storage, matchId, timeline, DemoTimelineSerializer.CurrentParserVersion, ourTeam, CancellationToken.None);
	}

	#endregion
}
