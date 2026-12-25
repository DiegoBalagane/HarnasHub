using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Hubs;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HarnasHub.Tests.Api;

public class AccountAccessTests
{
	[Fact]
	public async Task Should_replace_the_roles_of_the_token_with_the_stored_ones()
	{
		await using var db = TestApplicationDbContext.Create();
		var id = Guid.NewGuid();
		db.Users.Add(new User { Id = id, DiscordId = "1", DisplayName = "A", AccessLevel = AccessLevel.Player, IsCoach = true });
		await db.SaveChangesAsync(CancellationToken.None);

		var context = Context(db, id, "Manager");
		await CurrentAccountValidation.ValidateAsync(context);

		Assert.Null(context.Result);
		Assert.Equal(["Player", "Coach"], context.Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value));
	}

	[Fact]
	public async Task Should_reject_the_token_of_a_removed_account()
	{
		await using var db = TestApplicationDbContext.Create();

		var context = Context(db, Guid.NewGuid(), "Manager");
		await CurrentAccountValidation.ValidateAsync(context);

		Assert.False(context.Result!.Succeeded);
	}

	[Fact]
	public void Should_close_only_the_connections_of_users_who_lost_access()
	{
		var connections = new LiveConnections();
		var (kept, dropped) = (new FakeCaller("a"), new FakeCaller("b"));
		var allowed = Guid.NewGuid();
		connections.Add(allowed, kept);
		connections.Add(Guid.NewGuid(), dropped);

		connections.CloseAllExcept(new HashSet<Guid> { allowed });

		Assert.False(kept.Aborted);
		Assert.True(dropped.Aborted);
		Assert.Equal([allowed], connections.UserIds());
	}

	private static TokenValidatedContext Context(IApplicationDbContext db, Guid userId, string role)
	{
		var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(db).BuildServiceProvider() };
		var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, role)], "test");

		return new TokenValidatedContext(
			http, new AuthenticationScheme("Bearer", null, typeof(JwtBearerHandler)), new JwtBearerOptions())
		{ Principal = new ClaimsPrincipal(identity) };
	}

	private sealed class FakeCaller(string id) : HubCallerContext
	{
		public bool Aborted { get; private set; }
		public override string ConnectionId => id;
		public override string? UserIdentifier => null;
		public override ClaimsPrincipal? User => null;
		public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
		public override IFeatureCollection Features { get; } = new FeatureCollection();
		public override CancellationToken ConnectionAborted => CancellationToken.None;
		public override void Abort() => Aborted = true;
	}
}
