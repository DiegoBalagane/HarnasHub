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

/// <summary>Reads the matches a training run needs, one at a time, keeping only their round states in memory. The files are
/// read past <c>TimelineMemoryCache</c>, so a training run does not push the pages people are viewing out of it.</summary>
public static class TrainingMatchLoader
{
	#region Public Methods

	/// <summary>The uploaded pro demos, the only thing the model learns from, plus how many could not be read.</summary>
	public static async Task<(List<RoundModelMatch> Matches, int Skipped)> LoadProAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Action<double> progress,
		CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.Select(d => new { d.GameSignature, d.SeriesKey, d.PlayedAtUtc, d.MapName, d.TimelineObjectKey })
			.ToListAsync(cancellationToken);
		var matches = new List<RoundModelMatch>();
		var skipped = 0;
		var done = 0;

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

			progress((double)++done / demos.Count);
		}

		return (matches, skipped);
	}

	/// <summary>Our matches, used only to check the fitted model. An unreadable one is logged and left out.</summary>
	public static async Task<List<RoundModelMatch>> LoadOwnAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Action<double> progress,
		CancellationToken cancellationToken)
	{
		var own = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => a.ParserVersion >= TrainingDataSummary.FirstParserVersionWithPositions)
			.Join(dbContext.MatchResults.AsNoTracking(), a => a.MatchResultId, r => r.Id,
				(a, r) => new { a.Id, a.ObjectKey, a.CreatedAtUtc, a.ExcludedSteamIds, r.PlayedAtUtc })
			.ToListAsync(cancellationToken);
		var matches = new List<RoundModelMatch>();
		var done = 0;

		foreach (var match in own)
		{
			// The same signatures the data counts use, so a game that is also a pro demo is recognised.
			var info = await OwnMatchSignatures.GetAsync(
				fileStorage, match.Id, match.ObjectKey, match.CreatedAtUtc, match.ExcludedSteamIds, cancellationToken);
			if (info is not null && await ReadAsync(fileStorage, logger, match.ObjectKey, cancellationToken) is { } timeline)
			{
				matches.Add(new RoundModelMatch(
					info.Signature,
					info.SeriesKey,
					match.PlayedAtUtc,
					true,
					timeline.MapName,
					RoundStateExtractor.Extract(RoundParticipants.Exclude(timeline, match.ExcludedSteamIds))));
			}
			else if (info is null)
			{
				logger.LogWarning("Pominięto w sprawdzeniu nieczytelną oś czasu {ObjectKey}", match.ObjectKey);
			}

			progress((double)++done / own.Count);
		}

		return matches;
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
