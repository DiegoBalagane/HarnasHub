#region Usings

using System.Text;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class RoundModelKeysTests
{
	[Fact]
	public void GameSignature_IgnoresWhoPlayedButNotWhatHappened()
	{
		var game = TrainingTimelines.Game();

		Assert.Equal(
			RoundModelKeys.GameSignature(game),
			RoundModelKeys.GameSignature(TrainingTimelines.Game(idOffset: 500, namePrefix: "Other")));
		Assert.NotEqual(RoundModelKeys.GameSignature(game), RoundModelKeys.GameSignature(TrainingTimelines.Game(variant: 5)));
	}

	[Fact]
	public void SeriesKey_DependsOnTheTenPlayersOnly()
	{
		var key = RoundModelKeys.SeriesKey(TrainingTimelines.Game());

		Assert.Equal(key, RoundModelKeys.SeriesKey(TrainingTimelines.Game(variant: 5, namePrefix: "Other")));
		Assert.NotEqual(key, RoundModelKeys.SeriesKey(TrainingTimelines.Game(idOffset: 500)));
	}

	[Fact]
	public async Task Anonymize_LeavesNoNameOrSteamIdAndKeepsTheRounds()
	{
		var game = TrainingTimelines.Game();

		var anonymous = TimelineAnonymizer.Anonymize(game);

		using var buffer = new MemoryStream();
		await DemoTimelineSerializer.SerializeAsync(buffer, anonymous, 5, CancellationToken.None);
		buffer.Position = 0;
		using var gzip = new System.IO.Compression.GZipStream(buffer, System.IO.Compression.CompressionMode.Decompress);
		var json = await new StreamReader(gzip, Encoding.UTF8).ReadToEndAsync();
		Assert.DoesNotContain("Secret", json);
		Assert.DoesNotContain("7656119", json);
		Assert.Equal(Enumerable.Range(1, 5).Select(i => (long)i), anonymous.Rounds[0].TerroristSteamIds);
		Assert.Equal(
			RoundStateExtractor.Extract(game).SelectMany(r => r.Moments).Select(m => m.State),
			RoundStateExtractor.Extract(anonymous).SelectMany(r => r.Moments).Select(m => m.State));
		Assert.Equal(RoundModelKeys.GameSignature(game), RoundModelKeys.GameSignature(anonymous));
	}
}
