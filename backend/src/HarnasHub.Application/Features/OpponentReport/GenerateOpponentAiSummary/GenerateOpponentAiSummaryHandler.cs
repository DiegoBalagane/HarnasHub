#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.OpponentReport.Ai;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GenerateOpponentAiSummary;

/// <summary>Handles <see cref="GenerateOpponentAiSummaryCommand"/>: reuses a current summary, else asks the generator, keeps
/// only points backed by the input and stores them. A generator problem is a status, never an error.</summary>
public class GenerateOpponentAiSummaryHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IInsightGenerator generator,
	ILogger<GenerateOpponentAiSummaryHandler> logger)
	: IRequestHandler<GenerateOpponentAiSummaryCommand, ErrorOr<OpponentAiSummaryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<OpponentAiSummaryDto>> Handle(GenerateOpponentAiSummaryCommand request, CancellationToken cancellationToken)
	{
		// Without storage the answer could not be kept, so nothing is bought.
		if (!generator.IsConfigured || !fileStorage.IsConfigured)
		{
			return OpponentAiSummaryDto.Empty(OpponentAiSummaryStatus.NotConfigured);
		}

		var key = OpponentNames.ToKey(request.Name);
		var input = await OpponentAiInputLoader.LoadAsync(dbContext, fileStorage, logger, key, cancellationToken);
		if (input.Metrics.Count == 0)
		{
			return OpponentAiSummaryDto.Empty(OpponentAiSummaryStatus.NotEnoughData);
		}

		var fingerprint = OpponentAiSummaryStore.Fingerprint(input, generator.OpponentSummaryVersion);
		var existing = await OpponentAiSummaryStore.TryLoadAsync(fileStorage, key, cancellationToken);
		if (existing?.Fingerprint == fingerprint)
		{
			return new OpponentAiSummaryDto(OpponentAiSummaryStatus.Ready, existing.GeneratedAtUtc, existing.Points);
		}

		var generated = await generator.SummarizeOpponentAsync(input, cancellationToken);
		if (generated.Status != InsightGeneratorStatus.Generated)
		{
			return OpponentAiSummaryDto.Empty(generated.Status switch
			{
				InsightGeneratorStatus.NotConfigured => OpponentAiSummaryStatus.NotConfigured,
				InsightGeneratorStatus.CostLimitExceeded => OpponentAiSummaryStatus.CostLimitExceeded,
				_ => OpponentAiSummaryStatus.Failed
			});
		}

		var points = AiOpponentSummaryValidator.Validate(input, generated.Points);
		if (points.Count == 0 && generated.Points.Count > 0)
		{
			// Storing it would block another try until the data changes; "nothing to add" (no points at all) is a valid answer.
			logger.LogWarning("Odrzucono wszystkie punkty podsumowania rywala: {Rejected}", generated.Points.Count);
			return OpponentAiSummaryDto.Empty(OpponentAiSummaryStatus.Failed);
		}

		var summary = new StoredOpponentSummary(fingerprint, DateTime.UtcNow, points);
		await OpponentAiSummaryStore.SaveAsync(fileStorage, key, summary, cancellationToken);

		return new OpponentAiSummaryDto(OpponentAiSummaryStatus.Ready, summary.GeneratedAtUtc, summary.Points);
	}

	#endregion
}
