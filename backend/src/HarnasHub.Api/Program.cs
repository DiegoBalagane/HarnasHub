using System.IO.Compression;
using System.Text;
using System.Text.Json.Serialization;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints;
using HarnasHub.Api.Hubs;
using HarnasHub.Application;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure;
using HarnasHub.Infrastructure.Database;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddSignalR();
builder.Services.AddSingleton<LiveConnections>();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
	?? throw new InvalidOperationException("Sekcja konfiguracji 'Jwt' jest wymagana.");

// A missing/empty secret would silently sign every token with an empty key — every restart
// would then invalidate all sessions, and anyone could forge a token. Fail loudly instead.
if (string.IsNullOrWhiteSpace(jwtSettings.Secret))
{
	throw new InvalidOperationException(
		"Konfiguracja 'Jwt:Secret' jest pusta. Ustaw stałą wartość zmiennej środowiskowej Jwt__Secret " +
		"(ta sama wartość na każdym środowisku/restarcie, inaczej wszystkie sesje wygasają przy każdym deployu).");
}

// An empty return address is allowed (linking stays off); a malformed one stops the start.
(builder.Configuration.GetSection(SteamOpenIdSettings.SectionName).Get<SteamOpenIdSettings>() ?? new SteamOpenIdSettings())
	.Validate(allowHttp: builder.Environment.IsDevelopment());

builder.Services
	.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			ValidIssuer = jwtSettings.Issuer,
			ValidAudience = jwtSettings.Audience,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret))
		};

		// The browser app authenticates with the session cookie. The hub query string is still accepted for tabs that hold
		// a token from before the cookie existed.
		var cookieOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
		options.Events = new JwtBearerEvents
		{
			OnTokenValidated = CurrentAccountValidation.ValidateAsync,
			OnMessageReceived = context =>
			{
				var accessToken = context.Request.Query["access_token"];

				if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
				{
					context.Token = accessToken;
				}

				SessionCookie.ReadInto(context, cookieOrigins);

				return Task.CompletedTask;
			}
		};
	});

// Guests (freshly signed-in accounts awaiting a Manager's decision) are authenticated but must not reach any team data.
builder.Services.AddAuthorization(options =>
	options.AddPolicy(AuthorizationPolicies.TeamMember, policy => policy.RequireRole("Player", "Coach", "Manager")));

builder.Services.AddCors(options =>
{
	options.AddPolicy("Frontend", policy =>
	{
		var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
		policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()
			.WithExposedHeaders(ListLimitExtensions.HeaderName);
	});
});

// The app sits behind a platform proxy (Railway): trust its X-Forwarded-* headers so rate limiting
// partitions by the real client IP and HTTPS redirection sees the original scheme.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
	options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
	options.KnownIPNetworks.Clear();
	options.KnownProxies.Clear();
});

// Rate limits: global per caller, stricter per expensive endpoint.
builder.Services.AddApiRateLimiting();

// Endpoints that take a demo raise this per request.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 10 * 1024 * 1024);

builder.Services.AddResponseCompression(options =>
{
	options.EnableForHttps = true;
	options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/manifest+json", "image/svg+xml", "application/problem+json"]);
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

builder.Services.ConfigureHttpJsonOptions(options =>
	options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// A short lifetime is valid, but the team reads it as being thrown out: say so where the deploy logs show it.
const int oneDayInMinutes = 24 * 60;
if (jwtSettings.ExpiryMinutes < oneDayInMinutes)
{
	app.Logger.LogWarning(
		"Jwt:ExpiryMinutes = {ExpiryMinutes} (mniej niż {MinimumMinutes}): sesje będą często wygasać. Zalecane: 43200.",
		jwtSettings.ExpiryMinutes, oneDayInMinutes);
}

StartupWarnings.CheckRequiredGuild(app.Logger, app.Configuration, app.Environment);

// Applies pending migrations on boot so a fresh deploy never needs a manual "dotnet ef database update" step.
using (var scope = app.Services.CreateScope())
{
	var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
	await dbContext.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
	app.UseHsts();
}

app.UseHttpsRedirection();

// Responses carrying tokens or team secrets stay uncompressed, so their size leaks nothing about them (BREACH).
app.UseWhen(
	context => !context.Request.Path.StartsWithSegments("/api/auth") && !context.Request.Path.StartsWithSegments("/api/team-info"),
	branch => branch.UseResponseCompression());

// The CSP lists the only origins the SPA uses: YouTube embeds, Discord avatars and the object store (presigned
// uploads and board backgrounds). A new external resource has to be added here or the browser blocks it.
var s3Endpoint = builder.Configuration["S3:Endpoint"];
var s3Origin = Uri.TryCreate(s3Endpoint, UriKind.Absolute, out var s3Uri) ? s3Uri.GetLeftPart(UriPartial.Authority) : null;
var contentSecurityPolicy = string.Join("; ",
	"default-src 'self'",
	"script-src 'self'",
	"style-src 'self' 'unsafe-inline'",
	$"img-src 'self' data: blob: https://cdn.discordapp.com https://img.youtube.com {s3Origin}".TrimEnd(),
	"font-src 'self' data:",
	$"connect-src 'self' {s3Origin}".TrimEnd(),
	"frame-src https://www.youtube-nocookie.com https://www.youtube.com",
	"worker-src 'self'",
	"manifest-src 'self'",
	"object-src 'none'",
	"base-uri 'self'",
	"form-action 'self'",
	"frame-ancestors 'none'");

// Baseline hardening headers.
app.Use(async (context, next) =>
{
	var headers = context.Response.Headers;
	headers["Content-Security-Policy"] = contentSecurityPolicy;
	headers["X-Content-Type-Options"] = "nosniff";
	headers["X-Frame-Options"] = "DENY";
	headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
	headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";

	await next();
});

app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// Some client-side proxies (VPN extensions, corporate caches) will otherwise cache API
// GET responses (e.g. the Discord OAuth redirect) and keep serving a stale one forever.
app.Use(async (context, next) =>
{
	if (context.Request.Path.StartsWithSegments("/api"))
	{
		context.Response.Headers.CacheControl = "no-store";
	}

	await next();
});

app.MapAllEndpoints();
app.MapHub<TeamHub>("/hubs/team");

// Serves the built React app (see docs/DEPLOYMENT.md) so the whole product is a single deployable unit.
// A local `dotnet run` with no wwwroot/ built yet just serves nothing here — API/hub routes are unaffected.
//
// The shell files (index.html, the service worker, its manifest) must never sit in a browser/CDN cache:
// the service worker only discovers a new deploy by re-fetching sw.js and byte-comparing it, and a plain
// F5 only picks up a new build if index.html itself is revalidated — a cached copy of either one is
// exactly how someone can sit on a stale build for hours and see it "fixed" only by Ctrl+Shift+R. Content-
// hashed files under /assets/ are the opposite case: their filename changes whenever their content does,
// so they're safe to cache forever. Everything else (icons, map radars) isn't hashed but rarely changes,
// so a short cache still avoids most repeat requests without risking a long-lived stale copy.
var staticFileOptions = new StaticFileOptions
{
	OnPrepareResponse = context =>
	{
		var path = context.File.Name;
		var isShellFile = path is "index.html" or "sw.js" or "registerSW.js" or "manifest.webmanifest";
		var isHashedAsset = context.Context.Request.Path.StartsWithSegments("/assets");

		context.Context.Response.Headers.CacheControl = isShellFile
			? "no-cache"
			: isHashedAsset
				? "public,max-age=31536000,immutable"
				: "public,max-age=3600";
	},
};

app.UseDefaultFiles();
app.UseStaticFiles(staticFileOptions);
app.MapFallbackToFile("index.html", staticFileOptions);

app.Run();

/// <summary>Entry point class, exposed for WebApplicationFactory-based integration tests.</summary>
public partial class Program;
