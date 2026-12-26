#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>A quick count of the training data, used to block training that has no chance: a game stored more than once
/// counts once. The training itself counts the usable rounds exactly.</summary>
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

	/// <summary>Counts uploaded demos and our match timelines. A game that is in both counts as ours, as in training.</summary>
	public static async Task<TrainingDataSummary> LoadAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.Select(d => new { d.GameSignature, d.RoundsCount })
			.ToListAsync(cancellationToken);
		var own = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => a.ParserVersion >= FirstParserVersionWithPositions
				&& dbContext.MatchResults.Any(r => r.Id == a.MatchResultId))
			.Select(a => new { a.Id, a.ObjectKey, a.CreatedAtUtc, a.RoundsCount })
			.ToListAsync(cancellationToken);

		var seen = new HashSet<string>(StringComparer.Ordinal);
		var (ownCount, demoCount, rounds) = (0, 0, 0);
		foreach (var match in own)
		{
			var signature = fileStorage.IsConfigured
				? await OwnMatchSignatures.GetAsync(fileStorage, match.Id, match.ObjectKey, match.CreatedAtUtc, cancellationToken)
				: null;
			// An unreadable file cannot be compared, so it counts on its own.
			if (seen.Add(signature ?? match.Id.ToString()))
			{
				ownCount++;
				rounds += match.RoundsCount;
			}
		}

		foreach (var demo in demos.Where(d => seen.Add(d.GameSignature)))
		{
			demoCount++;
			rounds += demo.RoundsCount;
		}

		return new TrainingDataSummary(demoCount, ownCount, rounds);
	}

	#endregion
}
