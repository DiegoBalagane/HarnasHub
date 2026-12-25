using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace HarnasHub.Api.Hubs;

/// <summary>The open live-update connections and whose they are, so that one can be closed when access is taken away.</summary>
public class LiveConnections
{
	#region Private Fields

	private readonly ConcurrentDictionary<string, (Guid UserId, HubCallerContext Context)> _connections = new();

	#endregion

	#region Public Methods

	public void Add(Guid userId, HubCallerContext context) => _connections[context.ConnectionId] = (userId, context);

	public void Remove(string connectionId) => _connections.TryRemove(connectionId, out _);

	/// <summary>Ids of the users who have at least one connection open.</summary>
	public IReadOnlyCollection<Guid> UserIds() => _connections.Values.Select(entry => entry.UserId).Distinct().ToList();

	/// <summary>Closes every connection of one user.</summary>
	public void CloseOf(Guid userId)
	{
		foreach (var (connectionId, entry) in _connections)
		{
			if (entry.UserId == userId)
			{
				Remove(connectionId);
				entry.Context.Abort();
			}
		}
	}

	/// <summary>Closes every connection of users who are not in <paramref name="allowed"/>.</summary>
	public void CloseAllExcept(IReadOnlySet<Guid> allowed)
	{
		foreach (var (connectionId, entry) in _connections)
		{
			if (!allowed.Contains(entry.UserId))
			{
				Remove(connectionId);
				entry.Context.Abort();
			}
		}
	}

	#endregion
}
