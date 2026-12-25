using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using HarnasHub.Api.Common;
using HarnasHub.Api.Hubs;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Auth.LogoutEverywhere;
using HarnasHub.Application.Features.Auth.RefreshSession;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace HarnasHub.Tests.Api;

public class SessionRevocationTests
{
	#region Private Fields

	private static readonly JwtSettings Settings = new() { Secret = new string('k', 64), Issuer = "i", Audience = "a", ExpiryMinutes = 43200 };

	private static readonly JwtTokenGenerator Generator = new(Options.Create(Settings));

	#endregion

	#region Public Methods

	[Fact]
	public async Task Signing_out_everywhere_ends_tokens_issued_before_but_not_after()
	{
		await using var db = TestApplicationDbContext.Create();
		var user = User();
		db.Users.Add(user);
		await db.SaveChangesAsync(CancellationToken.None);
		await using var app = await StartAsync(db);
		using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
		var old = Generator.GenerateToken(user);
		var legacy = LegacyToken(user.Id);
		Assert.Equal(HttpStatusCode.OK, await GetAsync(client, old));
		Assert.Equal(HttpStatusCode.OK, await GetAsync(client, legacy));

		var notifier = new TestRealtimeNotifier();
		var result = await new LogoutEverywhereHandler(db, new TestCurrentUserService(user.Id), notifier)
			.Handle(new LogoutEverywhereCommand(), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal([user.Id], notifier.Disconnected);
		Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync(client, old));
		Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync(client, legacy));
		Assert.Equal(HttpStatusCode.OK, await GetAsync(client, Generator.GenerateToken(user)));
	}

	[Fact]
	public void A_token_never_outlives_the_maximum_session_length()
	{
		var startedAt = DateTime.UtcNow - SessionRules.MaxLifetime + TimeSpan.FromDays(1);

		var token = new JwtSecurityTokenHandler().ReadJwtToken(Generator.GenerateToken(User(), startedAt));

		Assert.Equal(startedAt + SessionRules.MaxLifetime, token.ValidTo, TimeSpan.FromSeconds(2));
		Assert.Equal(
			new DateTimeOffset(startedAt).ToUnixTimeSeconds().ToString(),
			token.Claims.Single(claim => claim.Type == SessionRules.StartedAtClaim).Value);
	}

	[Fact]
	public async Task Refreshing_keeps_the_start_of_the_session()
	{
		await using var db = TestApplicationDbContext.Create();
		var user = User();
		db.Users.Add(user);
		await db.SaveChangesAsync(CancellationToken.None);
		var startedAt = DateTime.UtcNow.AddDays(-10);
		var current = new TestCurrentUserService(user.Id, sessionStartedAtUtc: startedAt);

		var result = await new RefreshSessionHandler(db, current, Generator).Handle(new RefreshSessionCommand(), CancellationToken.None);

		var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken);
		Assert.Equal(
			new DateTimeOffset(startedAt).ToUnixTimeSeconds().ToString(),
			token.Claims.Single(claim => claim.Type == SessionRules.StartedAtClaim).Value);
	}

	[Theory]
	[InlineData(89, false)]
	[InlineData(91, true)]
	public async Task A_session_can_be_refreshed_only_within_the_maximum_length(int ageDays, bool refused)
	{
		await using var db = TestApplicationDbContext.Create();
		var user = User();
		db.Users.Add(user);
		await db.SaveChangesAsync(CancellationToken.None);
		var current = new TestCurrentUserService(user.Id, sessionStartedAtUtc: DateTime.UtcNow.AddDays(-ageDays));

		var result = await new RefreshSessionHandler(db, current, Generator).Handle(new RefreshSessionCommand(), CancellationToken.None);

		Assert.Equal(refused, result.IsError);
		if (refused)
		{
			Assert.Equal("Auth.SessionExpired", result.FirstError.Code);
		}
	}

	[Fact]
	public void Signing_out_everywhere_closes_only_that_users_connections()
	{
		var connections = new LiveConnections();
		var (mine, other) = (new FakeHubCaller("a"), new FakeHubCaller("b"));
		var userId = Guid.NewGuid();
		connections.Add(userId, mine);
		connections.Add(Guid.NewGuid(), other);

		connections.CloseOf(userId);

		Assert.True(mine.Aborted);
		Assert.False(other.Aborted);
	}

	#endregion

	#region Private Methods

	private static User User() => new() { Id = Guid.NewGuid(), DiscordId = "1", DisplayName = "A", AccessLevel = AccessLevel.Player };

	/// <summary>A token as issued before sessions were versioned.</summary>
	private static string LegacyToken(Guid userId) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
		Settings.Issuer, Settings.Audience, [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())],
		expires: DateTime.UtcNow.AddDays(1),
		signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Settings.Secret)), SecurityAlgorithms.HmacSha256)));

	private static async Task<WebApplication> StartAsync(IApplicationDbContext db)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Logging.ClearProviders();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Services.AddSingleton(db);
		builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
		{
			options.TokenValidationParameters = new TokenValidationParameters
			{
				ValidIssuer = Settings.Issuer,
				ValidAudience = Settings.Audience,
				IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Settings.Secret))
			};
			options.Events = new JwtBearerEvents { OnTokenValidated = CurrentAccountValidation.ValidateAsync };
		});
		builder.Services.AddAuthorization();
		var app = builder.Build();
		app.UseAuthentication();
		app.UseAuthorization();
		app.MapGet("/me", () => Results.Ok()).RequireAuthorization();
		await app.StartAsync();
		return app;
	}

	private static async Task<HttpStatusCode> GetAsync(HttpClient client, string token)
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, "/me");
		request.Headers.Authorization = new("Bearer", token);
		return (await client.SendAsync(request)).StatusCode;
	}

	#endregion
}
