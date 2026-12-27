using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HarnasHub.Application.Features.Nades.DeleteNade;

/// <summary>Handles <see cref="DeleteNadeCommand"/>.</summary>
public class DeleteNadeHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier,
	IFileStorage fileStorage,
	ILogger<DeleteNadeHandler> logger)
	: IRequestHandler<DeleteNadeCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeleteNadeCommand request, CancellationToken cancellationToken)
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

		dbContext.NadeSkills.RemoveRange(
			await dbContext.NadeSkills.Where(s => s.NadeEntryId == entry.Id).ToListAsync(cancellationToken));
		dbContext.NadeEntries.Remove(entry);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (entry.VideoId is { } videoId)
		{
			await NadeVideoFiles.DeleteAsync(fileStorage, videoId, logger);
		}

		await realtimeNotifier.NotifyAsync("nades", cancellationToken);

		return Result.Success;
	}

	#endregion
}
