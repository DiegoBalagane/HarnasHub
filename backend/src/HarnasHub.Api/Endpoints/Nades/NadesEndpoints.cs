using HarnasHub.Application.Common.Querying;
using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Nades.AddNade;
using HarnasHub.Application.Features.Nades.DeleteNade;
using HarnasHub.Application.Features.Nades.GetNades;
using HarnasHub.Application.Features.Nades.UpdateNade;
using HarnasHub.Application.Features.Nades.UpdateNadePosition;
using HarnasHub.Core.Enums;
using HarnasHub.Application.Features.Nades.GetNadeSkills;
using HarnasHub.Application.Features.Nades.SetNadeSkill;
using MediatR;

namespace HarnasHub.Api.Endpoints.Nades;

/// <summary>Per-map nade lineup library endpoints under /api/nades.</summary>
public class NadesEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/nades").WithTags("Nades").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/", async (
			MapName? mapName,
			GrenadeType? type,
			int? limit,
			int? offset,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetNadesQuery(mapName, type, limit, offset), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).WithListLimit(ListLimits.Nades);

		group.MapPost("/", async (AddNadeRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new AddNadeCommand(
				request.MapName, request.Type, request.Title, request.Description, request.YoutubeUrl, request.Side,
				request.LandingX, request.LandingY, request.ThrowX, request.ThrowY);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPatch("/{nadeId:guid}", async (
			Guid nadeId,
			UpdateNadeRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var command = new UpdateNadeCommand(
				nadeId, request.Type, request.Title, request.Side, request.Description, request.YoutubeUrl);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapGet("/skills", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetNadeSkillsQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/{nadeId:guid}/skill", async (
			Guid nadeId,
			SetNadeSkillRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetNadeSkillCommand(nadeId, request.Level), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapDelete("/{nadeId:guid}", async (Guid nadeId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteNadeCommand(nadeId), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapPatch("/{nadeId:guid}/position", async (
			Guid nadeId,
			UpdateNadePositionRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateNadePositionCommand(
				nadeId, request.X, request.Y, request.ThrowX, request.ThrowY), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Request body for POST /api/nades.</summary>
public record AddNadeRequest(
	MapName MapName,
	GrenadeType Type,
	string? Title,
	string? Description,
	string? YoutubeUrl,
	MapSide? Side,
	float? LandingX = null,
	float? LandingY = null,
	float? ThrowX = null,
	float? ThrowY = null);

/// <summary>Request body for PATCH /api/nades/{nadeId}: every editable field.</summary>
public record UpdateNadeRequest(GrenadeType Type, string? Title, MapSide? Side, string? Description, string? YoutubeUrl);

/// <summary>Request body for PATCH /api/nades/{nadeId}/position: X/Y is the landing spot (both null clears the pin and the
/// throw spot), ThrowX/ThrowY the throw spot (both omitted keeps it).</summary>
public record UpdateNadePositionRequest(float? X, float? Y, float? ThrowX = null, float? ThrowY = null);

/// <summary>Request body for PUT /api/nades/{nadeId}/skill; a null level withdraws the statement.</summary>
public record SetNadeSkillRequest(HarnasHub.Core.Enums.NadeSkillLevel? Level);
