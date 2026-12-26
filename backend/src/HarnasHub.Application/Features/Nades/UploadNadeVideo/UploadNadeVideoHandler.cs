#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Application.Features.Nades.UploadNadeVideo;

/// <summary>Handles <see cref="UploadNadeVideoCommand"/> in this order: permission, size, structure, team limit, upload of
/// both objects under a new id, save, removal of the replaced objects.</summary>
public class UploadNadeVideoHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier,
	IFileStorage fileStorage,
	IOptions<NadeVideoOptions> options,
	ILogger<UploadNadeVideoHandler> logger)
	: IRequestHandler<UploadNadeVideoCommand, ErrorOr<NadeEntryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<NadeEntryDto>> Handle(UploadNadeVideoCommand request, CancellationToken cancellationToken)
	{
		var entry = await dbContext.NadeEntries.FirstOrDefaultAsync(n => n.Id == request.NadeId, cancellationToken);

		if (entry is null)
		{
			return NadeErrors.NotFound;
		}

		if (!currentUser.CanModify(entry))
		{
			return NadeErrors.NotYourEntry;
		}

		if (!fileStorage.IsConfigured)
		{
			return NadeErrors.StorageUnavailable;
		}

		var checkedFiles = Check(request);
		if (checkedFiles.IsError)
		{
			return checkedFiles.Errors;
		}

		var size = (long)request.Video.Length + request.Poster.Length;
		var limit = options.Value.TeamLimitMb * 1024L * 1024L;
		var others = await dbContext.NadeEntries
			.Where(n => n.Id != entry.Id)
			.SumAsync(n => n.VideoSizeBytes ?? 0, cancellationToken);

		// Two uploads at once may overshoot by one film; that is accepted.
		if (others + size > limit)
		{
			return NadeErrors.TeamVideoLimit(limit);
		}

		return await StoreAsync(entry, request, checkedFiles.Value, size, cancellationToken);
	}

	#endregion

	#region Private Methods

	private static ErrorOr<Mp4VideoInfo> Check(UploadNadeVideoCommand request)
	{
		if (request.Video.LongLength > UploadLimits.MaxNadeVideoBytes)
		{
			return NadeErrors.InvalidVideo($"film może mieć najwyżej {UploadLimits.MaxNadeVideoBytes / (1024 * 1024)} MB");
		}

		if (request.Poster.LongLength > UploadLimits.MaxNadePosterBytes)
		{
			return NadeErrors.InvalidPoster($"może mieć najwyżej {UploadLimits.MaxNadePosterBytes / 1024} KB");
		}

		var video = Mp4VideoInspector.Inspect(request.Video);
		if (video.IsError)
		{
			return video;
		}

		var poster = JpegPosterInspector.Inspect(request.Poster);
		return poster.IsError ? poster.Errors : video;
	}

	private async Task<ErrorOr<NadeEntryDto>> StoreAsync(
		NadeEntry entry, UploadNadeVideoCommand request, Mp4VideoInfo info, long size, CancellationToken cancellationToken)
	{
		var videoId = Guid.NewGuid();
		var replacedId = entry.VideoId;

		try
		{
			using (var video = new MemoryStream(request.Video, writable: false))
			{
				await fileStorage.UploadAsync(StorageKeys.NadeVideo(videoId), video, "video/mp4", cancellationToken);
			}

			using (var poster = new MemoryStream(request.Poster, writable: false))
			{
				await fileStorage.UploadAsync(StorageKeys.NadePoster(videoId), poster, "image/jpeg", cancellationToken);
			}

			entry.VideoId = videoId;
			entry.VideoSizeBytes = size;
			entry.VideoDurationMs = info.DurationMs;
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (Exception ex)
		{
			await DiscardAsync(videoId);
			if (ex is OperationCanceledException)
			{
				throw;
			}

			logger.LogError(ex, "Nie udało się zapisać filmu granatu {NadeId}", entry.Id);
			return NadeErrors.VideoUploadFailed;
		}

		if (replacedId is { } old)
		{
			await NadeVideoFiles.DeleteAsync(fileStorage, old, logger);
		}

		await realtimeNotifier.NotifyAsync("nades", cancellationToken);
		return entry.ToDto();
	}

	// A save can fail after the database has taken it, so the new files go only when no entry points at them;
	// when that cannot be checked the hourly cleanup decides.
	private async Task DiscardAsync(Guid videoId)
	{
		try
		{
			if (await dbContext.NadeEntries.AsNoTracking().AnyAsync(n => n.VideoId == videoId, CancellationToken.None))
			{
				return;
			}
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Nie można sprawdzić, czy film {VideoId} jest używany", videoId);
			return;
		}

		await NadeVideoFiles.DeleteAsync(fileStorage, videoId, logger);
	}

	#endregion
}
