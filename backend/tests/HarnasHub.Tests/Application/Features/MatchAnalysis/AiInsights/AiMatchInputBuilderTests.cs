#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.AiInsights;

public class AiMatchInputBuilderTests
{
	#region Public Methods

	[Fact]
	public void Should_not_put_nicks_or_steam_ids_into_the_input()
	{
		var built = Build(AiInsightSeed.OurTeam, 1);

		var json = JsonSerializer.Serialize(built.Input);

		Assert.DoesNotContain("Nick", json);
		Assert.DoesNotContain("7656119", json);
		Assert.Equal(["P1", "P2"], built.Input.Players.Select(p => p.Player));
		Assert.Equal(AiInsightSeed.OurTeam, built.SteamIds.Values.Order());
	}

	[Fact]
	public void Should_describe_each_players_rounds()
	{
		var built = Build(AiInsightSeed.OurTeam, 1);
		var alpha = built.Input.Players.Single(p => built.SteamIds[p.Player] == AiInsightSeed.Alpha);

		var round = Assert.Single(alpha.Rounds);

		Assert.Equal((1, "T", 1, true, true, true, 20), (round.Round, round.Side, round.Kills, round.OpeningKill, round.Died, round.DeathTraded, round.DeathSecond));
		Assert.All(alpha.Metrics, m => Assert.True(m.Sample > 0));
	}

	[Fact]
	public void Should_give_pseudonyms_in_an_order_that_depends_on_the_random_source()
	{
		var orders = Enumerable.Range(0, 20).Select(seed => Build(AiInsightSeed.OurTeam, seed).SteamIds["P1"]).Distinct();

		Assert.Equal(2, orders.Count());
	}

	[Fact]
	public void Should_profile_nobody_when_our_team_is_unknown()
	{
		Assert.Empty(Build([], 1).Input.Players);
	}

	#endregion

	#region Private Methods

	private static AiMatchInputResult Build(long[] ourTeam, int seed) =>
		AiMatchInputBuilder.Build(MatchTimelineFactory.Stored(AiInsightSeed.Timeline()), ourTeam, [], new Random(seed));

	#endregion
}
