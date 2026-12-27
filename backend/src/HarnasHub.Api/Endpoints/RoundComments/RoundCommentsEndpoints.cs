using HarnasHub.Api.Common;
using HarnasHub.Application.Features.RoundComments.AddRoundComment;
using HarnasHub.Application.Features.RoundComments.DeleteRoundComment;
using HarnasHub.Application.Features.RoundComments.GetRoundComments;
using MediatR;

namespace HarnasHub.Api.Endpoints.RoundComments;

/// <summary>Round comments of a match under /api/round-comments/{matchResultId}.</summary>
public class RoundCommentsEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/round-comments/{matchResultId:guid}")
			.WithTags("RoundComments")
			.RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/", async (Guid matchResultId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetRoundCommentsQuery(matchResultId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/", async (Guid matchResultId, AddRoundCommentRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new AddRoundCommentCommand(matchResultId, request.RoundNumber, request.Text, request.TaggedUserId);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapDelete("/{commentId:guid}", async (Guid matchResultId, Guid commentId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteRoundCommentCommand(matchResultId, commentId), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Request body for POST /api/round-comments/{matchResultId}.</summary>
public record AddRoundCommentRequest(int RoundNumber, string Text, Guid? TaggedUserId);
