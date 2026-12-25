#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Ai;

/// <summary>Builds the model input of one opponent from their demo facts; reads no notes, results notes or file names.</summary>
public static class OpponentAiInputLoader
{
	#region Public Methods

	/// <summary>The input, with an empty metric list when the demos are too few.</summary>
	public static async Task<AiOpponentInput> LoadAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger logger, string opponentKey, CancellationToken cancellationToken)
	{
		var set = await OpponentDemoFactsSource.LoadAsync(dbContext, fileStorage, logger, opponentKey, cancellationToken);
		var included = set.Included.ToList();

		var maps = included
			.Where(i => i.Map is not null)
			.GroupBy(i => i.Map!.Value)
			.Select(g => OpponentTendencyAggregator.Aggregate(g.Key, g.Select(i => i.Facts!).ToList()) is var map
				? new AiOpponentMap(g.Key, map.T, map.Ct)
				: null!)
			.ToList();

		return AiOpponentInputBuilder.Build(maps, EconomyTendencyAggregator.Aggregate(included.Select(i => i.Facts!).ToList()));
	}

	#endregion
}
