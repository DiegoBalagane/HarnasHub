using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;

namespace HarnasHub.Tests.Common;

/// <summary>A live connection that only records whether it was closed.</summary>
public sealed class FakeHubCaller(string id) : HubCallerContext
{
	#region Public Properties

	public bool Aborted { get; private set; }
	public override string ConnectionId => id;
	public override string? UserIdentifier => null;
	public override ClaimsPrincipal? User => null;
	public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
	public override IFeatureCollection Features { get; } = new FeatureCollection();
	public override CancellationToken ConnectionAborted => CancellationToken.None;

	#endregion

	#region Public Methods

	public override void Abort() => Aborted = true;

	#endregion
}
