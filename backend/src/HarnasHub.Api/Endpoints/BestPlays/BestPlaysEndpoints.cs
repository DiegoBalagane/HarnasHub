#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.BestPlays.GenerateBestPlays;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.Jobs.StartJob;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.BestPlays;

/// <summary>Best grenades and tactics from demos, under /api/best-plays.</summary>
public class BestPlaysEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps <c>POST /api/best-plays/generate</c> (Coach/Manager), which starts a background job.</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/best-plays").WithTags("BestPlays").RequireAuthorization(AuthorizationPolicies.TeamMember);
		var coachOrManager = "Coach,Manager".Split(',');

		group.MapPost("/generate", async (GenerateBestPlaysRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new GenerateBestPlaysCommand(
				request.MapName, request.Side, request.Source, request.NadeCount, request.TacticCount);
			var result = await sender.Send(new StartJobCommand(command), cancellationToken);
			return result.ToAcceptedJob();
		}).RequireAuthorization(policy => policy.RequireRole(coachOrManager)).RequireRateLimiting(RateLimitPolicies.Demo);
	}

	#endregion
}

/// <summary>Request body for POST /api/best-plays/generate.</summary>
public record GenerateBestPlaysRequest(MapName MapName, MapSide Side, PlaySource Source, int NadeCount, int TacticCount);
