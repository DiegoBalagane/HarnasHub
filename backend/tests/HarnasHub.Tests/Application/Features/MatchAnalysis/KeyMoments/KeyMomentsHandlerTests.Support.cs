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

/// <summary>A seeded match with its demo and an active model, shared by the key moment handler tests.</summary>
public partial class KeyMomentsHandlerTests : IAsyncLifetime
{
	#region Private Fields

	private static readonly Guid CoachId = Guid.NewGuid();

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private readonly TestRealtimeNotifier _notifier = new();
	private readonly MatchResult _match = MatchTimelineFactory.Result();

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task InitializeAsync()
	{
		_db.MatchResults.Add(_match);
		_db.Users.Add(new User { Id = CoachId, DisplayName = "Trener" });
		_db.RoundModelVersions.Add(Version(1, active: true));
		await _db.SaveChangesAsync(CancellationToken.None);
		await AttachAsync(Match());
	}

	/// <inheritdoc />
	public Task DisposeAsync() => Task.CompletedTask;

	#endregion

	#region Private Methods

	private static DemoTimeline Match() => Timeline(
		[Round(2, MapSide.CT), Round(3, MapSide.CT)],
		kills: [Death(1, 6, 20, 2), Death(2, 7, 40, 2), Death(6, 1, 30, 3)]);

	private static DemoKill Death(long victim, long killer, float second, int round) => Kill(victim, second, round) with
	{
		Killer = new DemoKillParticipant(killer, $"p{killer}", TeamA.Contains(killer) ? MapSide.T : MapSide.CT, null),
		Victim = new DemoKillParticipant(victim, $"p{victim}", TeamA.Contains(victim) ? MapSide.T : MapSide.CT, null)
	};

	private static RoundModelVersion Version(int number, bool active)
	{
		var model = RoundModelTraining.Run(SyntheticMatches.Create(4, rounds: 2), [], DataSplit.Empty, null, false, null, CancellationToken.None).Model!;
		return new RoundModelVersion
		{
			Id = Guid.NewGuid(),
			Number = number,
			FeatureVersion = RoundFeatures.Version,
			ModelJson = model.ToJson(),
			EvaluationJson = JsonSerializer.Serialize(
				new ModelEvaluation(0, 0, 0, null, null, null, null, null, null, null, null, null, [], []), RoundModelJson.Options),
			SplitJson = DataSplit.Empty.ToJson(),
			Passed = true,
			IsActive = active
		};
	}

	private Task AttachAsync(DemoTimeline timeline) => MatchTimelineAttacher.AttachAsync(
		_db, _storage, _match.Id, timeline, DemoTimelineSerializer.CurrentParserVersion, TeamA, CancellationToken.None);

	private GetKeyMomentsHandler Handler(bool coach = false, string role = "Player", IFileStorage? storage = null) => new(
		_db, storage ?? _storage, new TestCurrentUserService(CoachId, role, coach), NullLogger<GetKeyMomentsHandler>.Instance);

	private Task<ErrorOr<KeyMomentsDto>> GetAsync(bool coach = false, string role = "Player", IFileStorage? storage = null) =>
		Handler(coach, role, storage).Handle(new GetKeyMomentsQuery(_match.Id), CancellationToken.None);

	private Task<ErrorOr<Success>> ApproveAsync(string fingerprint, IReadOnlyList<string> ids) =>
		new ApproveKeyMomentsHandler(
				_db, _storage, new TestCurrentUserService(CoachId, isCoach: true), _notifier, NullLogger<ApproveKeyMomentsHandler>.Instance)
			.Handle(new ApproveKeyMomentsCommand(_match.Id, fingerprint, ids), CancellationToken.None);

	private async Task ApproveAllAsync()
	{
		var coach = (await GetAsync(coach: true)).Value;
		var result = await ApproveAsync(coach.Review!.Fingerprint, coach.Content!.Moments.Select(m => m.Id).ToList());
		Assert.False(result.IsError);
		Assert.Equal(KeyMomentsStatus.Ready, (await GetAsync()).Value.Status);
	}

	private async Task AssertOutdatedAsync()
	{
		var coach = (await GetAsync(coach: true)).Value;

		Assert.Equal(KeyMomentsStatus.Hidden, (await GetAsync()).Value.Status);
		Assert.False(coach.Review!.Approved);
		Assert.True(coach.Review.Outdated);
	}

	#endregion
}
