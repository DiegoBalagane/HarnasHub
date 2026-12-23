#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GenerateAiInsights;

/// <summary>Handles <see cref="GenerateAiInsightsCommand"/>: reuses a current report, else asks the generator, keeps only
/// findings backed by the input and stores them. A generator problem is a status, never an error.</summary>
public class GenerateAiInsightsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IInsightGenerator generator,
	ILogger<GenerateAiInsightsHandler> logger)
	: IRequestHandler<GenerateAiInsightsCommand, ErrorOr<AiInsightReportDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<AiInsightReportDto>> Handle(GenerateAiInsightsCommand request, CancellationToken cancellationToken)
	{
		if (!generator.IsConfigured)
		{
			return AiInsightReportDto.Empty(AiInsightStatus.NotConfigured);
		}

		var source = await AiReportSource.LoadAsync(
			dbContext, fileStorage, logger, generator.Version, request.MatchResultId, cancellationToken);
		if (source.IsError)
		{
			return source.Errors;
		}

		var (built, fingerprint, names) = source.Value;
		if (built.Input.Players.Count == 0)
		{
			return AiInsightReportDto.Empty(AiInsightStatus.TeamUnknown);
		}

		var existing = await AiInsightStore.TryLoadAsync(fileStorage, request.MatchResultId, cancellationToken);
		if (existing?.Fingerprint == fingerprint)
		{
			return AiReportSource.ToDto(existing, names, built.SteamIds.Values);
		}

		var generated = await generator.GenerateAsync(built.Input, cancellationToken);
		if (generated.Status != InsightGeneratorStatus.Generated)
		{
			return AiInsightReportDto.Empty(generated.Status switch
			{
				InsightGeneratorStatus.NotConfigured => AiInsightStatus.NotConfigured,
				InsightGeneratorStatus.CostLimitExceeded => AiInsightStatus.CostLimitExceeded,
				_ => AiInsightStatus.Failed
			});
		}

		var validated = AiFindingValidator.Validate(built.Input, generated.Findings);
		var metrics = built.Input.Players.ToDictionary(p => p.Player, p => p.Metrics.ToDictionary(m => m.Id));
		var report = new StoredAiReport(
			fingerprint,
			DateTime.UtcNow,
			validated.Rejected,
			validated.Accepted.Select(f => new StoredAiFinding(
				built.SteamIds[f.Player],
				f.Type,
				f.Text,
				f.Metrics.Select(id => new AiEvidenceDto(id, metrics[f.Player][id].Numerator, metrics[f.Player][id].Sample)).ToList(),
				f.Rounds,
				f.Confidence)).ToList());

		await AiInsightStore.SaveAsync(fileStorage, request.MatchResultId, report, cancellationToken);

		return AiReportSource.ToDto(report, names, built.SteamIds.Values);
	}

	#endregion
}
