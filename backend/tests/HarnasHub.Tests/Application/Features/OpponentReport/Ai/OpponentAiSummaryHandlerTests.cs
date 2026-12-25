#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.GenerateOpponentAiSummary;
using HarnasHub.Application.Features.OpponentReport.GetOpponentAiSummary;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Ai;

public class OpponentAiSummaryHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_generate_once_and_read_the_stored_summary_afterwards()
	{
		await using var dbContext = await SeededAsync(8);
		var storage = new TestFileStorage();
		var generator = Generator();

		var first = await Generate(dbContext, storage, generator);
		var second = await Generate(dbContext, storage, generator);
		var read = await Get(dbContext, storage, generator);

		Assert.Equal(OpponentAiSummaryStatus.Ready, first.Status);
		Assert.Single(first.Points);
		Assert.Equal(first.Points[0].Text, second.Points[0].Text);
		Assert.Equal(OpponentAiSummaryStatus.Ready, read.Status);
		Assert.Single(generator.OpponentInputs);
	}

	[Fact]
	public async Task Should_count_a_summary_of_older_data_as_not_generated()
	{
		await using var dbContext = await SeededAsync(8);
		var storage = new TestFileStorage();
		var generator = Generator();
		await Generate(dbContext, storage, generator);

		dbContext.OpponentDemoAnalyses.Add(OpponentDemoRows.Row(Facts(Enumerable.Range(3, 9).Select(n => TRound(n, MapArea.B, 40f)))));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		Assert.Equal(OpponentAiSummaryStatus.NotGenerated, (await Get(dbContext, storage, generator)).Status);
		await Generate(dbContext, storage, generator);
		Assert.Equal(2, generator.OpponentInputs.Count);
	}

	[Fact]
	public async Task Should_not_ask_the_model_with_too_few_rounds()
	{
		await using var dbContext = await SeededAsync(3);
		var generator = Generator();

		Assert.Equal(OpponentAiSummaryStatus.NotEnoughData, (await Generate(dbContext, new TestFileStorage(), generator)).Status);
		Assert.Equal(OpponentAiSummaryStatus.NotEnoughData, (await Get(dbContext, new TestFileStorage(), generator)).Status);
		Assert.Empty(generator.OpponentInputs);
	}

	[Theory]
	[InlineData(InsightGeneratorStatus.CostLimitExceeded, OpponentAiSummaryStatus.CostLimitExceeded)]
	[InlineData(InsightGeneratorStatus.Failed, OpponentAiSummaryStatus.Failed)]
	[InlineData(InsightGeneratorStatus.NotConfigured, OpponentAiSummaryStatus.NotConfigured)]
	public async Task Should_report_a_generator_problem_as_a_status_without_storing(
		InsightGeneratorStatus generated, OpponentAiSummaryStatus expected)
	{
		await using var dbContext = await SeededAsync(8);
		var storage = new TestFileStorage();

		var result = await Generate(dbContext, storage, new TestInsightGenerator(status: generated));

		Assert.Equal(expected, result.Status);
		Assert.Empty(storage.Objects);
	}

	[Fact]
	public async Task Should_fail_without_storing_when_every_point_is_rejected_so_it_can_be_tried_again()
	{
		await using var dbContext = await SeededAsync(8);
		var storage = new TestFileStorage();
		var rejected = new TestInsightGenerator(opponentAnswer: _ => [new("Zmyślone.", ["Unknown:Metric"])]);

		Assert.Equal(OpponentAiSummaryStatus.Failed, (await Generate(dbContext, storage, rejected)).Status);
		Assert.Empty(storage.Objects);
		Assert.Equal(OpponentAiSummaryStatus.NotGenerated, (await Get(dbContext, storage, rejected)).Status);
		Assert.Equal(OpponentAiSummaryStatus.Ready, (await Generate(dbContext, storage, Generator())).Status);
	}

	[Fact]
	public async Task Should_store_an_answer_that_has_nothing_to_add()
	{
		await using var dbContext = await SeededAsync(8);
		var storage = new TestFileStorage();
		var generator = new TestInsightGenerator();

		var result = await Generate(dbContext, storage, generator);
		await Generate(dbContext, storage, generator);

		Assert.Equal(OpponentAiSummaryStatus.Ready, result.Status);
		Assert.Empty(result.Points);
		Assert.Single(generator.OpponentInputs);
	}

	[Theory]
	[InlineData(false, true)]
	[InlineData(true, false)]
	public async Task Should_be_not_configured_without_a_key_or_storage(bool hasKey, bool hasStorage)
	{
		await using var dbContext = await SeededAsync(8);
		var generator = new TestInsightGenerator(isConfigured: hasKey);
		var storage = new TestFileStorage(isConfigured: hasStorage);

		Assert.Equal(OpponentAiSummaryStatus.NotConfigured, (await Generate(dbContext, storage, generator)).Status);
		Assert.Equal(OpponentAiSummaryStatus.NotConfigured, (await Get(dbContext, storage, generator)).Status);
		Assert.Empty(generator.OpponentInputs);
	}

	[Fact]
	public void Should_require_a_name()
	{
		Assert.False(new GetOpponentAiSummaryQueryValidator().Validate(new GetOpponentAiSummaryQuery("")).IsValid);
		Assert.False(new GenerateOpponentAiSummaryCommandValidator().Validate(new GenerateOpponentAiSummaryCommand("")).IsValid);
		Assert.True(new GenerateOpponentAiSummaryCommandValidator().Validate(new GenerateOpponentAiSummaryCommand("Team X")).IsValid);
	}

	#endregion

	#region Private Methods

	private static async Task<TestApplicationDbContext> SeededAsync(int rounds)
	{
		var dbContext = TestApplicationDbContext.Create();
		dbContext.OpponentDemoAnalyses.Add(
			OpponentDemoRows.Row(Facts(Enumerable.Range(2, rounds).Select(n => TRound(n, MapArea.A, 50f)))));
		await dbContext.SaveChangesAsync(CancellationToken.None);
		return dbContext;
	}

	private static TestInsightGenerator Generator() =>
		new(opponentAnswer: input => [new("Idą na A.", [input.Metrics[0].Id])]);

	private static async Task<OpponentAiSummaryDto> Generate(
		TestApplicationDbContext dbContext, TestFileStorage storage, TestInsightGenerator generator) =>
		(await new GenerateOpponentAiSummaryHandler(dbContext, storage, generator, NullLogger<GenerateOpponentAiSummaryHandler>.Instance)
			.Handle(new GenerateOpponentAiSummaryCommand("Team X"), CancellationToken.None)).Value;

	private static async Task<OpponentAiSummaryDto> Get(
		TestApplicationDbContext dbContext, TestFileStorage storage, TestInsightGenerator generator) =>
		(await new GetOpponentAiSummaryHandler(dbContext, storage, generator, NullLogger<GetOpponentAiSummaryHandler>.Instance)
			.Handle(new GetOpponentAiSummaryQuery("Team X"), CancellationToken.None)).Value;

	#endregion
}
