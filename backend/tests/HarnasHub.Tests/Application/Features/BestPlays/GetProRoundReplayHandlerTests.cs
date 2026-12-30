#region Usings

using HarnasHub.Application.Features.BestPlays.GetProRoundReplay;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class GetProRoundReplayHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(MapSide.T)]
	[InlineData(MapSide.CT)]
	public async Task Players_are_called_by_side_and_the_asked_side_is_ours(MapSide side)
	{
		var id = await SeedAsync();

		var replay = (await Handle(id, 2, side)).Value;

		Assert.Equal(side, replay.OurSide);
		Assert.Equal(
			["CT 1", "CT 2", "CT 3", "CT 4", "CT 5", "T 1", "T 2", "T 3", "T 4", "T 5"],
			replay.Players.Select(p => p.Name).Order(StringComparer.Ordinal));
		Assert.All(replay.Players, p => Assert.Equal(p.Side == side, p.Team == ReplayTeam.Ours));
	}

	[Fact]
	public async Task A_missing_demo_round_or_file_is_an_error()
	{
		var id = await SeedAsync();

		Assert.Equal("BestPlays.DemoNotFound", (await Handle(Guid.NewGuid(), 2, MapSide.T)).FirstError.Code);

		// The missing file comes first: a timeline once read stays cached and would hide it.
		var stored = _storage.Objects.ToList();
		_storage.Objects.Clear();
		Assert.Equal(MatchAnalysisErrors.TimelineUnavailable, (await Handle(id, 2, MapSide.T)).FirstError);

		stored.ForEach(o => _storage.Objects.Add(o.Key, o.Value));
		Assert.Equal(MatchAnalysisErrors.RoundNotFound, (await Handle(id, 99, MapSide.T)).FirstError);
	}

	#endregion

	#region Private Methods

	private Task<ErrorOr.ErrorOr<RoundReplayDto>> Handle(Guid demoId, int round, MapSide side) =>
		new GetProRoundReplayHandler(_db, _storage, NullLogger<GetProRoundReplayHandler>.Instance)
			.Handle(new GetProRoundReplayQuery(demoId, round, side), CancellationToken.None);

	private async Task<Guid> SeedAsync()
	{
		var demo = TrainingTimelines.Demo(1, rounds: 1);
		await TrainingTimelines.StoreAsync(_storage, demo.TimelineObjectKey, RoundTimelineFactory.Timeline());
		_db.TrainingDemos.Add(demo);
		await _db.SaveChangesAsync();
		return demo.Id;
	}

	#endregion
}
