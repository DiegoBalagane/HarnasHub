#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetModelReadiness;

/// <summary>Handles <see cref="GetModelReadinessQuery"/>.</summary>
public class GetModelReadinessHandler(IApplicationDbContext dbContext, IFileStorage fileStorage)
	: IRequestHandler<GetModelReadinessQuery, ErrorOr<ModelReadinessDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ModelReadinessDto>> Handle(GetModelReadinessQuery request, CancellationToken cancellationToken)
	{
		var newest = await dbContext.RoundModelVersions.AsNoTracking()
			.OrderByDescending(v => v.Number)
			.Select(v => new { v.Number, v.CreatedAtUtc, v.Passed, v.IsActive, v.FeatureVersion, v.EvaluationJson, v.OwnMatchCount })
			.FirstOrDefaultAsync(cancellationToken);
		var data = await TrainingDataSummary.LoadAsync(dbContext, fileStorage, cancellationToken, newest?.CreatedAtUtc);
		var matches = ReadinessCountDto.Of(data.MatchCount, RoundModelThresholds.MinimumMatches);
		var rounds = ReadinessCountDto.Of(data.RoundCount, RoundModelThresholds.MinimumRounds);

		var training = await dbContext.BackgroundJobs.AsNoTracking()
			.AnyAsync(j => j.Kind == JobKinds.TrainRoundModel
				&& (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running), cancellationToken);
		var hasActive = await dbContext.RoundModelVersions.AsNoTracking().AnyAsync(v => v.IsActive, cancellationToken);
		var activeUsable = hasActive && await ActiveRoundModel.LoadAsync(dbContext, cancellationToken) is { } active
			&& active.Model.FeatureVersion == RoundFeatures.Version;

		var waiting = newest is { Passed: true, IsActive: false, OwnMatchCount: 0 } && newest.FeatureVersion == RoundFeatures.Version;
		var stage = !fileStorage.IsConfigured ? ReadinessStage.StorageMissing
			: training ? ReadinessStage.Training
			: waiting ? ReadinessStage.ReadyToActivate
			: hasActive ? (activeUsable ? ReadinessStage.Active : ReadinessStage.ActiveIncompatible)
			: newest is { Passed: false } && data.AddedSince == 0 ? ReadinessStage.GateFailed
			: data.IsEnough ? ReadinessStage.ReadyToTrain
			: ReadinessStage.CollectingData;

		var evaluation = newest is null ? null : ActiveRoundModel.ReadEvaluation(newest.EvaluationJson);
		var failed = evaluation?.Criteria
			.Where(c => c.Status == GateStatus.Failed)
			.Select(c => new FailedCheckDto(c.Check, c.Reason, ReadinessAdvice.For(c, evaluation, matches, rounds)))
			.ToList() ?? [];

		return new ModelReadinessDto(
			stage,
			matches,
			rounds,
			data.SeriesCount,
			data.DemoCount,
			data.OwnMatchCount,
			data.Unusable.GroupBy(reason => reason).Select(g => new UnusableMatchesDto(g.Count(), g.Key)).ToList(),
			newest is null ? null : data.AddedSince,
			failed,
			await CountReadyForKeyMomentsAsync(data.Own, cancellationToken),
			ReadinessAdvice.NextStep(stage, matches, rounds, newest?.Number));
	}

	#endregion

	#region Private Methods

	// The same conditions the match page asks for: positions, a recognised team and a usable round with our side.
	private async Task<int> CountReadyForKeyMomentsAsync(IReadOnlyList<OwnMatchData> own, CancellationToken cancellationToken)
	{
		HashSet<long>? roster = null;
		var ready = 0;
		foreach (var match in own)
		{
			if (match.Info is not { HasPositions: true, UsableRounds.Count: > 0 } info)
			{
				continue;
			}

			var ourTeam = match.OurTeamSteamIds;
			if (ourTeam.Count == 0)
			{
				roster ??= await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken);
				ourTeam = TimelineTeamResolver.ResolveOurTeam(info.Rounds, roster, match.OurScore, match.OpponentScore);
			}

			var team = ourTeam.ToHashSet();
			if (info.Rounds.Any(r => info.UsableRounds.Contains(r.Number) && TimelineTeamResolver.OurSide(r, team) is not null))
			{
				ready++;
			}
		}

		return ready;
	}

	#endregion
}
