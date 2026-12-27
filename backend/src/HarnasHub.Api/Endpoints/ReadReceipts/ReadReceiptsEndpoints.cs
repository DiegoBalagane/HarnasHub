using HarnasHub.Api.Common;
using HarnasHub.Application.Features.ReadReceipts.AcknowledgeRead;
using HarnasHub.Application.Features.ReadReceipts.GetReadReceipts;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Api.Endpoints.ReadReceipts;

/// <summary>"I have read it" confirmations under /api/read-receipts/{kind}/{targetId}.</summary>
public class ReadReceiptsEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/read-receipts").WithTags("ReadReceipts").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/{kind}/{targetId:guid}", async (ReadReceiptKind kind, Guid targetId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetReadReceiptsQuery(kind, targetId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/{kind}/{targetId:guid}", async (ReadReceiptKind kind, Guid targetId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new AcknowledgeReadCommand(kind, targetId), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}
