#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.SteamLink.CompleteSteamLink;
using HarnasHub.Application.Features.SteamLink.StartSteamLink;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Api.Endpoints.SteamLink;

/// <summary>"Connect Steam" endpoints under /api/steam/link. Linking only: none of them signs anyone in.</summary>
public class SteamLinkEndpoints : IEndpoint
{
	#region Private Fields

	private const string InvalidFragment = "error=invalid";

	#endregion

	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/steam/link").WithTags("SteamLink").RequireRateLimiting(RateLimitPolicies.Auth);

		group.MapPost("/start", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new StartSteamLinkCommand(), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(AuthorizationPolicies.TeamMember);

		// Anonymous and read-only: the browser arrives from Steam without the JWT, so it only hands the fields to the app.
		// The target comes from configuration alone — never from the request or its Host header.
		group.MapGet("/callback", (HttpContext http, IOptions<SteamOpenIdSettings> settings) =>
			Results.Redirect($"{settings.Value.FrontendUrl.TrimEnd('/')}/settings/steam#{BuildFragment(http.Request.Query)}"));

		group.MapPost("/complete", async (CompleteSteamLinkRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new CompleteSteamLinkCommand(request.State, request.Parameters), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(AuthorizationPolicies.TeamMember);
	}

	/// <summary>Re-encodes <c>state</c> and the <c>openid.*</c> fields as a URL fragment; repeated or oversized input becomes an error marker.</summary>
	public static string BuildFragment(IQueryCollection query)
	{
		var forwarded = query
			.Where(p => p.Key == "state" || p.Key.StartsWith("openid.", StringComparison.Ordinal))
			.ToList();

		// One more than the fields alone, for the state.
		if (forwarded.Count > CompleteSteamLinkCommandValidator.MaxParameters + 1
			|| forwarded.Any(p => p.Value.Count != 1
				|| p.Key.Length > CompleteSteamLinkCommandValidator.MaxKeyLength
				|| p.Value.ToString().Length > CompleteSteamLinkCommandValidator.MaxValueLength))
		{
			return InvalidFragment;
		}

		return string.Join("&", forwarded.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value.ToString())}"));
	}

	#endregion
}

/// <summary>Request body for POST /api/steam/link/complete.</summary>
public record CompleteSteamLinkRequest(string State, Dictionary<string, string> Parameters);
