using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HarnasHub.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HarnasHub.Api.Hubs;

/// <summary>
/// Live-update hub — the server pushes an "update" event with a topic string whenever team data changes,
/// and the frontend invalidates the matching cached query instead of polling.
/// </summary>
[Authorize(AuthorizationPolicies.TeamMember)]
public class TeamHub(LiveConnections connections) : Hub
{
	#region Public Methods

	public override Task OnConnectedAsync()
	{
		var subject = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
			?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

		if (Guid.TryParse(subject, out var userId))
		{
			connections.Add(userId, Context);
		}

		return base.OnConnectedAsync();
	}

	public override Task OnDisconnectedAsync(Exception? exception)
	{
		connections.Remove(Context.ConnectionId);
		return base.OnDisconnectedAsync(exception);
	}

	#endregion
}
