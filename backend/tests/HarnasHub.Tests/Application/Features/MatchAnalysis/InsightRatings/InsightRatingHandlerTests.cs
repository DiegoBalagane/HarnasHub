#region Usings

using HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;
using HarnasHub.Application.Features.MatchAnalysis.DeleteInsightRating;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.GetInsightRatings;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.MatchAnalysis.RateInsight;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Application.Features.Results.DeleteResult;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis.GetMatchTimeline;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.InsightRatings;

public class InsightRatingHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private readonly TestCurrentUserService _coach = new(Guid.NewGuid(), isCoach: true);

	#endregion

	#region Public Methods

	[Fact]
	public async Task Rating_stores_a_server_side_snapshot_and_a_second_rating_replaces_it()
	{
		var match = await SeedAsync();

		await RateAsync(match.Id, InsightVerdict.Accurate, "first");
		var result = await RateAsync(match.Id, InsightVerdict.Irrelevant, "  second  ");

		Assert.False(result.IsError);
		var saved = Assert.Single(await _db.MatchInsightRatings.ToListAsync());
		Assert.Equal(InsightVerdict.Irrelevant, saved.Verdict);
		Assert.Equal("second", saved.Comment);
		Assert.StartsWith("Pistol", saved.InsightTitle);
		Assert.Equal(_coach.UserId, saved.RatedByUserId);
		Assert.True(saved.RulesVersion > 0);
	}

	[Fact]
	public async Task Rating_an_unknown_insight_fails()
	{
		var match = await SeedAsync();

		var result = await Rate().Handle(new RateInsightCommand(match.Id, "nope", InsightVerdict.Accurate, null, null), default);

		Assert.Equal("MatchAnalysis.InsightNotFound", result.FirstError.Code);
		Assert.Empty(_db.MatchInsightRatings);
	}

	[Fact]
	public async Task An_insight_beyond_the_overview_cap_can_be_rated()
	{
		// Seven rules speak here, so the overview drops one that the summary still shows.
		var match = MatchTimelineFactory.Result();
		_db.MatchResults.Add(match);
		_db.ProTeamBenchmarks.AddRange(
			ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5), ProReferences.Row(TeamMeasures.AfterPlant, MapSide.T, 0.5));
		await _db.SaveChangesAsync(default);
		var rounds = new List<DemoTimelineRound> { MatchTimelineFactory.Round(1, MapSide.CT) };
		var economy = new List<DemoRoundEconomy>();
		foreach (var (numbers, value) in new[]
			{ (new[] { 2, 3, 4 }, 600), (new[] { 5, 6, 7 }, 2000), (new[] { 8, 9, 10, 11 }, 3000), (new[] { 14, 15, 16, 17 }, 4500) })
		{
			foreach (var n in numbers)
			{
				rounds.Add(MatchTimelineFactory.Round(n, MapSide.CT, plantSite: DemoBombSite.A));
				economy.Add(MatchTimelineFactory.Economy(n, value, 600));
			}
		}

		await MatchTimelineAttacher.AttachAsync(_db, _storage, match.Id, MatchTimelineFactory.Timeline(rounds, economy),
			DemoTimelineSerializer.CurrentParserVersion, DemoTimelineFactory.TeamA, default);
		var loaded = (await MatchTimelineLoader.LoadRawAsync(_db, _storage, NullLogger.Instance, match.Id, default)).Value;
		var pro = await MatchProReference.LoadAsync(_db, loaded, default);
		var hidden = MatchInsightRules.BuildAll(loaded, pro)[MatchInsightRules.MaxInsights].Code;

		var result = await Rate().Handle(new RateInsightCommand(match.Id, hidden, InsightVerdict.Accurate, null, null), default);

		Assert.False(result.IsError);
		Assert.Equal(hidden, Assert.Single(_db.MatchInsightRatings).InsightCode);
	}

	[Fact]
	public async Task A_missed_finding_is_listed_and_only_its_author_can_delete_it()
	{
		var match = await SeedAsync();
		var added = await new AddMissedInsightHandler(_db, _coach).Handle(new AddMissedInsightCommand(match.Id, "brak smoke", 3), default);
		var other = new TestCurrentUserService(Guid.NewGuid(), "Manager");

		var listed = await new GetInsightRatingsHandler(_db, other, new TestFileStorage()).Handle(new GetInsightRatingsQuery(match.Id), default);
		var denied = await new DeleteInsightRatingHandler(_db, other).Handle(new DeleteInsightRatingCommand(match.Id, added.Value.Id), default);
		var deleted = await new DeleteInsightRatingHandler(_db, _coach).Handle(new DeleteInsightRatingCommand(match.Id, added.Value.Id), default);

		var entry = Assert.Single(listed.Value);
		Assert.Null(entry.InsightCode);
		Assert.False(entry.IsMine);
		Assert.Equal("MatchAnalysis.RatingNotFound", denied.FirstError.Code);
		Assert.False(deleted.IsError);
		Assert.Empty(_db.MatchInsightRatings);
	}

	[Fact]
	public async Task A_missed_finding_needs_a_timeline()
	{
		var result = await new AddMissedInsightHandler(_db, _coach).Handle(new AddMissedInsightCommand(Guid.NewGuid(), "x", null), default);

		Assert.Equal("MatchAnalysis.TimelineNotFound", result.FirstError.Code);
	}

	[Fact]
	public async Task Export_masks_names_the_rules_wrote_into_a_rated_insight()
	{
		var match = await SeedAsync();
		await RateAsync(match.Id, InsightVerdict.Accurate, "ok");
		_db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "2", DisplayName = "Zawodnik", InGameNickname = "Kowal" });
		var rating = await _db.MatchInsightRatings.SingleAsync();
		rating.InsightTitle = "Wejścia – Kowal: 0/4";
		rating.InsightDetail = "Najczęściej ginął: Kowal (4: R1, R2, R3, R4).";
		await _db.SaveChangesAsync(default);

		var json = JsonSerializer.Serialize(await Export());

		Assert.DoesNotContain("Kowal", json);
		Assert.Contains("[gracz]", json);
	}

	[Fact]
	public async Task Export_contains_no_names_steam_ids_or_match_identifiers()
	{
		var match = await SeedAsync();
		var steamId = DemoTimelineFactory.TeamA[0];
		_db.Users.Add(new User { Id = _coach.UserId, DiscordId = "1", DisplayName = "Trenerski", InGameNickname = "Kowal", SteamId64 = "76561198000000001" });
		await _db.SaveChangesAsync(default);
		await RateAsync(match.Id, InsightVerdict.Accurate, "Kowalowi brakuje trade'a, 76561198000000001");
		await new AddMissedInsightHandler(_db, _coach).Handle(new AddMissedInsightCommand(match.Id, "KOWAL vs Team X: https://steamcommunity.com/id/kowal", null), default);

		var result = await Export();

		var json = JsonSerializer.Serialize(result);
		Assert.DoesNotContain("kowal", json, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("76561198", json);
		Assert.DoesNotContain("Team X", json);
		Assert.DoesNotContain(match.Id.ToString(), json);
		Assert.DoesNotContain(_coach.UserId.ToString(), json);
		Assert.DoesNotContain($"p{steamId}", json);
		var exported = Assert.Single(result.Matches);
		Assert.Equal("match-001", exported.Match);
		Assert.NotEmpty(exported.Rounds!);
		Assert.Equal("[gracz] brakuje trade'a, [id]", Assert.Single(exported.Ratings).Comment);
		Assert.Equal("[gracz] vs [rywal]: [link]", Assert.Single(exported.Missed).Text);
	}

	[Fact]
	public async Task A_stored_model_rating_is_exported_without_its_hashed_code_and_cannot_be_rated_again()
	{
		var match = await SeedAsync();
		const string code = "ai-0123456789abcdef01234567";
		_db.MatchInsightRatings.Add(new MatchInsightRating
		{
			Id = Guid.NewGuid(),
			MatchResultId = match.Id,
			InsightCode = code,
			InsightDetail = "Dobre otwarcie rundy.",
			Verdict = InsightVerdict.Accurate,
			RatedByUserId = _coach.UserId
		});
		await _db.SaveChangesAsync(default);

		var exported = await Export();
		var rated = await Rate().Handle(new RateInsightCommand(match.Id, code, InsightVerdict.Inaccurate, null, null), default);

		Assert.Equal(3, exported.FormatVersion);
		Assert.Equal("ai-finding", Assert.Single(Assert.Single(exported.Matches).Ratings).Code);
		Assert.Equal("MatchAnalysis.InsightNotFound", rated.FirstError.Code);
		Assert.Equal(InsightVerdict.Accurate, Assert.Single(_db.MatchInsightRatings).Verdict);
	}

	[Fact]
	public async Task Deleting_the_match_deletes_its_old_stored_report()
	{
		var match = await SeedAsync();

		await new DeleteResultHandler(_db, new TestRealtimeNotifier(), _storage).Handle(new DeleteResultCommand(match.Id), default);

		Assert.Contains(StorageKeys.RetiredMatchReport(match.Id), _storage.DeletedKeys);
	}

	[Fact]
	public async Task Deleting_the_match_deletes_its_ratings()
	{
		var match = await SeedAsync();
		await RateAsync(match.Id, InsightVerdict.Accurate, null);

		await new DeleteResultHandler(_db, new TestRealtimeNotifier(), _storage).Handle(new DeleteResultCommand(match.Id), default);

		Assert.Empty(_db.MatchInsightRatings);
	}

	#endregion

	#region Private Methods

	private Task<MatchResult> SeedAsync() => GetMatchTimelineHandlerTests.SeedAsync(_db, _storage, DemoTimelineFactory.TeamA);

	private RateInsightHandler Rate() => new(_db, _storage, _coach, NullLogger<RateInsightHandler>.Instance);

	private Task<ErrorOr.ErrorOr<HarnasHub.Application.Features.MatchAnalysis.Shared.InsightRatingDto>> RateAsync(Guid matchId, InsightVerdict verdict, string? comment) =>
		Rate().Handle(new RateInsightCommand(matchId, "pistol", verdict, 2, comment), default);

	private async Task<InsightTestSetDto> Export() =>
		(await new ExportInsightRatingsHandler(_db, _storage, NullLogger<ExportInsightRatingsHandler>.Instance)
			.Handle(new ExportInsightRatingsQuery(), default)).Value;

	#endregion
}
