#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.RateInsight;

/// <summary>Handles <see cref="RateInsightCommand"/>. The snapshot of the rated insight is rebuilt from the stored timeline,
/// never taken from the client.</summary>
public class RateInsightHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	ICurrentUserService currentUser,
	ILogger<RateInsightHandler> logger)
	: IRequestHandler<RateInsightCommand, ErrorOr<InsightRatingDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<InsightRatingDto>> Handle(RateInsightCommand request, CancellationToken cancellationToken)
	{
		var found = await FindRuleInsightAsync(request, cancellationToken);
		if (found.IsError)
		{
			return found.Errors;
		}

		var insight = found.Value;

		var now = DateTime.UtcNow;
		var rating = await dbContext.MatchInsightRatings.FirstOrDefaultAsync(
			r => r.MatchResultId == request.MatchResultId && r.RatedByUserId == currentUser.UserId && r.InsightCode == request.InsightCode,
			cancellationToken);
		if (rating is null)
		{
			rating = new MatchInsightRating
			{
				Id = Guid.NewGuid(),
				MatchResultId = request.MatchResultId,
				InsightCode = request.InsightCode,
				RatedByUserId = currentUser.UserId,
				CreatedAtUtc = now
			};
			dbContext.MatchInsightRatings.Add(rating);
		}

		rating.Verdict = request.Verdict;
		rating.Importance = request.Importance;
		rating.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
		rating.RulesVersion = insight.RulesVersion;
		rating.InsightTone = insight.Tone;
		rating.InsightTitle = insight.Title;
		rating.InsightDetail = insight.Detail;
		rating.InsightSampleSize = insight.SampleSize;
		rating.UpdatedAtUtc = now;

		await dbContext.SaveChangesAsync(cancellationToken);
		return InsightRatingDto.From(rating, currentUser.UserId);
	}

	#endregion

	#region Private Methods

	private async Task<ErrorOr<RatedInsight>> FindRuleInsightAsync(RateInsightCommand request, CancellationToken cancellationToken)
	{
		var match = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, request.MatchResultId, cancellationToken);
		if (match.IsError)
		{
			return match.Errors;
		}

		// The summary ranks all insights, so one beyond the overview's cap can be rated too.
		var pro = await MatchProReference.LoadAsync(dbContext, match.Value, cancellationToken);
		var insight = MatchInsightRules.BuildAll(match.Value, pro)
			.FirstOrDefault(i => i.Code == request.InsightCode && i.Code != MatchInsightRules.TeamUnknownCode);
		if (insight is null)
		{
			return MatchAnalysisErrors.InsightNotFound;
		}

		return new RatedInsight(MatchInsightRules.Version, insight.Tone.ToString(), insight.Title, insight.Detail, insight.SampleSize);
	}

	#endregion

	#region Private Types

	private sealed record RatedInsight(int RulesVersion, string Tone, string Title, string Detail, int SampleSize);

	#endregion
}
