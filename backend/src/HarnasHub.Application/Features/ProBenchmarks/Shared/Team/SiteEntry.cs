#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>When the T side got onto the bombsite of a round with a plant. The place of the plant stands for the site, so
/// no map layout is needed.</summary>
public static class SiteEntry
{
	#region Public Methods

	/// <summary>The first second of the last stay of a T group around the plant before it, or null when there was none.</summary>
	internal static int? Find(RoundFacts round, DemoBombEvent plant)
	{
		if (plant.Position is not { } site)
		{
			return null;
		}

		var players = round.Members(MapSide.T).ToList();
		var stays = PhaseDetector.Stays(
			second => players.Count(id => round.Sample(id, second) is { } s
				&& Within(s.WorldX, s.WorldY, s.WorldZ, site, BestPlaysRules.OnSiteRadius)),
			0,
			(int)MathF.Floor(plant.SecondsIntoRound) + 1,
			BestPlaysRules.GroupPlayers);

		return stays.Count == 0 ? null : stays[^1].From;
	}

	/// <summary>Whether a world point is within <paramref name="radius"/> of <paramref name="centre"/> on the same floor.</summary>
	public static bool Within(float x, float y, float z, DemoPosition centre, float radius)
	{
		var dx = x - centre.WorldX;
		var dy = y - centre.WorldY;

		return dx * dx + dy * dy <= radius * radius && MathF.Abs(z - centre.WorldZ) <= BestPlaysRules.SiteHeight;
	}

	#endregion
}
