#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.BestPlays.GenerateBestPlays;
using HarnasHub.Application.Features.BestPlays.GetProRoundReplay;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.Jobs.StartJob;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.BestPlays;

/// <summary>Best grenades and tactics from pro demos, under /api/best-plays.</summary>
public class BestPlaysEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps <c>POST /api/best-plays/generate</c>, which starts a background job, and the replay of a shown round
	/// (both Coach/Manager).</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/best-plays").WithTags("BestPlays").RequireAuthorization(AuthorizationPolicies.TeamMember);
		var coachOrManager = "Coach,Manager".Split(',');

		group.MapPost("/generate", async (GenerateBestPlaysRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new GenerateBestPlaysCommand(
				request.MapName, request.Side, request.NadeCount, request.TacticCount, request.RoundKind);
			var result = await sender.Send(new StartJobCommand(command), cancellationToken);
			return result.ToAcceptedJob();
		}).RequireAuthorization(policy => policy.RequireRole(coachOrManager)).RequireRateLimiting(RateLimitPolicies.Demo);

		group.MapGet("/demos/{demoId:guid}/rounds/{roundNumber:int}/replay", async (
			Guid demoId, int roundNumber, MapSide side, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetProRoundReplayQuery(demoId, roundNumber, side), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole(coachOrManager));
	}

	#endregion
}

/// <summary>Request body for POST /api/best-plays/generate.</summary>
public record GenerateBestPlaysRequest(
	MapName MapName, MapSide Side, int NadeCount, int TacticCount, RoundKind RoundKind = RoundKind.Any);
