#region Usings

using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

#endregion

namespace HarnasHub.Api.Common;

/// <summary>Registers the request rate limits: one global window, stricter windows for expensive endpoints and a
/// concurrency cap on the endpoints that parse a demo inside the request.</summary>
public static class RateLimitingExtensions
{
	#region Private Fields

	private const int GlobalPerMinute = 600;
	private const int AuthPerMinute = 30;
	private const int DemoPerWindow = 30;
	private const int AiPerWindow = 10;
	private const int FaceitPerWindow = 10;
	private const int ExportPerWindow = 10;
	private const int ConcurrentDemoUploads = 2;
	private static readonly TimeSpan ExpensiveWindow = TimeSpan.FromMinutes(10);

	#endregion

	#region Public Methods

	/// <summary>Adds the rate limiter with every policy of <see cref="RateLimitPolicies"/>.</summary>
	public static IServiceCollection AddApiRateLimiting(this IServiceCollection services) =>
		services.AddRateLimiter(options =>
		{
			options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
			options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
				context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
				_ => new FixedWindowRateLimiterOptions { PermitLimit = AuthPerMinute, Window = TimeSpan.FromMinutes(1) }));
			options.AddExpensivePolicy(RateLimitPolicies.Demo, DemoPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.Ai, AiPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.Faceit, FaceitPerWindow);
			options.AddExpensivePolicy(RateLimitPolicies.Export, ExportPerWindow);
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
