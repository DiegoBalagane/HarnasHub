#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>The pro values of one match. Everything that runs the match rules loads them here, so the overview, the
/// summary, the Discord digest and the rating see the same insights.</summary>
public static class MatchProReference
{
	#region Public Methods

	/// <summary>The values for the map the match's demo was played on.</summary>
	public static Task<ProReference> LoadAsync(
		IApplicationDbContext dbContext, LoadedMatchTimeline match, CancellationToken cancellationToken) =>
		TeamBenchmarkStore.LoadAsync(dbContext, match.Stored.Timeline.MapName, cancellationToken);

	#endregion
}
