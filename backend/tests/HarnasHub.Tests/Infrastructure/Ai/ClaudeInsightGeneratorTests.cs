#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.OpponentReport.Ai;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Infrastructure.Ai;

/// <summary>Only paths that return before any request is made.</summary>
public class ClaudeInsightGeneratorTests
{
	#region Public Methods

	[Theory]
	[InlineData(null, InsightGeneratorStatus.NotConfigured)]
	[InlineData("not-a-real-key", InsightGeneratorStatus.CostLimitExceeded)]
	public async Task Should_stop_before_calling_the_api(string? key, InsightGeneratorStatus expected)
	{
		var previous = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
		Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", key);
		try
		{
			var generator = new ClaudeInsightGenerator(
				Microsoft.Extensions.Options.Options.Create(new AiInsightSettings { PaidRequestsEnabled = true, MaxCostUsdPerRequest = 0.01m }),
				NullLogger<ClaudeInsightGenerator>.Instance);

			var result = await generator.GenerateAsync(new AiMatchInput("Mirage", []), CancellationToken.None);

			Assert.Equal(expected, result.Status);
		}
		finally
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", previous);
		}
	}

	[Theory]
	[InlineData(null, InsightGeneratorStatus.NotConfigured)]
	[InlineData("not-a-real-key", InsightGeneratorStatus.CostLimitExceeded)]
	public async Task Should_stop_an_opponent_summary_before_calling_the_api(string? key, InsightGeneratorStatus expected)
	{
		var previous = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
		Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", key);
		try
		{
			var generator = new ClaudeInsightGenerator(
				Microsoft.Extensions.Options.Options.Create(new AiInsightSettings { PaidRequestsEnabled = true, MaxCostUsdPerRequest = 0.01m }),
				NullLogger<ClaudeInsightGenerator>.Instance);

			var result = await generator.SummarizeOpponentAsync(new AiOpponentInput([]), CancellationToken.None);

			Assert.Equal(expected, result.Status);
			Assert.Empty(result.Points);
		}
		finally
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", previous);
		}
	}

	[Fact]
	public async Task Should_send_nothing_by_default_even_with_a_key()
	{
		var previous = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
		Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "not-a-real-key");
		try
		{
			var generator = new ClaudeInsightGenerator(
				Microsoft.Extensions.Options.Options.Create(new AiInsightSettings()), NullLogger<ClaudeInsightGenerator>.Instance);

			Assert.False(generator.IsConfigured);
			Assert.Equal(InsightGeneratorStatus.NotConfigured,
				(await generator.GenerateAsync(new AiMatchInput("Mirage", []), CancellationToken.None)).Status);
			Assert.Equal(InsightGeneratorStatus.NotConfigured,
				(await generator.SummarizeOpponentAsync(new AiOpponentInput([]), CancellationToken.None)).Status);
		}
		finally
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", previous);
		}
	}

	[Theory]
	[InlineData("""{"points":[{"text":"x","metrics":["Mirage:T:Target:A"]}]}""", 1)]
	[InlineData("""{"points":[]}""", 0)]
	[InlineData("not json", null)]
	public void Should_parse_the_opponent_response(string json, int? count)
	{
		Assert.Equal(count, ClaudeOpponentPrompt.Parse(json)?.Count);
	}

	[Fact]
	public void Should_price_the_worst_case_from_input_size_and_output_limit()
	{
		Assert.Equal(0.36m, ClaudeInsightPrompt.WorstCaseUsd(20_000, 16_000, 4m, 20m));
	}

	[Theory]
	[InlineData("""{"findings":[{"player":"P1","type":"keep","text":"x","metrics":["Kast:T"],"rounds":[1],"confidence":"low"}]}""", 1)]
	[InlineData("""{"findings":[]}""", 0)]
	[InlineData("not json", null)]
	[InlineData("{}", null)]
	public void Should_parse_the_response(string json, int? count)
	{
		Assert.Equal(count, ClaudeInsightPrompt.Parse(json)?.Count);
	}

	#endregion
}
