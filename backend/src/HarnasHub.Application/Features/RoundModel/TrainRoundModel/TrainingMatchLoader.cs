#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.RoundModel.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.RoundModel.TrainRoundModel;

/// <summary>Reads every match the model learns from, one at a time, keeping only its round states in memory. The files are
/// read past <c>TimelineMemoryCache</c>, so a training run does not push the pages people are viewing out of it.</summary>
public static class TrainingMatchLoader
{
	#region Public Methods

	/// <summary>Uploaded demos and our matches as training input, plus how many could not be read.</summary>
	public static async Task<(List<RoundModelMatch> Matches, int Skipped)> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Action<double> progress,
		CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking().ToListAsync(cancellationToken);
		var own = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => a.ParserVersion >= TrainingDataSummary.FirstParserVersionWithPositions)
			.Join(dbContext.MatchResults.AsNoTracking(), a => a.MatchResultId, r => r.Id,
				(a, r) => new { a.ObjectKey, a.ExcludedSteamIds, r.PlayedAtUtc })
			.ToListAsync(cancellationToken);

		var matches = new List<RoundModelMatch>();
		var skipped = 0;
		var done = 0;
		var total = demos.Count + own.Count;

		foreach (var demo in demos)
		{
			if (await ReadAsync(fileStorage, logger, demo.TimelineObjectKey, cancellationToken) is { } timeline)
			{
				matches.Add(new RoundModelMatch(
					demo.GameSignature, demo.SeriesKey, demo.PlayedAtUtc, false, demo.MapName, RoundStateExtractor.Extract(timeline)));
			}
			else
			{
				skipped++;
			}

			progress((double)++done / total);
		}

		foreach (var match in own)
		{
			if (await ReadAsync(fileStorage, logger, match.ObjectKey, cancellationToken) is { } timeline)
			{
				// Keys from the whole stored timeline; the excluded players only leave the rounds.
				matches.Add(new RoundModelMatch(
					RoundModelKeys.GameSignature(timeline),
					RoundModelKeys.SeriesKey(timeline),
					match.PlayedAtUtc,
					true,
					timeline.MapName,
					RoundStateExtractor.Extract(RoundParticipants.Exclude(timeline, match.ExcludedSteamIds))));
			}
			else
			{
				skipped++;
			}

			progress((double)++done / total);
		}

		return (matches, skipped);
	}

	#endregion

	#region Private Methods

	private static async Task<DemoTimeline?> ReadAsync(
		IFileStorage fileStorage, ILogger logger, string objectKey, CancellationToken cancellationToken)
	{
		try
		{
			await using var stream = await fileStorage.OpenReadAsync(objectKey, cancellationToken);
			return (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Pominięto w treningu nieczytelną oś czasu {ObjectKey}", objectKey);
			return null;
		}
	}

	#endregion
}
