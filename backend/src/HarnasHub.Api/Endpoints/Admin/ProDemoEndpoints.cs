#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Jobs.StartJob;
using HarnasHub.Application.Features.ProBenchmarks.DeleteProRoles;
using HarnasHub.Application.Features.ProBenchmarks.DismissProDemoJob;
using HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;
using HarnasHub.Application.Features.ProBenchmarks.GetProDemos;
using HarnasHub.Application.Features.ProBenchmarks.SetProRoles;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Application.Features.RoundModel.DeleteTrainingDemo;
using HarnasHub.Application.Features.RoundModel.UpdateTrainingDemo;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.Admin;

/// <summary>Manager-only endpoints of the pro demos and their reference values under /api/admin/pro-demos.</summary>
public class ProDemoEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps pro demos, reference values and player roles.</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/admin/pro-demos").WithTags("ProDemos").RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetProDemosQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		// The file itself is uploaded via POST /api/results/analyze-demo/presign first; only its object key comes here.
		group.MapPost("/", async (AnalyzeTrainingDemoCommand command, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new StartJobCommand(command), cancellationToken);
			return result.ToAcceptedJob();
		}).RequireRateLimiting(RateLimitPolicies.Demo);

		group.MapPut("/{id:guid}", async (Guid id, UpdateTrainingDemoRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateTrainingDemoCommand(id, request.PlayedAtUtc, request.Source), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteTrainingDemoCommand(id), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapDelete("/failed/{jobId:guid}", async (Guid jobId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DismissProDemoJobCommand(jobId), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapGet("/benchmarks", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetProBenchmarksQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/roles", async (SetProRolesCommand command, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapDelete("/roles", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteProRolesCommand(), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Request body for PUT /api/admin/pro-demos/{id}.</summary>
public record UpdateTrainingDemoRequest(DateTime PlayedAtUtc, string Source);
