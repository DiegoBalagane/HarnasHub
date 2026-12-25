using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Api.Hubs;

/// <summary>Broadcasts live-update signals to every connected client over <see cref="TeamHub"/>.</summary>
public class SignalRRealtimeNotifier(
	IHubContext<TeamHub> hubContext,
	LiveConnections connections,
	IServiceScopeFactory scopeFactory,
	ILogger<SignalRRealtimeNotifier> logger) : IRealtimeNotifier
{
	#region Public Methods

	public async Task NotifyAsync(string topic, CancellationToken cancellationToken = default)
	{
		// A roster change may have removed someone: their open connection was authorised before it.
		if (topic == "roster")
		{
			await CloseRevokedAsync(cancellationToken);
		}

		await hubContext.Clients.All.SendAsync("update", topic, cancellationToken);
	}

	public void Disconnect(Guid userId) => connections.CloseOf(userId);

	#endregion

	#region Private Methods

	private async Task CloseRevokedAsync(CancellationToken cancellationToken)
	{
		var connected = connections.UserIds();
		if (connected.Count == 0)
		{
			return;
		}

		try
		{
			using var scope = scopeFactory.CreateScope();
			var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
			var allowed = await dbContext.Users
				.Where(user => connected.Contains(user.Id) && user.AccessLevel != AccessLevel.Guest)
				.Select(user => user.Id)
				.ToListAsync(cancellationToken);

			connections.CloseAllExcept(allowed.ToHashSet());
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			// The change itself is already saved; failing the request over this would be wrong.
			logger.LogWarning(exception, "Nie udało się sprawdzić połączeń live-update po zmianie składu");
		}
	}

	#endregion
}
