using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Entities;
using MediatR;

namespace HarnasHub.Application.Features.Nades.AddNade;

/// <summary>Handles <see cref="AddNadeCommand"/> by persisting the new nade entry.</summary>
public class AddNadeHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<AddNadeCommand, ErrorOr<NadeEntryDto>>
{
	#region Public Methods

	public async Task<ErrorOr<NadeEntryDto>> Handle(AddNadeCommand request, CancellationToken cancellationToken)
	{
		var entry = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = request.MapName,
			Type = request.Type,
			Side = request.Side,
			Title = NadeNaming.Resolve(
				request.Title, request.MapName, request.Type,
				request.ThrowX, request.ThrowY, request.LandingX, request.LandingY),
			Description = request.Description,
			YoutubeUrl = request.YoutubeUrl,
			LandingX = request.LandingX,
			LandingY = request.LandingY,
			ThrowX = request.ThrowX,
			ThrowY = request.ThrowY,
			CreatedByUserId = currentUser.UserId,
			CreatedAtUtc = DateTime.UtcNow
		};

		dbContext.NadeEntries.Add(entry);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("nades", cancellationToken);

		return entry.ToDto();
	}

	#endregion
}
