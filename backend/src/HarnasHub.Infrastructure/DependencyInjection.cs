using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Auth;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Infrastructure.Database;
using HarnasHub.Infrastructure.Demos;
using HarnasHub.Infrastructure.Faceit;
using HarnasHub.Infrastructure.Jobs;
using HarnasHub.Infrastructure.Notifications;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Infrastructure.Storage;
using HarnasHub.Infrastructure.Voice;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HarnasHub.Infrastructure;

/// <summary>Registers the DbContext, auth, notifications, and options bound to configuration.</summary>
public static class DependencyInjection
{
	#region Public Methods

	public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		services.AddDbContext<ApplicationDbContext>(options =>
			options.UseNpgsql(configuration.GetConnectionString("Database")));

		services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
		services.AddScoped<IProBenchmarkLock, ProBenchmarkLock>();

		services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
		services.Configure<DiscordSettings>(configuration.GetSection(DiscordSettings.SectionName));
		services.Configure<DiscordOAuthSettings>(configuration.GetSection(DiscordOAuthSettings.SectionName));
		services.Configure<ReminderSettings>(configuration.GetSection(ReminderSettings.SectionName));
		services.Configure<FrontendSettings>(configuration.GetSection(FrontendSettings.SectionName));
		services.Configure<S3Settings>(configuration.GetSection(S3Settings.SectionName));
		services.Configure<NadeVideoOptions>(configuration.GetSection(NadeVideoOptions.SectionName));
		services.Configure<FaceitOptions>(configuration.GetSection(FaceitOptions.SectionName));
		services.Configure<SteamOpenIdSettings>(configuration.GetSection(SteamOpenIdSettings.SectionName));
		services.AddSingleton<IIntegrationSettings, IntegrationSettings>();

		services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
		services.AddSingleton<ICalendarFeedTokens, CalendarFeedTokens>();
		services.AddHttpClient<IDiscordOAuthClient, DiscordOAuthClient>(client => client.Timeout = TimeSpan.FromSeconds(15));

		services.AddSingleton(TimeProvider.System);
		services.AddSingleton<ISteamLinkStateProtector, SteamLinkStateProtector>();
		// Redirects off and a tiny response cap: the only legitimate answer is two short lines of text.
		services.AddHttpClient<ISteamOpenIdClient, SteamOpenIdClient>(client =>
			{
				client.Timeout = TimeSpan.FromSeconds(10);
				client.MaxResponseContentBufferSize = 16 * 1024;
			})
			.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });

		// No request logging for this client: the webhook token is part of the path, which the default loggers print.
		services.AddHttpClient<IDiscordNotifier, DiscordWebhookNotifier>(client => client.Timeout = TimeSpan.FromSeconds(10))
			.RemoveAllLoggers();
		services.AddSingleton<IFrontendLinks, FrontendLinks>();
		services.AddHostedService<EventReminderService>();
		services.AddHostedService<StorageCleanupService>();
		services.AddHostedService<PlayerMetricBackfillService>();
		services.AddHostedService<ProBenchmarkRecalculationService>();
		services.AddHostedService<TeamStatsBackfillService>();

		// Without Faceit:ApiKey the client reports IsConfigured = false and the sync service exits at once — the app still starts.
		services.AddHttpClient<IFaceitClient, FaceitClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
		// Without Faceit:DownloadsApiToken it reports IsConfigured = false and the UI offers manual uploads only. Demos are
		// ~100 MB, hence the long timeout.
		services.AddHttpClient<IFaceitDemoDownloader, FaceitDemoDownloader>(client => client.Timeout = TimeSpan.FromMinutes(10));
		services.AddHostedService<FaceitSyncService>();

		// The decorator reports parse progress (bytes read) to the running background job, a no-op outside one.
		services.AddSingleton<DemoParseLimiter>();
		services.AddScoped<DemoFileParser>();
		services.AddScoped<IDemoParser, ProgressReportingDemoParser>();

		// Background jobs: in-process channels (lost on restart — the worker fails leftovers on start) + one hosted worker.
		services.Configure<BackgroundJobOptions>(configuration.GetSection(BackgroundJobOptions.SectionName));
		services.AddSingleton<BackgroundJobQueue>();
		services.AddSingleton<IJobQueue>(provider => provider.GetRequiredService<BackgroundJobQueue>());
		services.AddHostedService<BackgroundJobWorker>();

		// Singleton: AmazonS3Client is thread-safe and expensive to construct — one per process, not per request.
		// Every delete of a retained file goes through the guard, so a shared or foreign bucket loses nothing.
		services.AddSingleton<S3FileStorage>();
		services.AddSingleton<IDatabaseIdentityProvider, PostgresDatabaseIdentityProvider>();
		services.AddSingleton<IStorageOwnership>(provider => new StorageOwnershipGuard(
			provider.GetRequiredService<S3FileStorage>(),
			provider.GetRequiredService<IDatabaseIdentityProvider>(),
			provider.GetRequiredService<IServiceScopeFactory>(),
			provider.GetRequiredService<ILogger<StorageOwnershipGuard>>()));
		services.AddSingleton<IFileStorage>(provider => new OwnershipGuardedStorage(
			provider.GetRequiredService<S3FileStorage>(),
			provider.GetRequiredService<IStorageOwnership>(),
			provider.GetRequiredService<ILogger<OwnershipGuardedStorage>>()));
		services.AddSingleton<IPlayerKeyLock, PlayerKeyLock>();
		services.AddSingleton<IPlayerKeyProvider, StoragePlayerKeyProvider>();

		// Without VoiceRecording:BotToken the service exits at once and reports why; nothing connects to Discord.
		services.Configure<VoiceRecordingSettings>(configuration.GetSection(VoiceRecordingSettings.SectionName));
		services.AddSingleton<VoiceRecordingService>();
		services.AddSingleton<IVoiceRecorder>(provider => provider.GetRequiredService<VoiceRecordingService>());
		services.AddHostedService(provider => provider.GetRequiredService<VoiceRecordingService>());

		return services;
	}

	#endregion
}
