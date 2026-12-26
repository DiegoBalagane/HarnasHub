#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.Nades.DeleteNadeVideo;

/// <summary>Handles <see cref="DeleteNadeVideoCommand"/>: database first, then the stored files.</summary>
public class DeleteNadeVideoHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier,
	IFileStorage fileStorage,
	ILogger<DeleteNadeVideoHandler> logger)
	: IRequestHandler<DeleteNadeVideoCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(DeleteNadeVideoCommand request, CancellationToken cancellationToken)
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

		if (entry.VideoId is not { } videoId)
		{
			return NadeErrors.VideoNotFound;
		}

		entry.VideoId = null;
		entry.VideoSizeBytes = null;
		entry.VideoDurationMs = null;
		await dbContext.SaveChangesAsync(cancellationToken);

		await NadeVideoFiles.DeleteAsync(fileStorage, videoId, logger);
		await realtimeNotifier.NotifyAsync("nades", cancellationToken);
		return Result.Success;
	}

	#endregion
}
