#region Usings

using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.RoundModel.TrainRoundModel;

/// <summary>Handles <see cref="TrainRoundModelCommand"/>: one run at a time, continuing the split of the newest version,
/// and always storing the outcome — a version that failed a condition is kept with the reasons.</summary>
public class TrainRoundModelHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	ICurrentUserService currentUser,
	IJobProgress progress,
	ILogger<TrainRoundModelHandler> logger) : IRequestHandler<TrainRoundModelCommand, ErrorOr<TrainRoundModelResultDto>>
{
	#region Private Fields

	private const int ProLoadedPercent = 40;
	private const int LoadedPercent = 50;

	// Above one unreadable match in twenty it is the storage that fails, not a single damaged file.
	private const int ReadableShare = 20;

	private static readonly SemaphoreSlim OneAtATime = new(1, 1);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<TrainRoundModelResultDto>> Handle(TrainRoundModelCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return RoundModelErrors.StorageNotConfigured();
		}

		if (!await OneAtATime.WaitAsync(0, cancellationToken))
		{
			return RoundModelErrors.TrainingBusy();
		}

		try
		{
			return await TrainAsync(cancellationToken);
		}
		finally
		{
			OneAtATime.Release();
		}
	}

	#endregion

	#region Private Methods

	private async Task<ErrorOr<TrainRoundModelResultDto>> TrainAsync(CancellationToken cancellationToken)
	{
		if (!(await TrainingDataSummary.LoadAsync(dbContext, fileStorage, cancellationToken)).IsEnough)
		{
			return RoundModelErrors.NotEnoughData();
		}

		// The split of the newest version, not of the active one: a match once tested on never goes back to training.
		var newest = await dbContext.RoundModelVersions.AsNoTracking()
			.OrderByDescending(v => v.Number)
			.Select(v => new { v.Number, v.SplitJson })
			.FirstOrDefaultAsync(cancellationToken);
		DataSplit previous;
		try
		{
			previous = newest is null ? DataSplit.Empty : DataSplit.FromJson(newest.SplitJson);
		}
		catch (JsonException ex)
		{
			logger.LogError(ex, "Uszkodzony podział danych w wersji modelu {Number}", newest!.Number);
			return RoundModelErrors.DamagedSplit();
		}

		var active = await ActiveRoundModel.LoadAsync(dbContext, cancellationToken);
		var demoCount = await dbContext.TrainingDemos.CountAsync(cancellationToken);

		progress.BeginStep(0, ProLoadedPercent, "Wczytywanie demek pro");
		var (pro, skipped) = await TrainingMatchLoader.LoadProAsync(
			dbContext, fileStorage, logger, progress.ReportStep, cancellationToken);

		if (skipped * ReadableShare > pro.Count + skipped)
		{
			return RoundModelErrors.TooManyUnreadable();
		}

		progress.BeginStep(ProLoadedPercent, LoadedPercent, "Wczytywanie naszych meczów");
		var own = await TrainingMatchLoader.LoadOwnAsync(dbContext, fileStorage, logger, progress.ReportStep, cancellationToken);

		progress.BeginStep(LoadedPercent, 95, "Trening i test modelu");
		var result = await Task.Run(
			() => RoundModelTraining.Run(
				pro, own, previous, active?.Model, active?.LearnedFromOwnMatches ?? false,
				new StepProgress(progress), cancellationToken),
			cancellationToken);

		var version = new RoundModelVersion
		{
			Id = Guid.NewGuid(),
			Number = (newest?.Number ?? 0) + 1,
			FeatureVersion = RoundFeatures.Version,
			CreatedAtUtc = DateTime.UtcNow,
			CreatedByUserId = currentUser.UserId,
			ModelJson = result.Model?.ToJson(),
			EvaluationJson = JsonSerializer.Serialize(result.Evaluation, RoundModelJson.Options),
			SplitJson = result.Split.ToJson(),
			DemoCount = demoCount,
			MatchCount = result.MatchCount,
			RoundCount = result.RoundCount,
			// Our matches no longer teach the model; how many checked it is in the evaluation.
			OwnMatchCount = 0,
			Passed = result.Model is not null && result.Evaluation.Passed,
			IsActive = false
		};
		dbContext.RoundModelVersions.Add(version);
		await dbContext.SaveChangesAsync(cancellationToken);

		return new TrainRoundModelResultDto(version.Id, version.Number, version.Passed, skipped);
	}

	#endregion

	#region Private Types

	// Progress<T> would post to the thread pool and could report out of order.
	private sealed class StepProgress(IJobProgress target) : IProgress<double>
	{
		public void Report(double value) => target.ReportStep(value);
	}

	#endregion
}
