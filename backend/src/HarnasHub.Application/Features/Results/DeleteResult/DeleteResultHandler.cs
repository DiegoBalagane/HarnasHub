using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Results.DeleteResult;

/// <summary>Handles <see cref="DeleteResultCommand"/> by removing the result and everything linked to it through <see cref="ResultRemoval"/>.</summary>
public class DeleteResultHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier, IFileStorage fileStorage)
	: IRequestHandler<DeleteResultCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeleteResultCommand request, CancellationToken cancellationToken)
	{
		var result = await dbContext.MatchResults.FirstOrDefaultAsync(r => r.Id == request.MatchResultId, cancellationToken);

		if (result is null)
		{
			return ResultErrors.MatchNotFound;
		}

		var analyses = await ResultRemoval.StageAsync(dbContext, [result], cancellationToken);
		await dbContext.SaveChangesAsync(cancellationToken);

		await ResultRemoval.DeleteFilesAsync(fileStorage, analyses);

		await realtimeNotifier.NotifyAsync("results", cancellationToken);
		await realtimeNotifier.NotifyAsync("stats", cancellationToken);
		await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);

		return Result.Success;
	}

	#endregion
}
