#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>One of our matches with a demo; <paramref name="Info"/> is null when the file was not or could not be read.</summary>
public record OwnMatchData(OwnMatchInfo? Info, IReadOnlyList<long> OurTeamSteamIds, int OurScore, int OpponentScore);

/// <summary>A count of the usable training data, the same the training itself works on: a game stored more than once
/// counts once, and a match without a single usable round does not count.</summary>
public record TrainingDataSummary(int DemoCount, int OwnMatchCount, int RoundCount)
{
	#region Public Fields

	/// <summary>Older timelines carry no positions, so none of their rounds are usable.</summary>
	public const int FirstParserVersionWithPositions = 4;

	/// <summary>Why a match of ours is left out: no position samples.</summary>
	public const string NoPositions = "bez pozycji graczy (wgraj demkę ponownie)";

	/// <summary>Why a match of ours is left out: no full 5v5 round.</summary>
	public const string NoFullRounds = "brak pełnych rund 5 na 5";

	/// <summary>Why a match of ours is left out: the stored file cannot be read.</summary>
	public const string Unreadable = "plik nieczytelny";

	#endregion

	#region Public Properties

	/// <summary>Demos and our matches together.</summary>
	public int MatchCount => DemoCount + OwnMatchCount;

	/// <summary>Different series (groups of the same ten players) among the counted matches.</summary>
	public int SeriesCount { get; init; }

	/// <summary>Counted matches stored after the moment passed to <see cref="LoadAsync"/>.</summary>
	public int AddedSince { get; init; }

	/// <summary>Why each left out match of ours is left out, one entry per match.</summary>
	public IReadOnlyList<string> Unusable { get; init; } = [];

	/// <summary>Every match of ours with a demo, usable or not.</summary>
	public IReadOnlyList<OwnMatchData> Own { get; init; } = [];

	/// <summary>Whether both minimums are met.</summary>
	public bool IsEnough =>
		MatchCount >= RoundModelThresholds.MinimumMatches && RoundCount >= RoundModelThresholds.MinimumRounds;

	#endregion

	#region Public Methods

	/// <summary>Counts uploaded demos and our match timelines. A game that is in both counts as ours, as in training.</summary>
	public static async Task<TrainingDataSummary> LoadAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, CancellationToken cancellationToken, DateTime? since = null)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.Select(d => new { d.GameSignature, d.SeriesKey, d.RoundsCount, d.CreatedAtUtc })
			.ToListAsync(cancellationToken);
		var own = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Join(dbContext.MatchResults.AsNoTracking(), a => a.MatchResultId, r => r.Id,
				(a, r) => new
				{
					a.Id,
					a.ObjectKey,
					a.CreatedAtUtc,
					a.ParserVersion,
					a.ExcludedSteamIds,
					a.OurTeamSteamIds,
					r.OurScore,
					r.OpponentScore
				})
			.ToListAsync(cancellationToken);

		var seen = new HashSet<string>(StringComparer.Ordinal);
		var series = new HashSet<string>(StringComparer.Ordinal);
		var unusable = new List<string>();
		var matches = new List<OwnMatchData>();
		var (ownCount, demoCount, rounds, added) = (0, 0, 0, 0);
		foreach (var match in own)
		{
			var readable = fileStorage.IsConfigured && match.ParserVersion >= FirstParserVersionWithPositions;
			var info = readable
				? await OwnMatchSignatures.GetAsync(
					fileStorage, match.Id, match.ObjectKey, match.CreatedAtUtc, match.ExcludedSteamIds, cancellationToken)
				: null;
			matches.Add(new OwnMatchData(info, match.OurTeamSteamIds, match.OurScore, match.OpponentScore));

			if (match.ParserVersion < FirstParserVersionWithPositions || info is { HasPositions: false })
			{
				unusable.Add(NoPositions);
			}
			else if (info is null)
			{
				unusable.Add(Unreadable);
			}
			else if (info.UsableRounds.Count == 0)
			{
				unusable.Add(NoFullRounds);
			}
			else if (seen.Add(info.Signature))
			{
				ownCount++;
				rounds += info.UsableRounds.Count;
				series.Add(info.SeriesKey);
				added += match.CreatedAtUtc > since ? 1 : 0;
			}
		}

		foreach (var demo in demos.Where(d => d.RoundsCount > 0 && seen.Add(d.GameSignature)))
		{
			demoCount++;
			rounds += demo.RoundsCount;
			series.Add(demo.SeriesKey);
			added += demo.CreatedAtUtc > since ? 1 : 0;
		}

		return new TrainingDataSummary(demoCount, ownCount, rounds)
		{
			SeriesCount = series.Count,
			AddedSince = added,
			Unusable = unusable,
			Own = matches
		};
	}

	#endregion
}
