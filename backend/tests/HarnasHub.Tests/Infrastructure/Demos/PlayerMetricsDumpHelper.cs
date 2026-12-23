#region Usings

using System.Globalization;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Infrastructure.Demos;
using Xunit;

#endregion

namespace HarnasHub.Tests.Infrastructure.Demos;

/// <summary>Dev-only helper for checking the player metrics on a real demo: set <c>HARNASHUB_METRICS_DEMO</c> to a .dem
/// path and <c>HARNASHUB_METRICS_OUT</c> to an output file, then run <c>dotnet test --filter PlayerMetricsDumpHelper</c>.
/// "Our" team is the one that started on T. Without the variables it does nothing, so it never affects CI.</summary>
public class PlayerMetricsDumpHelper
{
	#region Public Methods

	/// <summary>Dumps every metric plus parser sanity checks (no-op when the variables are unset).</summary>
	[Fact]
	public async Task Dump_player_metrics_of_a_local_demo()
	{
		var path = Environment.GetEnvironmentVariable("HARNASHUB_METRICS_DEMO");
		var output = Environment.GetEnvironmentVariable("HARNASHUB_METRICS_OUT");
		if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(output) || !File.Exists(path))
		{
			return;
		}

		await using var stream = File.OpenRead(path);
		var timeline = await new DemoFileParser().ParseAsync(stream, DemoParseOptions.MatchAnalysis, CancellationToken.None);
		var team = timeline.Rounds.OrderBy(r => r.Number).First().TerroristSteamIds;
		var result = PlayerMetricCalculator.Calculate(AnalysisContext.Create(timeline, team), []);

		var lines = new List<string> { $"#map {timeline.MapName} rounds {timeline.Rounds.Count} kills {timeline.Kills.Count}" };

		foreach (var player in timeline.Stats!.Players)
		{
			var perRound = timeline.Damage.Where(d => d.SteamId64 == player.SteamId64).Sum(d => d.Damage);
			lines.Add($"damage;{player.PlayerName};match {player.DamageDealt};rounds {perRound}");
		}

		var held = timeline.Kills.Where(k => k.VictimGrenades is not null).SelectMany(k => k.VictimGrenades!.GroupBy(g => g).Select(g => $"{g.Key}x{g.Count()}"));
		lines.Add("held;" + string.Join(", ", held.GroupBy(g => g).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}")));

		foreach (var player in result.Players)
		{
			foreach (var m in player.Metrics)
			{
				var ratio = m.SampleSize == 0 ? "-" : ((double)m.Numerator / m.SampleSize).ToString("0.##", CultureInfo.InvariantCulture);
				lines.Add($"m;{player.Name};{m.Side};{(int)m.Id};{m.Id};{m.Variant};{m.Numerator};{m.SampleSize};{m.MinimumSample};{m.Status};{ratio}");
			}
		}

		await File.WriteAllLinesAsync(output, lines);
	}

	#endregion
}
