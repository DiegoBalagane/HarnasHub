#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Results.AnalyzeDemo;

public class DuplicateMatchTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _dbContext = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_find_the_logged_match_of_the_same_game()
	{
		var game = Game("de_mirage");
		var logged = await LogAsync("Rywale", game);
		await LogAsync("Inni", Game("de_nuke"));

		var found = await DuplicateMatchFinder.FindAsync(_dbContext, _storage, game, CancellationToken.None);

		Assert.Equal((logged, "Rywale"), (found!.MatchResultId, found.Opponent));
		Assert.Null(await DuplicateMatchFinder.FindAsync(_dbContext, _storage, Game("de_inferno"), CancellationToken.None));
	}

	[Fact]
	public async Task Should_count_a_game_stored_twice_once_in_the_training_data()
	{
		var game = TrainingTimelines.Game();
		var usableRounds = RoundStateExtractor.Extract(game).Count;
		await LogAsync("Rywale", game);
		await LogAsync("Rywale jeszcze raz", game);
		// Our game uploaded as a pro demo too is not pro data; another pro game uploaded twice counts once.
		_dbContext.TrainingDemos.AddRange(
			ProDemo(RoundModelKeys.GameSignature(game), "a"),
			ProDemo("another-game", "b"),
			ProDemo("another-game", "c"));
		await _dbContext.SaveChangesAsync();

		var summary = await TrainingDataSummary.LoadAsync(_dbContext, _storage, CancellationToken.None);

		Assert.True(usableRounds > 0);
		Assert.Equal((1, 1, 20), (summary.MatchCount, summary.OwnMatchCount, summary.RoundCount));
	}

	#endregion

	#region Private Methods

	private static TrainingDemo ProDemo(string signature, string hash) => new()
	{
		Id = Guid.NewGuid(),
		RoundsCount = 20,
		GameSignature = signature,
		ContentHash = hash,
		TimelineObjectKey = $"training/demos/{hash}",
	};

	private static DemoTimeline Game(string map) => new(
		map, null, false, null, [new DemoTimelineRound(1, 0, 10, 20, Core.Enums.MapSide.T, default, [1], [2], null, null)], []);

	private async Task<Guid> LogAsync(string opponent, DemoTimeline timeline)
	{
		var result = new MatchResult { Id = Guid.NewGuid(), Opponent = opponent, PlayedAtUtc = DateTime.UtcNow };
		var key = MatchTimelineStorage.MatchKey(result.Id);
		await MatchTimelineStorage.SaveAsync(_storage, key, timeline, DemoTimelineSerializer.CurrentParserVersion, CancellationToken.None);
		_dbContext.MatchResults.Add(result);
		_dbContext.MatchDemoAnalyses.Add(new MatchDemoAnalysis
		{
			Id = Guid.NewGuid(),
			MatchResultId = result.Id,
			ObjectKey = key,
			RoundsCount = timeline.Rounds.Count,
			ParserVersion = DemoTimelineSerializer.CurrentParserVersion,
			CreatedAtUtc = DateTime.UtcNow,
		});
		await _dbContext.SaveChangesAsync();
		return result.Id;
	}

	#endregion
}
