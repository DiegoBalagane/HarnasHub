#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadePoster;

/// <summary>Handles <see cref="GetNadePosterQuery"/>; the caller disposes the stream.</summary>
public class GetNadePosterHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetNadePosterHandler> logger)
	: IRequestHandler<GetNadePosterQuery, ErrorOr<Stream>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Stream>> Handle(GetNadePosterQuery request, CancellationToken cancellationToken)
	{
		var exists = await dbContext.NadeEntries
			.AnyAsync(n => n.Id == request.NadeId && n.VideoId == request.VideoId, cancellationToken);

		if (!exists || !fileStorage.IsConfigured)
		{
			return NadeErrors.VideoNotFound;
		}

		try
		{
			return await fileStorage.OpenReadAsync(StorageKeys.NadePoster(request.VideoId), cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się odczytać miniatury filmu {VideoId}", request.VideoId);
			return NadeErrors.VideoNotFound;
		}
	}

	#endregion
}
