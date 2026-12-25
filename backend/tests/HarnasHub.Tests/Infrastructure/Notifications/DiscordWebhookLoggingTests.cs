using System.Collections.Concurrent;
using System.Net;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure;
using HarnasHub.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Notifications;

public class DiscordWebhookLoggingTests
{
	#region Public Methods

	[Theory]
	[InlineData(HttpStatusCode.NoContent)]
	[InlineData(HttpStatusCode.NotFound)]
	public async Task Never_writes_the_webhook_token_to_the_logs(HttpStatusCode status)
	{
		var logs = new CapturingLoggerProvider();
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?> { ["Discord:WebhookUrl"] = "https://discord.test/api/webhooks/123/FAKE-TOKEN" })
			.Build();
		var services = new ServiceCollection();
		services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
		services.AddInfrastructure(configuration);
		services.AddHttpClient(nameof(IDiscordNotifier)).ConfigurePrimaryHttpMessageHandler(() => new StubHandler(status));
		await using var provider = services.BuildServiceProvider();

		var sent = await provider.GetRequiredService<IDiscordNotifier>().SendAsync(DiscordChannel.Announcements, "hej");

		Assert.Equal(status == HttpStatusCode.NoContent, sent);
		Assert.DoesNotContain(logs.Messages, message => message.Contains("FAKE-TOKEN", StringComparison.Ordinal));
	}

	#endregion

	private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			Task.FromResult(new HttpResponseMessage(status));
	}

	private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
	{
		public ConcurrentQueue<string> Messages { get; } = [];
		public ILogger CreateLogger(string categoryName) => this;
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull
		{
			Messages.Enqueue(state.ToString() ?? "");
			return null;
		}
		public bool IsEnabled(LogLevel logLevel) => true;
		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
			Messages.Enqueue($"{formatter(state, exception)} {exception}");
		public void Dispose() { }
	}
}
