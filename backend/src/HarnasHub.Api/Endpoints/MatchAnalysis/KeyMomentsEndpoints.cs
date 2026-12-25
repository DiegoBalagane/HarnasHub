#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.MatchAnalysis.ApproveKeyMoments;
using HarnasHub.Application.Features.MatchAnalysis.GetKeyMoments;
using HarnasHub.Application.Features.MatchAnalysis.RevokeKeyMoments;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.MatchAnalysis;

/// <summary>Key moments of a match and their approval under /api/results/{matchResultId}/key-moments.</summary>
public class KeyMomentsEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps the read (team members; the handler limits what a player sees) and the approval (Coach/Manager).</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/results/{matchResultId:guid}/key-moments")
			.WithTags("MatchAnalysis")
			.RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("", async (Guid matchResultId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetKeyMomentsQuery(matchResultId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/approval", async (Guid matchResultId, ApproveKeyMomentsRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new ApproveKeyMomentsCommand(matchResultId, request.Fingerprint, request.MomentIds);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapDelete("/approval", async (Guid matchResultId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new RevokeKeyMomentsCommand(matchResultId), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));
	}

	#endregion
}

/// <summary>Request body for PUT /api/results/{matchResultId}/key-moments/approval.</summary>
public record ApproveKeyMomentsRequest(string Fingerprint, IReadOnlyList<string> MomentIds);
