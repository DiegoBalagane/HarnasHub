#region Usings

using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using HarnasHub.Core.Options;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Api.Common;

/// <summary>Registers the request rate limits: one global window, stricter windows for expensive endpoints and a
/// concurrency cap on the endpoints that parse a demo inside the request.</summary>
public static class RateLimitingExtensions
{
	#region Private Fields

	private const int GlobalPerMinute = 600;
	private const int AuthPerMinute = 30;
	private const int SignInPerMinute = 60;
	private const int SessionRefreshPerMinute = 30;
	private const int DemoPerWindow = 60;
	private const int FaceitPerWindow = 10;
	private const int FaceitLookupPerWindow = 30;
	private const int ExportPerWindow = 10;
	private const int NadeVideoPerWindow = 30;
	private const int ConcurrentDemoUploads = 2;
	private static readonly TimeSpan ExpensiveWindow = TimeSpan.FromMinutes(10);

	#endregion

	#region Public Methods

	/// <summary>Adds the rate limiter with every policy of <see cref="RateLimitPolicies"/>.</summary>
	public static IServiceCollection AddApiRateLimiting(this IServiceCollection services) =>
		services.AddRateLimiter(options =>
		{
			options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
			options.OnRejected = WriteRejectionAsync;
			options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
				context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
				_ => new FixedWindowRateLimiterOptions { PermitLimit = AuthPerMinute, Window = TimeSpan.FromMinutes(1) }));
			options.AddPolicy(RateLimitPolicies.SignIn, context => RateLimitPartition.GetFixedWindowLimiter(
				context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
				_ => new FixedWindowRateLimiterOptions { PermitLimit = SignInPerMinute, Window = TimeSpan.FromMinutes(1) }));
			options.AddPolicy(RateLimitPolicies.SessionRefresh, context => RateLimitPartition.GetFixedWindowLimiter(
				Caller(context),
				_ => new FixedWindowRateLimiterOptions { PermitLimit = SessionRefreshPerMinute, Window = TimeSpan.FromMinutes(1) }));
			options.AddExpensivePolicy(RateLimitPolicies.Demo, DemoPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.Faceit, FaceitPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.FaceitLookup, FaceitLookupPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.Export, ExportPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.NadeVideo, NadeVideoPerWindow);
			options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
				PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(
					Caller(context),
					_ => new FixedWindowRateLimiterOptions { PermitLimit = GlobalPerMinute, Window = TimeSpan.FromMinutes(1) })),
				PartitionedRateLimiter.Create<HttpContext, string>(context => ParsesDemoInRequest(context.Request.Path)
					? RateLimitPartition.GetConcurrencyLimiter(
						"demo-upload",
						_ => new ConcurrencyLimiterOptions { PermitLimit = ConcurrentDemoUploads, QueueLimit = 0 })
					: RateLimitPartition.GetNoLimiter("unlimited")));
		});

	#endregion

	#region Private Methods

	/// <summary>
	/// Answers a rejected request with a readable problem body and, when the window is known, Retry-After. Discord
	/// sign-in and the return from Steam are page navigations, so they are sent back into the app instead.
	/// </summary>
	private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
	{
		var response = context.HttpContext.Response;
		if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
		{
			response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
		}

		if (context.HttpContext.Request.Path.StartsWithSegments("/api/auth/discord"))
		{
			var settings = context.HttpContext.RequestServices.GetRequiredService<IOptions<DiscordOAuthSettings>>().Value;
			response.Redirect($"{settings.FrontendCallbackUrl}/login?error=too_many");
			return;
		}

		if (context.HttpContext.Request.Path.StartsWithSegments(SteamOpenIdSettings.CallbackPath))
		{
			var settings = context.HttpContext.RequestServices.GetRequiredService<IOptions<SteamOpenIdSettings>>().Value;
			response.Redirect($"{settings.FrontendUrl.TrimEnd('/')}/settings/steam#error=too_many");
			return;
		}

		await Results.Problem(
				statusCode: StatusCodes.Status429TooManyRequests,
				title: "Too Many Requests",
				detail: "Zbyt wiele żądań — odczekaj chwilę i spróbuj ponownie.")
			.ExecuteAsync(context.HttpContext);
	}

	private static void AddExpensivePolicy(this RateLimiterOptions options, string name, int permitLimit) =>
		options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(
			Caller(context),
			_ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = ExpensiveWindow }));

	private static string Caller(HttpContext context) =>
		context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value is { Length: > 0 } userId
			? $"user:{userId}"
			: $"ip:{context.Connection.RemoteIpAddress}";

	private static bool ParsesDemoInRequest(PathString path) =>
		path.Equals("/api/results/analyze-demo", StringComparison.OrdinalIgnoreCase)
		|| path.Equals("/api/stats/import-demo", StringComparison.OrdinalIgnoreCase);

	#endregion
}
