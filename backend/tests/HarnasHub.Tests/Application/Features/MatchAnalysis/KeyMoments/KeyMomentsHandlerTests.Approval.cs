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

/// <summary>Everything that ends or refuses an approval.</summary>
public partial class KeyMomentsHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Revoking_takes_the_moments_back()
	{
		await ApproveAllAsync();

		var result = await new RevokeKeyMomentsHandler(_db, _storage, _notifier, NullLogger<RevokeKeyMomentsHandler>.Instance)
			.Handle(new RevokeKeyMomentsCommand(_match.Id), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(KeyMomentsStatus.Hidden, (await GetAsync()).Value.Status);
		Assert.False((await GetAsync(coach: true)).Value.Review!.Approved);
		Assert.Equal(2, _notifier.Topics.Count);
	}

	[Fact]
	public async Task A_new_demo_ends_the_approval()
	{
		await ApproveAllAsync();

		await Task.Delay(20);
		await AttachAsync(Match());

		await AssertOutdatedAsync();
	}

	[Fact]
	public async Task Excluding_a_player_ends_the_approval()
	{
		await ApproveAllAsync();

		_db.MatchDemoAnalyses.Single().ExcludedSteamIds = [999];
		await _db.SaveChangesAsync(CancellationToken.None);

		await AssertOutdatedAsync();
	}

	[Fact]
	public async Task Another_team_ends_the_approval()
	{
		await ApproveAllAsync();

		_db.MatchDemoAnalyses.Single().OurTeamSteamIds = [.. TeamB];
		await _db.SaveChangesAsync(CancellationToken.None);

		await AssertOutdatedAsync();
	}

	[Fact]
	public async Task Another_model_version_ends_the_approval()
	{
		await ApproveAllAsync();

		_db.RoundModelVersions.Single().IsActive = false;
		_db.RoundModelVersions.Add(Version(2, active: true));
		await _db.SaveChangesAsync(CancellationToken.None);

		await AssertOutdatedAsync();
	}

	[Fact]
	public async Task An_old_fingerprint_is_a_conflict_and_nothing_is_saved()
	{
		var result = await ApproveAsync(new string('0', 64), []);

		Assert.Equal(ErrorType.Conflict, result.FirstError.Type);
		Assert.DoesNotContain(StorageKeys.KeyMomentsApproval(_match.Id), _storage.Objects.Keys);
	}

	[Fact]
	public async Task An_unknown_moment_is_rejected()
	{
		var fingerprint = (await GetAsync(coach: true)).Value.Review!.Fingerprint;

		var result = await ApproveAsync(fingerprint, ["r99-1"]);

		Assert.Equal("KeyMoments.UnknownMoment", result.FirstError.Code);
	}

	[Fact]
	public async Task An_approval_that_cannot_be_read_counts_as_none()
	{
		await ApproveAllAsync();
		var failing = new FailingApprovalStorage(_storage);

		var player = (await GetAsync(storage: failing)).Value;
		var coach = (await GetAsync(coach: true, storage: failing)).Value;

		Assert.Equal(KeyMomentsStatus.Hidden, player.Status);
		Assert.False(coach.Review!.Approved);
	}

	[Fact]
	public async Task Removing_the_match_deletes_the_approval()
	{
		await ApproveAllAsync();

		var analyses = await ResultRemoval.StageAsync(_db, [_match], CancellationToken.None);
		await ResultRemoval.DeleteFilesAsync(_storage, analyses);

		Assert.Contains(StorageKeys.KeyMomentsApproval(_match.Id), _storage.DeletedKeys);
	}

	#endregion
}
