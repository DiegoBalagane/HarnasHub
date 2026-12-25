#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetAiInsights;

/// <summary>Handles <see cref="GetAiInsightsQuery"/>; a report made from other data (demo replaced, players excluded,
/// model or prompt changed) counts as not generated, and without an API key a stored report is not shown.</summary>
public class GetAiInsightsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IInsightGenerator generator,
	ILogger<GetAiInsightsHandler> logger)
	: IRequestHandler<GetAiInsightsQuery, ErrorOr<AiInsightReportDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<AiInsightReportDto>> Handle(GetAiInsightsQuery request, CancellationToken cancellationToken)
	{
		var source = await AiReportSource.LoadAsync(
			dbContext, fileStorage, logger, generator.Version, request.MatchResultId, cancellationToken);
		if (source.IsError)
		{
			return source.Errors;
		}

		// Without a key the report stays in storage and comes back once the key does.
		var stored = generator.IsConfigured
			? await AiInsightStore.TryLoadAsync(fileStorage, request.MatchResultId, cancellationToken)
			: null;

		var players = source.Value.Built.SteamIds.Values;
		if (stored?.Fingerprint == source.Value.Fingerprint)
		{
			return AiReportSource.ToDto(stored, source.Value.Names, players);
		}

		// The players are listed without a report too: their trends come from our own metrics, not from the model.
		var status = generator.IsConfigured ? AiInsightStatus.NotGenerated : AiInsightStatus.NotConfigured;
		return AiInsightReportDto.Empty(status) with { Players = AiReportSource.ToPlayers(source.Value.Names, players) };
	}

	#endregion
}
