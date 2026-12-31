#region Usings

using HarnasHub.Application.Features.ProBenchmarks.GetProCoverage;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>What is missing on each map.</summary>
public class GetProCoverageHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_list_every_map_with_gaps_first_and_count_what_still_waits()
	{
		await using var db = TestApplicationDbContext.Create();
		for (var i = 1; i <= 6; i++)
		{
			var demo = TrainingTimelines.Demo(i);
			demo.SeriesKey = $"series-{i % 2}";
			demo.TeamStatsVersion = i <= 4 ? TeamStatsJson.Version : null;
			db.TrainingDemos.Add(demo);
		}

		await db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetProCoverageHandler(db).Handle(new GetProCoverageQuery(), CancellationToken.None);

		Assert.Equal((15, 2), (result.Value.Goal, result.Value.PendingDemos));
		Assert.Equal(Enum.GetValues<MapName>().Length, result.Value.Maps.Count);
		var mirage = result.Value.Maps[^1];
		Assert.Equal((MapName.Mirage, 6, 2, ProCoverageStatus.Few, 4, 1),
			(mirage.Map, mirage.Demos, mirage.Series, mirage.Status, mirage.DemosNeeded, mirage.SeriesNeeded));
	}

	#endregion
}
