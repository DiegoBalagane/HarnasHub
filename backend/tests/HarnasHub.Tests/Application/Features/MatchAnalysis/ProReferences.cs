#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis;

/// <summary>Hand-made pro values: a full Mirage sample unless told otherwise.</summary>
internal static class ProReferences
{
	#region Public Methods

	/// <summary>The values a Mirage match is compared with.</summary>
	public static ProReference Of(params ProTeamBenchmark[] rows) => new(MapName.Mirage, rows, 10);

	/// <summary>One value; <paramref name="value"/> is a share of <paramref name="samples"/> cases, or a number.</summary>
	public static ProTeamBenchmark Row(
		string measure, MapSide side, double value, MapName? map = MapName.Mirage, string variant = "",
		bool smallSample = false, int samples = 180, double? low = null, double? high = null) => new()
		{
			Id = Guid.NewGuid(),
			MapName = map,
			Side = side,
			Measure = measure,
			Variant = variant,
			Demos = smallSample ? 5 : 10,
			Series = 4,
			Observations = 20,
			Numerator = value <= 1 ? (int)Math.Round(value * samples) : 0,
			Samples = samples,
			Value = value,
			Low = low,
			High = high,
			SmallSample = smallSample
		};

	/// <summary>Every measure one match is judged by, on both sides, at the same pro share.</summary>
	public static ProReference Rated(double value) => Of(TeamMeasures.All
		.Where(m => m.RatedInMatch && m.Direction != TeamMeasureDirection.Neutral)
		.SelectMany(m => m.Sides.Select(side => Row(m.Code, side, value)))
		.ToArray());

	#endregion
}
