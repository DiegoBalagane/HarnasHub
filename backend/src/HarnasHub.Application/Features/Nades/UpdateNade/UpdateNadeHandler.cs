#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Nades.UpdateNade;

/// <summary>Handles <see cref="UpdateNadeCommand"/>. Only the entry's author or Coach/Manager may edit it.</summary>
public class UpdateNadeHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateNadeCommand, ErrorOr<NadeEntryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<NadeEntryDto>> Handle(UpdateNadeCommand request, CancellationToken cancellationToken)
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

		// An untouched automatic name follows the new type.
		var keepsAutomaticName = request.Title == entry.Title && NadeNaming.IsAutomatic(entry);

		entry.Type = request.Type;
		entry.Title = NadeNaming.Resolve(
			keepsAutomaticName ? null : request.Title,
			entry.MapName, entry.Type, entry.ThrowX, entry.ThrowY, entry.LandingX, entry.LandingY);
		entry.Side = request.Side;
		entry.Description = request.Description;
		entry.YoutubeUrl = request.YoutubeUrl;

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("nades", cancellationToken);

		return entry.ToDto();
	}

	#endregion
}
