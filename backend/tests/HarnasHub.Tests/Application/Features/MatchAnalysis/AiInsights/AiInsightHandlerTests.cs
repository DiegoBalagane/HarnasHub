#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.RateInsight;
using HarnasHub.Core.Enums;
using HarnasHub.Application.Features.MatchAnalysis.GenerateAiInsights;
using HarnasHub.Application.Features.MatchAnalysis.GetAiInsights;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.Results.DeleteResult;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.AiInsights;

public class AiInsightHandlerTests : IAsyncLifetime
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private MatchResult _match = null!;

	#endregion

	#region Public Methods

	public async Task InitializeAsync() => _match = await AiInsightSeed.SeedAsync(_db, _storage);

	public async Task DisposeAsync() => await _db.DisposeAsync();

	[Fact]
	public async Task Should_store_only_backed_findings_with_our_numbers_and_names()
	{
		var generator = new TestInsightGenerator(input =>
		[
			AiInsightSeed.Backed(input.Players[0]),
			AiInsightSeed.Backed(input.Players[0]) with { Rounds = [99] }
		]);

		var report = await GenerateAsync(generator);

		Assert.Equal((AiInsightStatus.Ready, 1), (report.Status, report.RejectedCount));
		var finding = Assert.Single(report.Findings);
		Assert.StartsWith("Nick", finding.PlayerName);
		var sent = generator.Inputs[0].Players[0].Metrics[0];
		Assert.Equal(new AiEvidenceDto(sent.Id, sent.Numerator, sent.Sample), Assert.Single(finding.Metrics));
		var read = await ReadAsync(generator);
		Assert.Equal(finding.Text, Assert.Single(read.Findings).Text);
	}

	[Fact]
	public async Task Should_not_call_the_model_again_for_unchanged_data()
	{
		var generator = new TestInsightGenerator(input => [AiInsightSeed.Backed(input.Players[0])]);

		await GenerateAsync(generator);
		var second = await GenerateAsync(generator);

		Assert.Single(generator.Inputs);
		Assert.Single(second.Findings);
	}

	[Fact]
	public async Task Should_treat_a_report_of_another_version_as_not_generated()
	{
		var generator = new TestInsightGenerator(input => [AiInsightSeed.Backed(input.Players[0])]);
		await GenerateAsync(generator);

		generator.Version = "test/v2";

		Assert.Equal(AiInsightStatus.NotGenerated, (await ReadAsync(generator)).Status);
	}

	[Theory]
	[InlineData(InsightGeneratorStatus.Failed, AiInsightStatus.Failed)]
	[InlineData(InsightGeneratorStatus.CostLimitExceeded, AiInsightStatus.CostLimitExceeded)]
	public async Task Should_report_a_generator_problem_as_a_status_and_store_nothing(
		InsightGeneratorStatus outcome, AiInsightStatus expected)
	{
		var report = await GenerateAsync(new TestInsightGenerator(status: outcome));

		Assert.Equal(expected, report.Status);
		Assert.DoesNotContain(AiInsightStore.Key(_match.Id), _storage.Objects.Keys);
	}

	[Fact]
	public async Task Should_do_nothing_without_a_key()
	{
		var generator = new TestInsightGenerator(isConfigured: false);

		var report = await GenerateAsync(generator);

		Assert.Equal(AiInsightStatus.NotConfigured, report.Status);
		Assert.Equal(AiInsightStatus.NotConfigured, (await ReadAsync(generator)).Status);
		Assert.Empty(generator.Inputs);
	}

	[Fact]
	public async Task Should_hide_a_stored_report_without_a_key_and_show_it_again_with_one()
	{
		var generator = new TestInsightGenerator(input => [AiInsightSeed.Backed(input.Players[0])]);
		await GenerateAsync(generator);

		var hidden = await ReadAsync(new TestInsightGenerator(isConfigured: false));
		var shown = await ReadAsync(generator);

		Assert.Equal(AiInsightStatus.NotConfigured, hidden.Status);
		Assert.Empty(hidden.Findings);
		Assert.Equal(2, hidden.Players.Count);
		Assert.Single(shown.Findings);
		Assert.Contains(AiInsightStore.Key(_match.Id), _storage.Objects.Keys);
	}

	[Theory]
	[InlineData(true, AiInsightStatus.NotGenerated)]
	[InlineData(false, AiInsightStatus.NotConfigured)]
	public async Task Should_list_our_players_without_a_report(bool isConfigured, AiInsightStatus expected)
	{
		var report = await ReadAsync(new TestInsightGenerator(isConfigured: isConfigured));

		Assert.Equal(expected, report.Status);
		Assert.Empty(report.Findings);
		Assert.Equal(2, report.Players.Count);
	}

	[Fact]
	public async Task Should_list_nobody_without_a_key_when_our_team_is_unknown()
	{
		var analysis = _db.MatchDemoAnalyses.Single();
		analysis.OurTeamSteamIds = [];
		await _db.SaveChangesAsync(CancellationToken.None);

		var report = await ReadAsync(new TestInsightGenerator(isConfigured: false));

		Assert.Equal(AiInsightStatus.NotConfigured, report.Status);
		Assert.Empty(report.Players);
	}

	[Fact]
	public async Task Should_not_send_anything_when_our_team_is_unknown()
	{
		var analysis = _db.MatchDemoAnalyses.Single();
		analysis.OurTeamSteamIds = [];
		await _db.SaveChangesAsync(CancellationToken.None);
		var generator = new TestInsightGenerator();

		var report = await GenerateAsync(generator);

		Assert.Equal(AiInsightStatus.TeamUnknown, report.Status);
		Assert.Empty(generator.Inputs);
	}

	[Fact]
	public async Task Should_delete_the_report_with_the_match()
	{
		await GenerateAsync(new TestInsightGenerator());

		await new DeleteResultHandler(_db, new TestRealtimeNotifier(), _storage).Handle(new DeleteResultCommand(_match.Id), default);

		Assert.Contains(AiInsightStore.Key(_match.Id), _storage.DeletedKeys);
	}

	[Fact]
	public async Task Should_rate_a_finding_of_the_current_report_and_export_it_without_its_key()
	{
		var generator = new TestInsightGenerator(input => [AiInsightSeed.Backed(input.Players[0], "improve")]);
		var report = await GenerateAsync(generator);
		var key = Assert.Single(report.Findings).Key;
		var coach = new TestCurrentUserService(Guid.NewGuid(), isCoach: true);

		var rated = await new RateInsightHandler(_db, _storage, coach, generator, NullLogger<RateInsightHandler>.Instance)
			.Handle(new RateInsightCommand(_match.Id, key, InsightVerdict.Accurate, 2, null), default);
		var exported = await new ExportInsightRatingsHandler(_db, _storage, NullLogger<ExportInsightRatingsHandler>.Instance)
			.Handle(new ExportInsightRatingsQuery(), default);

		Assert.Equal(key, rated.Value.InsightCode);
		var saved = _db.MatchInsightRatings.Single();
		Assert.Equal((0, "Negative", "Dobre otwarcie rundy."), (saved.RulesVersion, saved.InsightTone, saved.InsightDetail));
		Assert.Equal("ai-finding", Assert.Single(Assert.Single(exported.Value.Matches).Ratings).Code);
		Assert.Equal(2, report.Players.Count);
	}

	[Fact]
	public async Task Should_not_rate_a_finding_of_an_outdated_report()
	{
		var generator = new TestInsightGenerator(input => [AiInsightSeed.Backed(input.Players[0])]);
		var key = Assert.Single((await GenerateAsync(generator)).Findings).Key;
		generator.Version = "test/v2";

		var rated = await new RateInsightHandler(
				_db, _storage, new TestCurrentUserService(Guid.NewGuid(), isCoach: true), generator, NullLogger<RateInsightHandler>.Instance)
			.Handle(new RateInsightCommand(_match.Id, key, InsightVerdict.Accurate, null, null), default);

		Assert.Equal("MatchAnalysis.InsightNotFound", rated.FirstError.Code);
	}

	#endregion

	#region Private Methods

	private async Task<AiInsightReportDto> GenerateAsync(TestInsightGenerator generator) =>
		(await new GenerateAiInsightsHandler(_db, _storage, generator, NullLogger<GenerateAiInsightsHandler>.Instance)
			.Handle(new GenerateAiInsightsCommand(_match.Id), default)).Value;

	private async Task<AiInsightReportDto> ReadAsync(TestInsightGenerator generator) =>
		(await new GetAiInsightsHandler(_db, _storage, generator, NullLogger<GetAiInsightsHandler>.Instance)
			.Handle(new GetAiInsightsQuery(_match.Id), default)).Value;

	#endregion
}
