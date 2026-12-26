using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Admin.ClaimStorage;
using HarnasHub.Application.Features.Admin.GetAdminStatus;
using HarnasHub.Application.Features.Admin.SendDiscordTest;
using HarnasHub.Application.Features.Stats.RecalculateDemoStats;
using MediatR;

namespace HarnasHub.Api.Endpoints.Admin;

/// <summary>Manager-only administration endpoints under /api/admin.</summary>
public class AdminEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapGet("/status", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetAdminStatusQuery(), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		// A preview unless apply=true is sent; nothing recalculates on its own.
		group.MapPost("/stats/recalculate", async (ISender sender, CancellationToken cancellationToken, bool apply = false) =>
		{
			var result = await sender.Send(new RecalculateDemoStatsCommand(apply), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		// Declares the bucket this environment's own, which lets the hourly cleanup delete from it again.
		group.MapPost("/storage/claim", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new ClaimStorageCommand(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/discord/test", async (SendDiscordTestCommand command, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(command, cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}
