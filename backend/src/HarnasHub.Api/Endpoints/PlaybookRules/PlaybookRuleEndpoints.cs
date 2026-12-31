using HarnasHub.Api.Common;
using HarnasHub.Application.Features.PlaybookRules.GetPlaybookRules;
using HarnasHub.Application.Features.PlaybookRules.SetPlaybookRule;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Api.Endpoints.PlaybookRules;

/// <summary>Team rule endpoints under /api/playbook-rules.</summary>
public class PlaybookRuleEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/playbook-rules").WithTags("PlaybookRules").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/", async (MapName? mapName, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetPlaybookRulesQuery(mapName), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/", async (SetPlaybookRuleRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetPlaybookRuleCommand(request.MapName, request.Topic, request.Text), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));
	}

	#endregion
}

/// <summary>Request body for PUT /api/playbook-rules; a null <paramref name="MapName"/> is every map, an empty
/// <paramref name="Text"/> removes the rule.</summary>
public record SetPlaybookRuleRequest(MapName? MapName, PlaybookRuleTopic Topic, string? Text);
