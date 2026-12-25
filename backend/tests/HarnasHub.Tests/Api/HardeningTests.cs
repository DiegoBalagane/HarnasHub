using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.Auth;
using HarnasHub.Api.Endpoints.MatchResults;
using HarnasHub.Api.Endpoints.OpponentReport;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace HarnasHub.Tests.Api;

public class HardeningTests
{
	#region Public Methods

	[Theory]
	[InlineData("/api/opponents/report/link-preview")]
	[InlineData("/api/results/faceit-match")]
	public async Task Faceit_lookups_have_their_own_rate_limit(string route)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<int>(0));
		await using var app = builder.Build();
		OpponentReportEndpoints.MapEndpoints(app);
		MatchResultsEndpoints.MapEndpoints(app);

		var endpoint = Assert.Single(
			((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>(),
			candidate => candidate.RoutePattern.RawText == route);

		Assert.Equal(RateLimitPolicies.FaceitLookup, endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName);
	}

	[Fact]
	public async Task Signing_out_everywhere_requires_a_signed_in_caller()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<int>(0));
		await using var app = builder.Build();
		AuthEndpoints.MapEndpoints(app);

		var endpoint = Assert.Single(
			((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>(),
			candidate => candidate.RoutePattern.RawText == "/api/auth/logout-all");

		Assert.NotEmpty(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>());
	}

	[Theory]
	[InlineData("Production", "", 1)]
	[InlineData("Staging", " ", 1)]
	[InlineData("Production", "123", 0)]
	[InlineData("Development", "", 0)]
	public void Warns_when_anyone_can_sign_in_outside_development(string environment, string guildId, int warnings)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?> { ["DiscordOAuth:RequiredGuildId"] = guildId })
			.Build();
		var logger = new CountingLogger();

		StartupWarnings.CheckRequiredGuild(logger, configuration, new Environment(environment));

		Assert.Equal(warnings, logger.Warnings);
	}

	[Fact]
	public void The_base_configuration_trusts_no_local_origin()
	{
		var configuration = new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json")).Build();

		Assert.Empty(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []);
	}

	#endregion

	private sealed class Environment(string name) : IHostEnvironment
	{
		public string EnvironmentName { get; set; } = name;
		public string ApplicationName { get; set; } = "t";
		public string ContentRootPath { get; set; } = "";
		public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
	}

	private sealed class CountingLogger : ILogger
	{
		public int Warnings { get; private set; }
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
		public bool IsEnabled(LogLevel logLevel) => true;
		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			if (logLevel == LogLevel.Warning)
			{
				Warnings++;
			}
		}
	}
}
