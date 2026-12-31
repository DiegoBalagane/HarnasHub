#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProStatus;

/// <summary>Handles <see cref="GetProStatusQuery"/> from the ready pro rows, without reading any timeline.</summary>
public class GetProStatusHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetProStatusQuery, ErrorOr<ProStatusDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ProStatusDto>> Handle(GetProStatusQuery request, CancellationToken cancellationToken)
	{
		var reference = await TeamBenchmarkStore.LoadAsync(dbContext, request.Map, cancellationToken);

		return reference.Status;
	}

	#endregion
}
