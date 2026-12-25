using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HarnasHub.Tests.Application.Features.OpponentReport.Shared;

public class FaceitSyncProgressTests
{
	#region Public Methods

	[Fact]
	public async Task Should_keep_the_matches_of_earlier_players_when_faceit_fails_midway()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var client = new TestFaceitClient();
		client.Histories["p1"] = [new FaceitHistoryItem("m1", DateTime.UtcNow.AddDays(-1), "championship", "ESEA", "FINISHED")];
		client.Stats["m1"] = [TestFaceitClient.MapStats("de_mirage", ["p1", "a", "b", "c", "d"], ["e", "f", "g", "h", "i"])];

		await Assert.ThrowsAsync<HttpRequestException>(() => FaceitSync.SyncHistoryAsync(
			dbContext, client, ["p1", "p2"], DateTime.UtcNow, CancellationToken.None,
			fraction => client.ThrowOnCall = fraction > 0 ? new HttpRequestException("down") : null));
		dbContext.ChangeTracker.Clear();

		Assert.Equal("m1", (await dbContext.FaceitMatches.SingleAsync()).FaceitMatchId);
	}

	#endregion
}
