#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;
using HarnasHub.Application.Features.MatchAnalysis.DeleteInsightRating;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.GetInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.RateInsight;
using HarnasHub.Application.Features.MatchAnalysis.ShareCoachNote;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.MatchAnalysis;

/// <summary>Coach feedback on match insights and its anonymised export — Coach/Manager only.</summary>
public class InsightRatingsEndpoints : IEndpoint
{
	#region Public Methods

	/// <summary>Maps the feedback reads and writes.</summary>
	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/results/{matchResultId:guid}/insight-ratings")
			.WithTags("MatchAnalysis")
			.RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapGet("/", async (Guid matchResultId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetInsightRatingsQuery(matchResultId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/{insightCode}", async (Guid matchResultId, string insightCode, RateInsightRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new RateInsightCommand(matchResultId, insightCode, request.Verdict, request.Importance, request.Comment);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/missed", async (Guid matchResultId, AddMissedInsightRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new AddMissedInsightCommand(matchResultId, request.Text, request.Importance), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapDelete("/{ratingId:guid}", async (Guid matchResultId, Guid ratingId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteInsightRatingCommand(matchResultId, ratingId), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapPut("/{ratingId:guid}/sharing", async (Guid matchResultId, Guid ratingId, ShareCoachNoteRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new ShareCoachNoteCommand(matchResultId, ratingId, request.Shared), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		app.MapGet("/api/insight-ratings/export", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new ExportInsightRatingsQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).WithTags("MatchAnalysis").RequireAuthorization(policy => policy.RequireRole("Coach", "Manager")).RequireRateLimiting(RateLimitPolicies.Export);
	}

	#endregion
}

/// <summary>Request body for PUT /api/results/{matchResultId}/insight-ratings/{insightCode}.</summary>
public record RateInsightRequest(InsightVerdict Verdict, int? Importance, string? Comment);

/// <summary>Request body for PUT /api/results/{matchResultId}/insight-ratings/{ratingId}/sharing.</summary>
public record ShareCoachNoteRequest(bool Shared);

/// <summary>Request body for POST /api/results/{matchResultId}/insight-ratings/missed.</summary>
public record AddMissedInsightRequest(string Text, int? Importance);
