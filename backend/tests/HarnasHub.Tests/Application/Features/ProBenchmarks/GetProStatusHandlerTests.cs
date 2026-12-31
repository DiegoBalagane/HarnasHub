#region Usings

using HarnasHub.Application.Features.ProBenchmarks.GetProStatus;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>What the status of the pro values says for a map.</summary>
public class GetProStatusHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_say_there_is_nothing_to_compare_with_without_pro_demos()
	{
		var result = await new GetProStatusHandler(_db).Handle(new GetProStatusQuery(MapName.Mirage), CancellationToken.None);

		Assert.Equal(new ProStatusDto(ProStatusKind.None, 0, TeamBenchmarkAggregator.FullDemos), result.Value);
	}

	[Fact]
	public async Task Should_say_all_maps_when_only_they_have_values()
	{
		_db.ProTeamBenchmarks.Add(ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5, map: null));
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetProStatusHandler(_db).Handle(new GetProStatusQuery(MapName.Mirage), CancellationToken.None);

		Assert.Equal(ProStatusKind.AllMaps, result.Value.Status);
	}

	[Fact]
	public async Task Should_say_the_map_when_it_has_a_full_value_of_its_own()
	{
		_db.ProTeamBenchmarks.Add(ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5));
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetProStatusHandler(_db).Handle(new GetProStatusQuery(MapName.Mirage), CancellationToken.None);

		Assert.Equal(ProStatusKind.Map, result.Value.Status);
	}

	#endregion
}
