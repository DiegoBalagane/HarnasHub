#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.GetOpponentDemoInsights;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentDemoRows;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.GetOpponentDemoInsights;

public class GetOpponentDemoInsightsHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_add_tendencies_per_map_from_resolved_demos_only()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var first = Facts([TRound(2, MapArea.B, 80f), TRound(3, MapArea.B, 85f)]);
		var second = Facts([TRound(2, MapArea.B, 80f), TRound(4, MapArea.B, 85f)]);
		dbContext.OpponentDemoAnalyses.AddRange(
			Row(first),
			Row(second),
			Row(first, map: MapName.Ancient),
			Row(),
			Row(first, opponentKey: "someone else"),
			Row(first, map: null));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await Handle(dbContext, new TestFileStorage());

		Assert.Equal(2, result.Maps.Count);
		Assert.Equal("Mirage", result.Maps[0].MapName);
		Assert.Equal(2, result.Maps[0].Demos);
		Assert.Equal(4, result.Maps[0].T.Rounds);
		Assert.Equal(3, result.Summary.IncludedDemos);
		Assert.Equal(6, result.Summary.Rounds);
		Assert.Equal(5, result.Sources.Count);
		Assert.Contains(result.Sources, s => s.Status == "TeamUnknown");
		Assert.Contains(result.Sources, s => s.Status == "MapOutsidePool");
	}

	[Fact]
	public async Task Should_fill_findings_and_players_from_our_match_without_faceit()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var rounds = Enumerable.Range(2, 8).Select(n => Round(n, MapSide.T, MapSide.T, Plant(DemoBombSite.B, 90f))).ToList();
		await OpponentMatchRows.SeedMatchAsync(dbContext, storage, Timeline(rounds));

		var result = await Handle(dbContext, storage);

		Assert.Equal((1, 1, 1), (result.Summary.Matches, result.Summary.MatchesWithDemo, result.Summary.IncludedDemos));
		Assert.Contains(result.Findings, f => f.Key == "Mirage:TTarget" && f.Count == 8 && f.Sample == 8);
		Assert.Equal(5, result.Players.Count);
		Assert.All(result.Players, p => Assert.Equal(1, p.MatchesAgainstUs));
		Assert.Equal("Match", Assert.Single(result.Sources).Kind);
	}

	[Fact]
	public async Task Should_be_empty_without_matches_and_demos()
	{
		await using var dbContext = TestApplicationDbContext.Create();

		var result = await Handle(dbContext, new TestFileStorage(isConfigured: false));

		Assert.False(result.Summary.StorageConfigured);
		Assert.Empty(result.Sources);
		Assert.Empty(result.Findings);
		Assert.Empty(result.Maps);
		Assert.Empty(result.Players);
	}

	[Theory]
	[InlineData("Team X", true)]
	[InlineData("", false)]
	public void Should_require_a_name(string name, bool valid)
	{
		Assert.Equal(valid, new GetOpponentDemoInsightsQueryValidator().Validate(new GetOpponentDemoInsightsQuery(name)).IsValid);
	}

	#endregion

	#region Private Methods

	private static async Task<OpponentDemoInsightsDto> Handle(TestApplicationDbContext dbContext, TestFileStorage storage) =>
		(await new GetOpponentDemoInsightsHandler(dbContext, storage, NullLogger<GetOpponentDemoInsightsHandler>.Instance)
			.Handle(new GetOpponentDemoInsightsQuery("Team X"), CancellationToken.None)).Value;

	#endregion
}
