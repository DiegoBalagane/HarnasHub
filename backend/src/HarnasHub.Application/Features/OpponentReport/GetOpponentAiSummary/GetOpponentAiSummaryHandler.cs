#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.OpponentReport.Ai;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentAiSummary;

/// <summary>Handles <see cref="GetOpponentAiSummaryQuery"/>; a summary made from other data or another prompt counts as not
/// generated, and without an API key a stored one is not shown.</summary>
public class GetOpponentAiSummaryHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IInsightGenerator generator,
	ILogger<GetOpponentAiSummaryHandler> logger)
	: IRequestHandler<GetOpponentAiSummaryQuery, ErrorOr<OpponentAiSummaryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<OpponentAiSummaryDto>> Handle(GetOpponentAiSummaryQuery request, CancellationToken cancellationToken)
	{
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

		var stored = await OpponentAiSummaryStore.TryLoadAsync(fileStorage, key, cancellationToken);

		return stored?.Fingerprint == OpponentAiSummaryStore.Fingerprint(input, generator.OpponentSummaryVersion)
			? new OpponentAiSummaryDto(OpponentAiSummaryStatus.Ready, stored.GeneratedAtUtc, stored.Points)
			: OpponentAiSummaryDto.Empty(OpponentAiSummaryStatus.NotGenerated);
	}

	#endregion
}
