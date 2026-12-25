using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Auth.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Auth.LogoutEverywhere;

/// <summary>Handles <see cref="LogoutEverywhereCommand"/> by raising the caller's session version.</summary>
public class LogoutEverywhereHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<LogoutEverywhereCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(LogoutEverywhereCommand request, CancellationToken cancellationToken)
	{
		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId, cancellationToken);

		if (user is null)
		{
			return AuthErrors.UserNotFound;
		}

		user.SessionVersion++;
		await dbContext.SaveChangesAsync(cancellationToken);
		realtimeNotifier.Disconnect(user.Id);

		return Result.Success;
	}

	#endregion
}
