#region Usings

using System.Security.Cryptography;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;

/// <summary>Handles <see cref="AnalyzeTrainingDemoCommand"/>: parses the demo, stores its anonymised timeline under
/// <c>training/demos/</c> and records it. The uploaded .dem is deleted whatever happens.</summary>
public class AnalyzeTrainingDemoHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IDemoParser demoParser,
	ICurrentUserService currentUser,
	ILogger<AnalyzeTrainingDemoHandler> logger) : IRequestHandler<AnalyzeTrainingDemoCommand, ErrorOr<TrainingDemoAnalysisDto>>
{
	#region Public Fields

	/// <summary>Shown when the very same file is already there.</summary>
	public const string SameFile = "Ten plik jest już dodany.";

	/// <summary>Shown when the same match came from another file.</summary>
	public const string SameGame = "Ten mecz jest już dodany (z innego pliku).";

	/// <summary>Object storage prefix of training timelines, apart from everything team statistics read.</summary>
	public const string TimelinePrefix = "training/demos/";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<TrainingDemoAnalysisDto>> Handle(AnalyzeTrainingDemoCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return RoundModelErrors.StorageNotConfigured();
		}

		var tempFilePath = Path.GetTempFileName();
		try
		{
			var contentHash = await DownloadAsync(request.ObjectKey, tempFilePath, cancellationToken);
			if (await dbContext.TrainingDemos.AnyAsync(d => d.ContentHash == contentHash, cancellationToken))
			{
				return new TrainingDemoAnalysisDto(null, SameFile);
			}

			if (await ParseAsync(tempFilePath, request.ObjectKey, cancellationToken) is not { } timeline)
			{
				return RoundModelErrors.InvalidDemoFile();
			}

			return await StoreAsync(request, contentHash, timeline, cancellationToken);
		}
		catch (UnsupportedDemoVersionException ex)
		{
			logger.LogWarning(ex, "Demka treningowa z nieobsługiwanej wersji CS2 (ObjectKey={ObjectKey})", request.ObjectKey);
			return DemoErrors.UnsupportedVersion;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się przeanalizować demki treningowej (ObjectKey={ObjectKey})", request.ObjectKey);
			return RoundModelErrors.SaveFailed();
		}
		finally
		{
			File.Delete(tempFilePath);
			await TryDeleteAsync(request.ObjectKey);
		}
	}

	#endregion

	#region Private Methods

	// Null when the parser rejects the file; a newer CS2 version keeps its own message.
	private async Task<DemoTimeline?> ParseAsync(string path, string objectKey, CancellationToken cancellationToken)
	{
		try
		{
			await using var stream = File.OpenRead(path);

			// MatchAnalysis, not FullTimeline: a round without position samples cannot be used.
			return await demoParser.ParseAsync(stream, DemoParseOptions.MatchAnalysis, cancellationToken);
		}
		catch (Exception ex) when (ex is not (OperationCanceledException or UnsupportedDemoVersionException))
		{
			logger.LogWarning(ex, "Nie udało się sparsować demki treningowej (ObjectKey={ObjectKey})", objectKey);
			return null;
		}
	}

	private async Task<string> DownloadAsync(string objectKey, string path, CancellationToken cancellationToken)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		await using var source = await fileStorage.OpenReadAsync(objectKey, cancellationToken);
		await using var target = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);

		var buffer = new byte[128 * 1024];
		int read;
		while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
		{
			hash.AppendData(buffer, 0, read);
			await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
		}

		return Convert.ToHexStringLower(hash.GetHashAndReset());
	}

	private async Task<ErrorOr<TrainingDemoAnalysisDto>> StoreAsync(
		AnalyzeTrainingDemoCommand request, string contentHash, DemoTimeline timeline, CancellationToken cancellationToken)
	{
		if (timeline.Rounds.Count == 0)
		{
			return RoundModelErrors.InvalidDemoFile();
		}

		var usableRounds = RoundStateExtractor.Extract(timeline).Count;
		if (usableRounds == 0)
		{
			return RoundModelErrors.NoUsableRounds();
		}

		// Both keys come from the real timeline, before anonymisation, exactly as for our own matches.
		var signature = RoundModelKeys.GameSignature(timeline);
		if (await dbContext.TrainingDemos.AnyAsync(d => d.GameSignature == signature, cancellationToken))
		{
			return new TrainingDemoAnalysisDto(null, SameGame);
		}

		var id = Guid.NewGuid();
		var demo = new TrainingDemo
		{
			Id = id,
			MapName = timeline.MapName,
			RawMapName = timeline.RawMapName,
			RoundsCount = usableRounds,
			PlayedAtUtc = request.PlayedAtUtc,
			Source = request.Source.Trim(),
			TimelineObjectKey = $"{TimelinePrefix}{id:N}.json.gz",
			ParserVersion = DemoTimelineSerializer.CurrentParserVersion,
			ContentHash = contentHash,
			GameSignature = signature,
			SeriesKey = RoundModelKeys.SeriesKey(timeline),
			CreatedByUserId = currentUser.UserId,
			CreatedAtUtc = DateTime.UtcNow
		};

		var saved = false;
		try
		{
			using var buffer = new MemoryStream();
			await DemoTimelineSerializer.SerializeAsync(
				buffer, TimelineAnonymizer.Anonymize(timeline), demo.ParserVersion, cancellationToken);
			buffer.Position = 0;
			await fileStorage.UploadAsync(demo.TimelineObjectKey, buffer, "application/gzip", cancellationToken);

			dbContext.TrainingDemos.Add(demo);
			// Not cancellable: an interrupted commit would leave a row whose file the block below deletes.
			await dbContext.SaveChangesAsync(CancellationToken.None);
			saved = true;
			return new TrainingDemoAnalysisDto(TrainingDemoDto.From(demo), null);
		}
		catch (DbUpdateException ex)
		{
			// Another analysis of the same demo won the race for the unique index.
			logger.LogInformation(ex, "Demka treningowa została dodana równolegle");
			if (await dbContext.TrainingDemos.AsNoTracking().AnyAsync(d => d.ContentHash == contentHash, cancellationToken))
			{
				return new TrainingDemoAnalysisDto(null, SameFile);
			}

			return await dbContext.TrainingDemos.AsNoTracking().AnyAsync(d => d.GameSignature == signature, cancellationToken)
				? new TrainingDemoAnalysisDto(null, SameGame)
				: RoundModelErrors.SaveFailed();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się zapisać demki treningowej");
			return RoundModelErrors.SaveFailed();
		}
		finally
		{
			if (!saved)
			{
				await TryDeleteAsync(demo.TimelineObjectKey);
			}
		}
	}

	// Not tied to the job's token: a cancelled job must still not leave files behind.
	private async Task TryDeleteAsync(string objectKey)
	{
		try
		{
			await fileStorage.DeleteAsync(objectKey, CancellationToken.None);
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Nie udało się usunąć obiektu {ObjectKey}", objectKey);
		}
	}

	#endregion
}
