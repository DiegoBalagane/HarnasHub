using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Hubs;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
	public void Should_give_a_guest_no_coach_role_even_with_the_tag_set()
	{
		var identity = new ClaimsIdentity("test");

		CurrentAccountValidation.ApplyRoles(identity, AccessLevel.Guest, isCoach: true);

		Assert.Equal(["Guest"], identity.FindAll(identity.RoleClaimType).Select(c => c.Value));
	}

	[Fact]
	public void Should_issue_no_coach_role_to_a_guest()
	{
		var generator = new JwtTokenGenerator(Options.Create(new JwtSettings
		{
			Secret = new string('k', 64),
			Issuer = "i",
			Audience = "a",
			ExpiryMinutes = 5
		}));
		var user = new User { Id = Guid.NewGuid(), DisplayName = "A", AccessLevel = AccessLevel.Guest, IsCoach = true };

		var token = new JwtSecurityTokenHandler().ReadJwtToken(generator.GenerateToken(user));

		Assert.Equal(["Guest"], token.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value));
	}

	[Fact]
	public async Task Should_close_the_live_connection_of_a_guest_who_still_has_the_coach_tag()
	{
		await using var db = TestApplicationDbContext.Create();
		var id = Guid.NewGuid();
		db.Users.Add(new User { Id = id, DiscordId = "1", DisplayName = "A", AccessLevel = AccessLevel.Guest, IsCoach = true });
		await db.SaveChangesAsync(CancellationToken.None);
		var connections = new LiveConnections();
		var caller = new FakeHubCaller("a");
		connections.Add(id, caller);
		var scopes = new ServiceCollection().AddSingleton<IApplicationDbContext>(db).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		var notifier = new SignalRRealtimeNotifier(new FakeHubContext(), connections, scopes, NullLogger<SignalRRealtimeNotifier>.Instance);

		await notifier.NotifyAsync("roster");

		Assert.True(caller.Aborted);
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
		var (kept, dropped) = (new FakeHubCaller("a"), new FakeHubCaller("b"));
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

	private sealed class FakeHubContext : IHubContext<TeamHub>, IHubClients, IClientProxy
	{
		public IHubClients Clients => this;
		public IGroupManager Groups => throw new NotSupportedException();
		public IClientProxy All => this;
		public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => this;
		public IClientProxy Client(string connectionId) => this;
		IClientProxy IHubClients<IClientProxy>.Clients(IReadOnlyList<string> connectionIds) => this;
		public IClientProxy Group(string groupName) => this;
		public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => this;
		IClientProxy IHubClients<IClientProxy>.Groups(IReadOnlyList<string> groupNames) => this;
		public IClientProxy User(string userId) => this;
		public IClientProxy Users(IReadOnlyList<string> userIds) => this;
		public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default) => Task.CompletedTask;
	}
}
