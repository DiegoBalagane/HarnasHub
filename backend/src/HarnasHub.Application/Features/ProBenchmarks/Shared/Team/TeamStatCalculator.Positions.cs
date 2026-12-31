#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using MapArea = HarnasHub.Application.Features.OpponentReport.Tendencies.MapArea;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

// Where the CT side stands at the start of a round.
public static partial class TeamStatCalculator
{
	#region Private Fields

	private const int TeamSize = 5;

	// Maps whose zones tell A, mid and B apart.
	private static readonly MapName[] SetupMaps = [MapName.Mirage, MapName.Ancient, MapName.Anubis, MapName.Cache];

	#endregion

	#region Private Methods

	private static void Positions(RoundScope round, DemoTimeline timeline)
	{
		if (round.Side != MapSide.CT || timeline.MapName is not { } map || !SetupMaps.Contains(map))
		{
			return;
		}

		var areas = round.Facts.Members(MapSide.CT)
			.Where(round.IsMember)
			.Select(id => round.Facts.Sample(id, BestPlaysRules.CounterTerroristSetupSecond))
			.Select(sample => sample is null ? null : MapAreaResolver.Resolve(map, sample.RadarX, sample.RadarY))
			.OfType<MapArea>()
			.ToList();

		// With somebody dead or unseen the numbers of two rounds could not be compared.
		if (areas.Count != TeamSize)
		{
			return;
		}

		var setup = string.Join('-', new[] { MapArea.A, MapArea.Mid, MapArea.B }.Select(area => areas.Count(a => a == area)));
		round.Add(TeamMeasures.CtSetup, 1d, setup);
	}

	#endregion
}
