#region Usings

using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.MatchAnalysis.ApproveKeyMoments;
using HarnasHub.Application.Features.MatchAnalysis.GetKeyMoments;
using HarnasHub.Application.Features.MatchAnalysis.RevokeKeyMoments;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.RoundModel.RoundTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.KeyMoments;

/// <summary>Who sees what when reading the key moments.</summary>
public partial class KeyMomentsHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task A_coach_sees_the_moments_and_that_nothing_is_shared_yet()
	{
		var dto = (await GetAsync(coach: true)).Value;

		Assert.Equal(KeyMomentsStatus.Ready, dto.Status);
		Assert.NotEmpty(dto.Content!.Moments);
		Assert.False(dto.Review!.Approved);
		Assert.False(dto.Review.Outdated);
		Assert.False(dto.Review.TestedOnOwnMatches);
	}

	[Fact]
	public async Task A_manager_is_a_reviewer_too()
	{
		var dto = (await GetAsync(role: "Manager")).Value;

		Assert.NotNull(dto.Review);
	}

	[Fact]
	public async Task A_player_gets_nothing_before_the_approval_exactly_as_when_the_model_is_off()
	{
		var before = JsonSerializer.Serialize((await GetAsync()).Value);
		_db.RoundModelVersions.Single().IsActive = false;
		await _db.SaveChangesAsync(CancellationToken.None);
		var off = JsonSerializer.Serialize((await GetAsync()).Value);

		Assert.Equal(JsonSerializer.Serialize(new KeyMomentsDto(KeyMomentsStatus.Hidden)), before);
		Assert.Equal(before, off);
	}

	[Fact]
	public async Task A_player_sees_only_the_ticked_moments_after_the_approval()
	{
		var coach = (await GetAsync(coach: true)).Value;
		var kept = coach.Content!.Moments[0];

		Assert.False((await ApproveAsync(coach.Review!.Fingerprint, [kept.Id])).IsError);

		var player = (await GetAsync()).Value;
		Assert.Equal(KeyMomentsStatus.Ready, player.Status);
		Assert.Equal([kept.Id], player.Content!.Moments.Select(m => m.Id));
		Assert.Null(player.Review);
		var hidden = coach.Content.Moments.Skip(1).Select(m => m.RoundNumber);
		Assert.Empty(player.Content.WinnableRounds.Intersect(hidden));

		var review = (await GetAsync(coach: true)).Value.Review!;
		Assert.True(review.Approved);
		Assert.Equal("Trener", review.ApprovedByName);
		Assert.Equal(coach.Content.Moments.Skip(1).Select(m => m.Id).Order(), review.HiddenMomentIds.Order());
		Assert.Contains($"match-analysis:{_match.Id}", _notifier.Topics);
	}

	[Fact]
	public async Task A_coach_is_told_when_our_team_is_unknown_and_a_player_is_not()
	{
		_match.OurScore = 5;
		_match.OpponentScore = 5;
		_db.MatchDemoAnalyses.Single().OurTeamSteamIds = [];
		await _db.SaveChangesAsync(CancellationToken.None);

		Assert.Equal(KeyMomentsStatus.TeamUnknown, (await GetAsync(coach: true)).Value.Status);
		Assert.Equal(KeyMomentsStatus.Hidden, (await GetAsync()).Value.Status);
	}

	[Fact]
	public async Task A_coach_is_told_when_the_timeline_has_no_positions()
	{
		await AttachAsync(Match() with { Positions = [] });

		Assert.Equal(KeyMomentsStatus.NoPositions, (await GetAsync(coach: true)).Value.Status);
		Assert.Equal(KeyMomentsStatus.Hidden, (await GetAsync()).Value.Status);
	}

	[Fact]
	public async Task Without_storage_or_a_model_the_section_is_hidden_for_everyone()
	{
		var noStorage = (await GetAsync(coach: true, storage: new TestFileStorage(isConfigured: false))).Value;
		_db.RoundModelVersions.Single().IsActive = false;
		await _db.SaveChangesAsync(CancellationToken.None);
		var noModel = (await GetAsync(coach: true)).Value;

		Assert.Equal(KeyMomentsStatus.Hidden, noStorage.Status);
		Assert.Equal(KeyMomentsStatus.Hidden, noModel.Status);
	}

	[Fact]
	public async Task A_missing_match_is_not_found_for_a_coach()
	{
		var result = await Handler(coach: true).Handle(new GetKeyMomentsQuery(Guid.NewGuid()), CancellationToken.None);

		Assert.Equal("Results.MatchNotFound", result.FirstError.Code);
	}

	#endregion
}
