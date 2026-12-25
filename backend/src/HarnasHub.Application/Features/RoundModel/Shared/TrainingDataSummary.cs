#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>A quick count of the training data from the database alone, used to block training that has no chance. The
/// training itself counts the usable rounds exactly.</summary>
public record TrainingDataSummary(int DemoCount, int OwnMatchCount, int RoundCount)
{
	#region Public Fields

	/// <summary>Older timelines carry no positions, so none of their rounds are usable.</summary>
	public const int FirstParserVersionWithPositions = 4;

	#endregion

	#region Public Properties

	/// <summary>Demos and our matches together.</summary>
	public int MatchCount => DemoCount + OwnMatchCount;

	/// <summary>Whether both minimums are met.</summary>
	public bool IsEnough =>
		MatchCount >= RoundModelThresholds.MinimumMatches && RoundCount >= RoundModelThresholds.MinimumRounds;

	#endregion

	#region Public Methods

	/// <summary>Counts uploaded demos and our match timelines.</summary>
	public static async Task<TrainingDataSummary> LoadAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken)
	{
		var demoRounds = await dbContext.TrainingDemos.AsNoTracking().Select(d => d.RoundsCount).ToListAsync(cancellationToken);
		var ownRounds = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => a.ParserVersion >= FirstParserVersionWithPositions
				&& dbContext.MatchResults.Any(r => r.Id == a.MatchResultId))
			.Select(a => a.RoundsCount)
			.ToListAsync(cancellationToken);

		return new TrainingDataSummary(demoRounds.Count, ownRounds.Count, demoRounds.Sum() + ownRounds.Sum());
	}

	#endregion
}
