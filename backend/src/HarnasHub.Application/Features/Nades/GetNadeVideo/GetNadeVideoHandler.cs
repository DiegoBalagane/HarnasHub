#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadeVideo;

/// <summary>Handles <see cref="GetNadeVideoQuery"/>.</summary>
public class GetNadeVideoHandler(IApplicationDbContext dbContext, IFileStorage fileStorage)
	: IRequestHandler<GetNadeVideoQuery, ErrorOr<NadeVideoLink>>
{
	#region Public Fields

	/// <summary>How long a signed address works.</summary>
	public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(1);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<NadeVideoLink>> Handle(GetNadeVideoQuery request, CancellationToken cancellationToken)
	{
		var videoId = await dbContext.NadeEntries
			.Where(n => n.Id == request.NadeId)
			.Select(n => n.VideoId)
			.FirstOrDefaultAsync(cancellationToken);

		if (videoId is not { } id)
		{
			return NadeErrors.VideoNotFound;
		}

		if (!fileStorage.IsConfigured)
		{
			return NadeErrors.StorageUnavailable;
		}

		var expiresAtUtc = DateTime.UtcNow.Add(LinkLifetime);
		var url = await fileStorage.CreatePresignedDownloadUrlAsync(StorageKeys.NadeVideo(id), LinkLifetime, cancellationToken);
		return new NadeVideoLink(url, expiresAtUtc);
	}

	#endregion
}
