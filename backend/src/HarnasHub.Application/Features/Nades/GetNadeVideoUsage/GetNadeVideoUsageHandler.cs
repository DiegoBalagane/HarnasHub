#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadeVideoUsage;

/// <summary>Handles <see cref="GetNadeVideoUsageQuery"/>.</summary>
public class GetNadeVideoUsageHandler(IApplicationDbContext dbContext, IOptions<NadeVideoOptions> options)
	: IRequestHandler<GetNadeVideoUsageQuery, ErrorOr<NadeVideoUsage>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<NadeVideoUsage>> Handle(GetNadeVideoUsageQuery request, CancellationToken cancellationToken)
	{
		var withVideo = dbContext.NadeEntries.Where(n => n.VideoId != null);
		var used = await withVideo.SumAsync(n => n.VideoSizeBytes ?? 0, cancellationToken);
		var count = await withVideo.CountAsync(cancellationToken);

		return new NadeVideoUsage(used, options.Value.TeamLimitMb * 1024L * 1024L, count);
	}

	#endregion
}
