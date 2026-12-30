using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Nades.UpdateNadePosition;

/// <summary>Handles <see cref="UpdateNadePositionCommand"/>. Only the entry's author or Coach/Manager may move or clear its pin.</summary>
public class UpdateNadePositionHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateNadePositionCommand, ErrorOr<NadeEntryDto>>
{
	#region Public Methods

	public async Task<ErrorOr<NadeEntryDto>> Handle(UpdateNadePositionCommand request, CancellationToken cancellationToken)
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

		var hasAutomaticName = NadeNaming.IsAutomatic(entry);

		entry.LandingX = request.X;
		entry.LandingY = request.Y;

		if (request.X is null)
		{
			entry.ThrowX = null;
			entry.ThrowY = null;
		}
		else if (request.ThrowX is not null)
		{
			entry.ThrowX = request.ThrowX;
			entry.ThrowY = request.ThrowY;
		}

		if (hasAutomaticName)
		{
			entry.Title = NadeNaming.Resolve(
				null, entry.MapName, entry.Type, entry.ThrowX, entry.ThrowY, entry.LandingX, entry.LandingY);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("nades", cancellationToken);

		return entry.ToDto();
	}

	#endregion
}
