#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Jobs.StartJob;
using HarnasHub.Application.Features.RoundModel.ActivateModelVersion;
using HarnasHub.Application.Features.RoundModel.CancelTraining;
using HarnasHub.Application.Features.RoundModel.DeactivateModel;
using HarnasHub.Application.Features.RoundModel.GetModelReadiness;
using HarnasHub.Application.Features.RoundModel.GetModelVersions;
using HarnasHub.Application.Features.RoundModel.GetTrainingDemos;
using HarnasHub.Application.Features.RoundModel.TrainRoundModel;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.Admin;

/// <summary>Manager-only endpoints of the round win model under /api/admin/model.</summary>
public class ModelEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps training data counts, training and model versions; demos are managed under /api/admin/pro-demos.</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/admin/model").WithTags("Model").RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapGet("/demos", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetTrainingDemosQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapGet("/readiness", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetModelReadinessQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/train", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new StartJobCommand(new TrainRoundModelCommand()), cancellationToken);
			return result.ToAcceptedJob();
		}).RequireRateLimiting(RateLimitPolicies.Demo);

		group.MapPost("/train/cancel", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new CancelRoundModelTrainingCommand(), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapGet("/versions", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetModelVersionsQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/versions/{id:guid}/activate", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new ActivateModelVersionCommand(id), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapPost("/versions/deactivate", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeactivateModelCommand(), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}
